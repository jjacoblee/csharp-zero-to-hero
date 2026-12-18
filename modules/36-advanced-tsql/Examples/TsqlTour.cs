using System;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M36.AdvancedTsql.Support;
using Microsoft.Data.SqlClient;
using Xunit;

// Run with:  make examples M=36     (Windows: .\course examples 36)
// Every example prints what it found. Read the output next to the code.
// All but the last need a SQL Server and are skipped without one (module 21, "Get a SQL Server").

namespace M36.AdvancedTsql.Examples
{
    [Collection(SqlServerCollection.Name)]
    public class TsqlTour
    {
        private readonly SqlServerDb _db;
        private readonly ITestOutputHelper _output;

        public TsqlTour(SqlServerDb db, ITestOutputHelper output)
        {
            _db = db;
            _output = output;
        }

        [Fact]
        public async Task SQL_runs_a_query_in_a_different_order_than_you_write_it()
        {
            var cs = await _db.FreshAsync();

            // Written:  SELECT ... FROM ... WHERE ... GROUP BY ... HAVING ... ORDER BY
            // Run:      FROM -> WHERE -> GROUP BY -> HAVING -> SELECT (window functions here) -> ORDER BY
            // So WHERE runs before ROW_NUMBER() exists, and SQL Server refuses this:
            using (var connection = new SqlConnection(cs))
            {
                var error = await Assert.ThrowsAsync<SqlException>(() => connection.QueryAsync(
                    "SELECT MachineId FROM dbo.Readings WHERE ROW_NUMBER() OVER (ORDER BY ReadAt) = 1"));
                _output.WriteLine("error " + error.Number + ": " + error.Message);
                Assert.Equal(4108, error.Number);   // "Windowed functions can only appear in the SELECT or ORDER BY clauses"

                // The fix is a CTE (or a subquery): number the rows first, filter in the next step.
                var first = await connection.QuerySingleAsync<int>(@"
WITH numbered AS (SELECT MachineId, ROW_NUMBER() OVER (ORDER BY ReadAt, Id) AS Rn FROM dbo.Readings)
SELECT MachineId FROM numbered WHERE Rn = 1;");
                _output.WriteLine("the oldest reading is from machine " + first);
            }
        }

        [Fact]
        public async Task GROUP_BY_MAX_and_join_back_doubles_rows_on_a_tie()
        {
            var cs = await _db.FreshAsync();

            // The "classic" latest-per-group query from older code bases. It looks right.
            const string groupByMax = @"
SELECT r.MachineId, r.ReadAt, r.Temperature
FROM dbo.Readings AS r
JOIN (SELECT MachineId, MAX(ReadAt) AS LastAt FROM dbo.Readings GROUP BY MachineId) AS m
  ON m.MachineId = r.MachineId AND m.LastAt = r.ReadAt
ORDER BY r.MachineId;";

            using (var connection = new SqlConnection(cs))
            {
                var rows = (await connection.QueryAsync(groupByMax)).ToList();
                foreach (var row in rows) _output.WriteLine(row.MachineId + "  " + row.ReadAt + "  " + row.Temperature);

                // Four machines have readings, and the query returns FIVE rows: Filler 1 twice.
                // A dashboard that puts these in a dictionary by machine throws; a sum counts it twice.
                Assert.Equal(5, rows.Count);
            }
        }

        [Fact]
        public async Task APPLY_runs_a_small_query_once_per_row_top_2_per_machine()
        {
            var cs = await _db.FreshAsync();

            // CROSS APPLY is "for each row on the left, run this query". With TOP and ORDER BY inside
            // it answers "the last N per group". OUTER APPLY keeps left rows that get nothing back,
            // like LEFT JOIN. EF6 writes exactly this for "the first of each group" (exercise 8).
            const string sql = @"
SELECT e.Name, last2.ReadAt, last2.Temperature
FROM dbo.Equipment AS e
CROSS APPLY (SELECT TOP (2) r.ReadAt, r.Temperature
             FROM dbo.Readings AS r
             WHERE r.MachineId = e.Id
             ORDER BY r.ReadAt DESC, r.Id DESC) AS last2
ORDER BY e.Id, last2.ReadAt DESC;";

            using (var connection = new SqlConnection(cs))
            {
                var rows = (await connection.QueryAsync(sql)).ToList();
                foreach (var row in rows) _output.WriteLine(row.Name + "  " + row.ReadAt + "  " + row.Temperature);
                Assert.Equal(6, rows.Count);   // Filler 1: 2, Capper 1: 2, Filler 2: 1, Mixer: 1; the oven has none
            }
        }

        [Fact]
        public async Task A_temp_table_holds_an_intermediate_result_for_several_steps()
        {
            var cs = await _db.FreshAsync();

            // A CTE is only a name for a query: used twice, it runs twice. A #temp table is stored
            // (in tempdb), can get an index, and lives until the CONNECTION closes. Good for a
            // multi-step report. A table variable (@t) is similar, with no statistics: fine for a
            // few rows, poor estimates for many.
            using (var connection = new SqlConnection(cs))
            {
                await connection.OpenAsync();
                // No parameters, so Dapper sends this as a plain batch. With parameters it would run
                // inside sp_executesql, and a #temp table created there vanishes when that call ends.
                await connection.ExecuteAsync(@"
SELECT MachineId, MAX(Temperature) AS Highest
INTO   #peaks
FROM   dbo.Readings
GROUP BY MachineId;
CREATE CLUSTERED INDEX IX_peaks ON #peaks (MachineId);");

                var hot = await connection.QueryAsync<int>("SELECT MachineId FROM #peaks WHERE Highest > 60 ORDER BY MachineId");
                var count = await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM #peaks");
                _output.WriteLine("hot machines: " + string.Join(", ", hot) + " of " + count + " with readings");
                Assert.Equal(new[] { 6, 8 }, hot);
            }
            // The connection went back to the pool and #peaks was dropped with the session.
        }

        [Fact]
        public async Task STRING_AGG_and_a_GROUP_BY_make_a_one_line_summary()
        {
            var cs = await _db.FreshAsync();

            // SQL Server 2017 and later. On older servers you see FOR XML PATH('') tricks instead.
            const string sql = @"
SELECT line.Name AS Line, STRING_AGG(m.Name, N', ') WITHIN GROUP (ORDER BY m.Name) AS Machines
FROM dbo.Equipment AS line
JOIN dbo.Equipment AS m ON m.ParentId = line.Id
WHERE line.Level = N'Line'
GROUP BY line.Name
ORDER BY line.Name;";

            using (var connection = new SqlConnection(cs))
            {
                var rows = (await connection.QueryAsync(sql)).ToList();
                foreach (var row in rows) _output.WriteLine(row.Line + ": " + row.Machines);
                Assert.Equal("Capper 1, Filler 1", (string)rows[0].Machines);
            }
        }

        [Fact]
        public async Task MERGE_does_an_upsert_in_one_statement_and_needs_a_lock_hint()
        {
            var cs = await _db.FreshAsync();

            // MERGE looks like the perfect upsert. Two warnings that every senior has learned:
            //  - without WITH (HOLDLOCK), two MERGEs at the same moment can both decide "not
            //    there" and both insert: one fails with a duplicate key.
            //  - it has a long list of known bugs and odd cases (triggers, filtered indexes).
            // Many teams therefore write UPDATE + INSERT ... WHERE NOT EXISTS, as in exercise 5.
            const string sql = @"
MERGE dbo.MachineSettings WITH (HOLDLOCK) AS target
USING (VALUES (6, N'Speed', N'140'), (6, N'Mode', N'auto')) AS source (MachineId, Name, Value)
   ON target.MachineId = source.MachineId AND target.Name = source.Name
WHEN MATCHED AND target.Value <> source.Value THEN
    UPDATE SET Value = source.Value
WHEN NOT MATCHED BY TARGET THEN
    INSERT (MachineId, Name, Value) VALUES (source.MachineId, source.Name, source.Value)
OUTPUT $action AS Action, inserted.Name;";

            using (var connection = new SqlConnection(cs))
            {
                var actions = (await connection.QueryAsync(sql)).ToList();
                foreach (var a in actions) _output.WriteLine(a.Action + " " + a.Name);
                Assert.Equal(2, actions.Count);
            }
        }

        [Fact]
        public void EF6_shows_the_SQL_it_will_send_without_a_server()
        {
            // No server needed. ToString() on an EF6 query returns the SQL. Make a habit of looking
            // at it for every query that touches more than a few rows.
            using (var db = PlantContext.ForSqlOnly())
            {
                var query = db.Readings.Where(r => r.MachineId == 6 && r.Temperature > 72m).OrderBy(r => r.ReadAt);
                var sql = query.ToString();
                _output.WriteLine(sql);
                Assert.Contains("WHERE", sql);
                Assert.Contains("ORDER BY", sql);
            }
        }
    }
}

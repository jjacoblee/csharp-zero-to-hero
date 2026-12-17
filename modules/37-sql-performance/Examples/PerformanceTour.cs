using System;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M37.SqlPerformance.Support;
using Microsoft.Data.SqlClient;
using Xunit;

// Run with:  make examples M=37     (Windows: .\course examples 37)
// Every example prints what it found. Read the output next to the code.
// They need a SQL Server and are skipped without one (module 21, "Get a SQL Server").

namespace M37.SqlPerformance.Examples
{
    [Collection(SqlServerCollection.Name)]
    public class PerformanceTour
    {
        private readonly SqlServerDb _db;
        private readonly ITestOutputHelper _output;

        public PerformanceTour(SqlServerDb db, ITestOutputHelper output)
        {
            _db = db;
            _output = output;
        }

        [Fact]
        public async Task STATISTICS_IO_and_TIME_say_what_a_query_cost()
        {
            var cs = await _db.FreshAsync();

            // What SSMS shows in its Messages tab when you run SET STATISTICS IO, TIME ON.
            using (var connection = new SqlConnection(cs))
            {
                connection.InfoMessage += (s, e) => _output.WriteLine(e.Message);
                await connection.OpenAsync();
                await connection.ExecuteAsync("SET STATISTICS IO, TIME ON;");
                var hot = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Readings WHERE Temperature > 79.5");
                _output.WriteLine("hot readings: " + hot);
            }
            // Logical reads are the number to compare between two versions of a query: they do not
            // depend on what else the server is doing. Elapsed time does.
        }

        [Fact]
        public async Task A_reader_waits_for_a_writer_under_READ_COMMITTED()
        {
            var cs = await _db.FreshAsync();

            using (var writer = new SqlConnection(cs))
            using (var reader = new SqlConnection(cs))
            using (var watcher = new SqlConnection(cs))
            {
                await writer.OpenAsync();
                await reader.OpenAsync();
                await watcher.OpenAsync();
                using (var transaction = writer.BeginTransaction())
                {
                    await writer.ExecuteAsync("UPDATE dbo.LineTotals SET Good = 999 WHERE LineId = 1;", transaction: transaction);

                    // The default isolation level: the reader waits for the lock. Two seconds, then
                    // the command times out (error number -2).
                    var read = reader.ExecuteScalarAsync<int>(new CommandDefinition("SELECT Good FROM dbo.LineTotals WHERE LineId = 1;", commandTimeout: 2));
                    await Task.Delay(500);

                    // Meanwhile, from a third connection: who is blocked, and by whom?
                    var blocked = await watcher.QueryAsync(@"
SELECT r.session_id, r.blocking_session_id, r.wait_type, r.wait_time
FROM sys.dm_exec_requests AS r
WHERE r.blocking_session_id <> 0;");
                    foreach (var b in blocked) _output.WriteLine("session " + b.session_id + " is blocked by " + b.blocking_session_id + " (" + b.wait_type + ", " + b.wait_time + " ms)");

                    var error = await Assert.ThrowsAsync<SqlException>(() => read);
                    _output.WriteLine("reader: error " + error.Number + ", " + error.Message.Split('\n')[0]);
                    transaction.Rollback();
                }
            }
        }

        [Fact]
        public async Task NOLOCK_reads_a_value_that_never_existed()
        {
            var cs = await _db.FreshAsync();

            using (var writer = new SqlConnection(cs))
            using (var reader = new SqlConnection(cs))
            {
                await writer.OpenAsync();
                await reader.OpenAsync();
                using (var transaction = writer.BeginTransaction())
                {
                    await writer.ExecuteAsync("UPDATE dbo.LineTotals SET Good = 999 WHERE LineId = 1;", transaction: transaction);

                    var dirty = await reader.ExecuteScalarAsync<int>("SELECT Good FROM dbo.LineTotals WITH (NOLOCK) WHERE LineId = 1;");
                    transaction.Rollback();
                    var real = await reader.ExecuteScalarAsync<int>("SELECT Good FROM dbo.LineTotals WHERE LineId = 1;");

                    _output.WriteLine("NOLOCK saw " + dirty + ", but the update was rolled back: the value is " + real);
                    Assert.Equal(999, dirty);
                    Assert.Equal(100, real);
                }
            }
            // NOLOCK can also skip rows or read a row twice while pages split. It is not "faster
            // reads"; it is "wrong reads, sometimes". Use snapshot isolation (exercise 5) instead.
        }

        [Fact]
        public async Task Query_Store_remembers_what_ran_and_how_long_it_took()
        {
            var cs = await _db.FreshAsync();

            using (var connection = new SqlConnection(cs))
            {
                await connection.OpenAsync();
                try
                {
                    await connection.ExecuteAsync("ALTER DATABASE CURRENT SET QUERY_STORE = ON (OPERATION_MODE = READ_WRITE);");
                    for (var i = 0; i < 3; i++)
                    {
                        await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Readings WHERE Note LIKE N'%99%'");
                    }

                    await connection.ExecuteAsync("EXEC sys.sp_query_store_flush_db;");

                    // The question you ask on Monday morning: what were the most expensive queries?
                    var top = await connection.QueryAsync(@"
SELECT TOP (5) qt.query_sql_text AS Sql,
       SUM(rs.count_executions)                       AS Runs,
       CAST(AVG(rs.avg_duration) / 1000.0 AS int)     AS AvgMs,
       CAST(AVG(rs.avg_logical_io_reads) AS bigint)   AS AvgReads
FROM sys.query_store_runtime_stats AS rs
JOIN sys.query_store_plan       AS p  ON p.plan_id = rs.plan_id
JOIN sys.query_store_query      AS q  ON q.query_id = p.query_id
JOIN sys.query_store_query_text AS qt ON qt.query_text_id = q.query_text_id
GROUP BY qt.query_sql_text
ORDER BY AVG(rs.avg_logical_io_reads) DESC;");
                    foreach (var row in top) _output.WriteLine(row.Runs + " runs, " + row.AvgMs + " ms, " + row.AvgReads + " reads: " + ((string)row.Sql).Trim());
                }
                catch (SqlException ex)
                {
                    _output.WriteLine("Query Store is not available here: " + ex.Message);
                }
            }
        }

        [Fact]
        public async Task The_server_keeps_the_last_deadlocks_in_system_health()
        {
            var cs = await _db.FreshAsync();
            var error = await DeadlockMaker.MakeAsync(cs);
            _output.WriteLine("victim got error " + error.Number + ": " + error.Message.Split('\n')[0]);

            // Every SQL Server runs an Extended Events session called system_health. It records
            // every deadlock as XML: both statements, both lock owners, who was chosen as victim.
            using (var connection = new SqlConnection(cs))
            {
                try
                {
                    var graphs = (await connection.QueryAsync<string>(@"
SELECT TOP (1) CAST(event_data AS xml).query('(event/data/value/deadlock)[1]') AS Graph
FROM sys.fn_xe_file_target_read_file(N'system_health*.xel', NULL, NULL, NULL)
WHERE object_name = N'xml_deadlock_report'
ORDER BY timestamp_utc DESC;")).ToList();
                    _output.WriteLine(graphs.Count == 0 ? "no deadlock report found yet (it is written within seconds)" : graphs[0].Substring(0, Math.Min(1500, graphs[0].Length)));
                }
                catch (SqlException ex)
                {
                    _output.WriteLine("Could not read system_health here: " + ex.Message);
                }
            }
        }

        [Fact]
        public async Task Parameter_sniffing_one_plan_for_very_different_values()
        {
            var cs = await _db.FreshAsync();
            await _db.ExecuteAsync("CREATE INDEX IX_Readings_Status ON dbo.Readings (Status);");

            // A cached plan is built for the FIRST value it sees, then reused for every other value.
            // 'ALARM' is 2% of the rows: seek + lookups is the right plan. 'OK' is 98%: a scan is.
            // Whichever runs first decides the plan for both. The fixes, from mildest: an index that
            // covers the query, OPTION (RECOMPILE) for rare and expensive queries,
            // OPTION (OPTIMIZE FOR (@status = 'OK')), or splitting the query by case.
            using (var connection = new SqlConnection(cs))
            {
                await connection.OpenAsync();
                const string sql = "SELECT AVG(Temperature) FROM dbo.Readings WHERE Status = @status";
                foreach (var status in new[] { "ALARM", "OK" })
                {
                    var plan = await Measure.ActualPlanAsync(cs, new CommandDefinition(sql, new { status = new DbString { Value = status, IsAnsi = true, Length = 10 } }));
                    _output.WriteLine(status + ": " + string.Join(" > ", Measure.Operators(plan)));
                }
            }
        }
    }
}

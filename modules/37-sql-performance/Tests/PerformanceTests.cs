using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M37.SqlPerformance.Support;
using Microsoft.Data.SqlClient;
using Xunit;
#if USE_SOLUTIONS
using M37.SqlPerformance.Solutions;
#else
using M37.SqlPerformance.Exercises;
#endif

// Most tests talk to a real SQL Server and are SKIPPED without one (module 21, "Get a SQL Server").
// The first run creates 200,000 readings, which takes a few seconds. Tests that need no server:
// exercise 1's parser, exercise 4, and the argument checks of exercises 6 and 7.

namespace M37.SqlPerformance.Tests
{
    public class Ex1_ParserTests
    {
        [Fact]
        public void Ex1_Reads_the_logical_reads_of_one_table()
        {
            var reads = QueryMeter.ParseLogicalReads(
                "Table 'Readings'. Scan count 1, logical reads 1712, physical reads 0, page server reads 0, read-ahead reads 0, page server read-ahead reads 0, lob logical reads 0, lob physical reads 0, lob page server reads 0, lob read-ahead reads 0, lob page server read-ahead reads 0.");

            Assert.Equal(1712, reads["Readings"]);
            Assert.Single(reads);
        }

        [Fact]
        public void Ex1_Several_tables_in_one_message_and_other_lines_ignored()
        {
            var reads = QueryMeter.ParseLogicalReads(
                "Table 'Worktable'. Scan count 0, logical reads 0, physical reads 0, read-ahead reads 0.\r\n" +
                "Table 'Readings'. Scan count 3, logical reads 25, physical reads 2, read-ahead reads 40.\r\n" +
                " SQL Server Execution Times:\r\n   CPU time = 15 ms,  elapsed time = 21 ms.\r\n" +
                "Table 'Machines'. Scan count 1, logical reads 2, physical reads 0, read-ahead reads 0.");

            Assert.Equal(3, reads.Count);
            Assert.Equal(0, reads["Worktable"]);
            Assert.Equal(25, reads["Readings"]);
            Assert.Equal(2, reads["Machines"]);
        }

        [Fact]
        public void Ex1_The_same_table_twice_is_added_up()
        {
            var reads = QueryMeter.ParseLogicalReads(
                "Table 'Readings'. Scan count 1, logical reads 10, physical reads 0.\n" +
                "Table 'Readings'. Scan count 1, logical reads 5, physical reads 0.");

            Assert.Equal(15, reads["Readings"]);
        }

        [Fact]
        public void Ex1_A_message_without_table_lines_gives_an_empty_result()
        {
            Assert.Empty(QueryMeter.ParseLogicalReads("Changed database context to 'CSharpCourse_M37'."));
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex1_MeterTests
    {
        private readonly SqlServerDb _db;

        public Ex1_MeterTests(SqlServerDb db)
        {
            _db = db;
        }

        [Fact]
        public async Task Ex1_Measures_rows_and_reads_of_a_real_query()
        {
            var cs = await _db.FreshAsync();

            var small = await QueryMeter.MeasureAsync(cs, "SELECT Id FROM dbo.Readings WHERE Id BETWEEN @a AND @b", new { a = 1, b = 10 });
            var all = await QueryMeter.MeasureAsync(cs, "SELECT COUNT(*) FROM dbo.Readings");

            Assert.Equal(10, small.Rows);
            Assert.InRange(small.LogicalReads, 1, 10);      // a seek on the primary key: a few pages
            Assert.Equal(1, all.Rows);
            Assert.True(all.LogicalReads > 500, "counting 200,000 rows reads the whole table: " + all);
            Assert.Equal(all.LogicalReads, all.ReadsPerTable["Readings"]);
            Assert.True(all.Elapsed > TimeSpan.Zero);
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex2_SargableTests
    {
        private readonly SqlServerDb _db;

        public Ex2_SargableTests(SqlServerDb db)
        {
            _db = db;
        }

        private async Task<string> WithIndexesAsync()
        {
            var cs = await _db.FreshAsync();
            await _db.ExecuteAsync(@"
CREATE INDEX IX_Readings_Machine_ReadAt ON dbo.Readings (MachineId, ReadAt);
CREATE INDEX IX_Readings_Status ON dbo.Readings (Status);
CREATE INDEX IX_Readings_Machine_Temperature ON dbo.Readings (MachineId, Temperature);");
            return cs;
        }

        [Fact]
        public async Task Ex2_Count_on_a_day_is_right_and_seeks_to_the_day()
        {
            var cs = await WithIndexesAsync();
            var day = new DateTime(2026, 1, 10, 13, 45, 0);   // any time of that day

            var fast = await Measure.ScalarAsync<int>(cs, SargableQueries.CountOnDay(3, day));
            var slow = await Measure.ScalarAsync<int>(cs, new CommandDefinition(KnownQueries.SlowCountOnDay, new { machineId = 3, day }));

            Assert.Equal(slow.Result, fast.Result);
            Assert.Equal(288, fast.Result);   // one reading every 15 s, every 20th for machine 3: 288 a day
            Assert.True(fast.LogicalReads * 3 < slow.LogicalReads, "yours: " + fast + "  the slow one: " + slow);
        }

        [Fact]
        public async Task Ex2_Count_by_status_sends_varchar_and_seeks()
        {
            var cs = await WithIndexesAsync();

            var fast = await Measure.ScalarAsync<int>(cs, SargableQueries.CountByStatus("ALARM"));
            var slow = await Measure.ScalarAsync<int>(cs, new CommandDefinition(KnownQueries.SlowCountByStatus, new { status = "ALARM" }));

            Assert.Equal(4000, fast.Result);
            Assert.Equal(4000, slow.Result);
            Assert.True(fast.LogicalReads * 10 < slow.LogicalReads, "yours: " + fast + "  the slow one: " + slow);
        }

        [Fact]
        public async Task Ex2_The_varchar_parameter_removes_the_implicit_conversion_from_the_plan()
        {
            var cs = await WithIndexesAsync();

            var plan = await Measure.ActualPlanAsync(cs, SargableQueries.CountByStatus("ALARM"));

            Assert.DoesNotContain("CONVERT_IMPLICIT", plan);
            Assert.Contains("Index Seek", Measure.Operators(plan));
        }

        [Fact]
        public async Task Ex2_Converting_the_parameter_instead_of_the_column()
        {
            var cs = await WithIndexesAsync();

            // 172.4 °F is exactly 78.0 °C.
            var fast = await Measure.ScalarAsync<int>(cs, SargableQueries.CountHotterThanFahrenheit(3, 172.4m));
            var slow = await Measure.ScalarAsync<int>(cs, new CommandDefinition(KnownQueries.SlowCountHotterThanFahrenheit, new { machineId = 3, fahrenheit = 172.4m }));
            var expected = await _db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.Readings WHERE MachineId = 3 AND Temperature > 78.0");

            Assert.Equal(expected, fast.Result);
            Assert.Equal(expected, slow.Result);
            Assert.True(fast.LogicalReads * 3 < slow.LogicalReads, "yours: " + fast + "  the slow one: " + slow);
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex3_IndexTests
    {
        private static readonly DateTime From = new DateTime(2026, 2, 1);
        private readonly SqlServerDb _db;

        public Ex3_IndexTests(SqlServerDb db)
        {
            _db = db;
        }

        private static CommandDefinition Dashboard()
        {
            return new CommandDefinition(KnownQueries.Dashboard, new { machineId = 7, from = From });
        }

        [Fact]
        public async Task Ex3_The_dashboard_query_reads_a_handful_of_pages_instead_of_the_table()
        {
            var cs = await _db.FreshAsync();
            var before = await Measure.ScalarAsync<DateTime>(cs, Dashboard());

            await IndexDesign.CreateIndexAsync(cs);
            var after = await Measure.ScalarAsync<DateTime>(cs, Dashboard());

            Assert.True(before.LogicalReads > 500, "without an index it scans: " + before);
            Assert.True(after.LogicalReads < 30, "with your index: " + after);
            Assert.Equal(before.Result, after.Result);
        }

        [Fact]
        public async Task Ex3_The_plan_is_one_seek_no_lookup_no_sort()
        {
            var cs = await _db.FreshAsync();
            await IndexDesign.CreateIndexAsync(cs);

            var plan = await Measure.ActualPlanAsync(cs, Dashboard());
            var operators = Measure.Operators(plan);

            Assert.Contains("Index Seek", operators);
            Assert.DoesNotContain("Sort", operators);
            Assert.DoesNotContain("Lookup=\"true\"", plan);
            Assert.DoesNotContain("Lookup=\"1\"", plan);
            Assert.Contains("IX_Readings_Dashboard", plan);
        }

        [Fact]
        public async Task Ex3_An_index_nobody_uses_is_found()
        {
            var cs = await _db.FreshAsync();
            await IndexDesign.CreateIndexAsync(cs);
            await _db.ExecuteAsync("CREATE INDEX IX_Readings_Note ON dbo.Readings (Note);");

            await Measure.ScalarAsync<DateTime>(cs, Dashboard());   // uses IX_Readings_Dashboard
            var unused = await IndexDesign.UnusedIndexesAsync(cs);

            Assert.Equal(new[] { "IX_Readings_Note" }, unused);
        }

        [Fact]
        public async Task Ex3_No_indexes_no_findings()
        {
            var cs = await _db.FreshAsync();

            Assert.Empty(await IndexDesign.UnusedIndexesAsync(cs));
        }
    }

    public class Ex4_PlanReaderTests
    {
        // No server needed: these are plans SQL Server wrote earlier (Support/SamplePlans.cs).

        [Fact]
        public void Ex4_An_implicit_conversion_and_the_scan_it_caused()
        {
            var problems = PlanReader.FindProblems(SamplePlans.ImplicitConversionScan);

            Assert.Equal(new[]
            {
                "Implicit conversion: CONVERT_IMPLICIT(nvarchar(10),[CSharpCourse_M37].[dbo].[Readings].[Status],0)=[@status]",
                "Index Scan on [Readings].[IX_Readings_Status]",
            }, problems);
        }

        [Fact]
        public void Ex4_A_key_lookup_is_a_clustered_seek_marked_Lookup_and_a_sort_can_spill()
        {
            var problems = PlanReader.FindProblems(SamplePlans.LookupAndSpilledSort);

            Assert.Equal(new[] { "Sort, spilled to tempdb", "Key Lookup on [Readings]" }, problems);
        }

        [Fact]
        public void Ex4_A_covering_seek_has_no_problems()
        {
            Assert.Empty(PlanReader.FindProblems(SamplePlans.CoveringSeek));
        }

        [Fact]
        public void Ex4_Heap_scans_and_clustered_index_scans()
        {
            var problems = PlanReader.FindProblems(SamplePlans.HeapAndClusteredScans);

            Assert.Equal(new[] { "Table Scan on [Staging]", "Clustered Index Scan on [Readings].[PK_Readings]" }, problems);
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex4_LivePlanTests
    {
        private readonly SqlServerDb _db;

        public Ex4_LivePlanTests(SqlServerDb db)
        {
            _db = db;
        }

        [Fact]
        public async Task Ex4_Reads_a_plan_straight_from_the_server()
        {
            var cs = await _db.FreshAsync();
            await _db.ExecuteAsync("CREATE INDEX IX_Readings_Status ON dbo.Readings (Status);");

            var plan = await Measure.ActualPlanAsync(cs, new CommandDefinition(KnownQueries.SlowCountByStatus, new { status = "ALARM" }));
            var problems = PlanReader.FindProblems(plan);

            Assert.Contains(problems, p => p.StartsWith("Implicit conversion: CONVERT_IMPLICIT(nvarchar"));
            Assert.Contains(problems, p => p.Contains("Scan on [Readings]"));
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex5_SnapshotTests
    {
        private readonly SqlServerDb _db;

        public Ex5_SnapshotTests(SqlServerDb db)
        {
            _db = db;
        }

        [Fact]
        public async Task Ex5_Reads_the_committed_value_without_waiting_for_a_writer()
        {
            var cs = await _db.FreshAsync();
            using (var writer = new SqlConnection(cs))
            {
                await writer.OpenAsync();
                using (var transaction = writer.BeginTransaction())
                {
                    // A line controller is in the middle of an update and holds the row's lock.
                    await writer.ExecuteAsync("UPDATE dbo.LineTotals SET Good = 999 WHERE LineId = 1;", transaction: transaction);

                    var watch = Stopwatch.StartNew();
                    var read = ReadGoodAsync(cs, 1);
                    var finished = await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(5)));
                    watch.Stop();

                    transaction.Rollback();   // also frees a reader that is stuck waiting
                    Assert.True(finished == read, "the read waited for the writer's lock (5 s and still waiting)");
                    Assert.Equal(100, await read);   // not 999: that value was never committed
                    Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2));
                }
            }
        }

        [Fact]
        public async Task Ex5_Sees_a_change_once_it_is_committed()
        {
            var cs = await _db.FreshAsync();
            await _db.ExecuteAsync("UPDATE dbo.LineTotals SET Good = 150 WHERE LineId = 1;");

            Assert.Equal(150, await TotalsReader.ReadGoodAsync(cs, 1));
            Assert.Equal(200, await TotalsReader.ReadGoodAsync(cs, 2));
        }

        private static Task<int> ReadGoodAsync(string cs, int lineId)
        {
            return Task.Run(() => TotalsReader.ReadGoodAsync(cs, lineId));
        }
    }

    public class Ex6_RetryRulesTests
    {
        // No server needed: what is retried and what is not.

        [Fact]
        public async Task Ex6_Work_that_succeeds_runs_once()
        {
            var calls = 0;

            var attempt = await DeadlockRetry.RunAsync(() => { calls++; return Task.CompletedTask; }, 3);

            Assert.Equal(1, attempt);
            Assert.Equal(1, calls);
        }

        [Fact]
        public async Task Ex6_Other_exceptions_are_not_retried()
        {
            var calls = 0;

            await Assert.ThrowsAsync<InvalidOperationException>(() => DeadlockRetry.RunAsync(() =>
            {
                calls++;
                throw new InvalidOperationException("a bug, not a deadlock");
            }, 3));

            Assert.Equal(1, calls);
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex6_DeadlockTests
    {
        private readonly SqlServerDb _db;

        public Ex6_DeadlockTests(SqlServerDb db)
        {
            _db = db;
        }

        private Task<int> QtyAsync(int bin)
        {
            return _db.ScalarAsync<int>("SELECT Qty FROM dbo.Bins WHERE Id = " + bin);
        }

        [Fact]
        public async Task Ex6_A_move_changes_both_bins()
        {
            var cs = await _db.FreshAsync();

            Assert.True(await StockMover.MoveAsync(cs, 2, 1, 30));

            Assert.Equal(1030, await QtyAsync(1));
            Assert.Equal(970, await QtyAsync(2));
        }

        [Fact]
        public async Task Ex6_Not_enough_stock_changes_nothing()
        {
            var cs = await _db.FreshAsync();

            Assert.False(await StockMover.MoveAsync(cs, 3, 1, 6));   // bin 3 holds 5

            Assert.Equal(5, await QtyAsync(3));
            Assert.Equal(1000, await QtyAsync(1));
        }

        [Fact]
        public async Task Ex6_Many_moves_in_both_directions_at_once_never_deadlock()
        {
            var cs = await _db.FreshAsync();

            var forth = Task.Run(async () => { for (var i = 0; i < 40; i++) await StockMover.MoveAsync(cs, 1, 2, 1); });
            var back = Task.Run(async () => { for (var i = 0; i < 40; i++) await StockMover.MoveAsync(cs, 2, 1, 1); });
            await Task.WhenAll(forth, back);   // a deadlock would surface here as SqlException 1205

            Assert.Equal(1000, await QtyAsync(1));
            Assert.Equal(1000, await QtyAsync(2));
        }

        [Fact]
        public async Task Ex6_A_deadlock_victim_is_run_again()
        {
            var cs = await _db.FreshAsync();
            var calls = 0;

            // The first attempt really is chosen as a deadlock victim (takes about 5 seconds).
            var attempt = await DeadlockRetry.RunAsync(async () =>
            {
                calls++;
                if (calls == 1) throw await DeadlockMaker.MakeAsync(cs);
            }, 3);

            Assert.Equal(2, attempt);
            Assert.Equal(2, calls);
        }

        [Fact]
        public async Task Ex6_After_the_last_attempt_the_deadlock_reaches_the_caller()
        {
            var cs = await _db.FreshAsync();
            var made = await DeadlockMaker.MakeAsync(cs);

            var error = await Assert.ThrowsAsync<SqlException>(() => DeadlockRetry.RunAsync(() => { throw made; }, 2));

            Assert.Equal(1205, error.Number);
        }
    }

    public class Ex7_PurgeRulesTests
    {
        // No server needed: the batch size is checked before anything is deleted.

        [Theory]
        [InlineData(0)]
        [InlineData(5000)]
        public async Task Ex7_A_batch_size_outside_1_to_4000_is_refused_at_once(int batchSize)
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => Purger.PurgeAsync("Server=not-used", new DateTime(2026, 1, 1), batchSize, null));
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex7_PurgeTests
    {
        private static readonly DateTime Cutoff = new DateTime(2026, 1, 1);
        private readonly SqlServerDb _db;

        public Ex7_PurgeTests(SqlServerDb db)
        {
            _db = db;
        }

        [Fact]
        public async Task Ex7_Deletes_the_old_rows_in_batches_and_keeps_the_new_ones()
        {
            var cs = await _db.FreshAsync();
            var batches = new List<int>();

            var deleted = await Purger.PurgeAsync(cs, Cutoff, 4000, batches.Add);

            Assert.Equal(12000, deleted);
            Assert.Equal(new[] { 4000, 4000, 4000 }, batches);
            Assert.Equal(500, await _db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.OldEvents"));
            Assert.Equal(0, await _db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.OldEvents WHERE At < '2026-01-01'"));
        }

        [Fact]
        public async Task Ex7_The_last_batch_may_be_smaller()
        {
            var cs = await _db.FreshAsync();
            var batches = new List<int>();

            await Purger.PurgeAsync(cs, Cutoff, 2500, batches.Add);

            Assert.Equal(new[] { 2500, 2500, 2500, 2500, 2000 }, batches);
        }

        [Fact]
        public async Task Ex7_Nothing_to_delete_is_not_an_error()
        {
            var cs = await _db.FreshAsync();
            var batches = new List<int>();

            Assert.Equal(0, await Purger.PurgeAsync(cs, new DateTime(2024, 1, 1), 1000, batches.Add));
            Assert.Empty(batches);
        }
    }
}

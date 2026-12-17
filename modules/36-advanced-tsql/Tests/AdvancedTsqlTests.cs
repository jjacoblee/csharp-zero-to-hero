using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using M36.AdvancedTsql.Support;
using Microsoft.Data.SqlClient;
using Xunit;
#if USE_SOLUTIONS
using M36.AdvancedTsql.Solutions;
#else
using M36.AdvancedTsql.Exercises;
#endif

// Exercises 1 to 6 talk to a real SQL Server. Without one they are SKIPPED (yellow), not failed:
// see "Get a SQL Server" in module 21. Exercises 7 and 8 also run without a server.
// Every server test starts from the same freshly seeded database (Support/Schema.cs).

namespace M36.AdvancedTsql.Tests
{
    [Collection(SqlServerCollection.Name)]
    public class Ex1_LatestReadingTests
    {
        private readonly SqlServerDb _db;

        public Ex1_LatestReadingTests(SqlServerDb db)
        {
            _db = db;
        }

        [Fact]
        public async Task Ex1_One_row_per_machine_with_its_newest_reading()
        {
            var cs = await _db.FreshAsync();

            var latest = await LatestReadings.GetAsync(cs);

            Assert.Equal(new[] { 6, 7, 8, 9, 10 }, latest.Select(l => l.MachineId));
            Assert.Equal(new[] { "Filler 1", "Capper 1", "Filler 2", "Mixer", "Oven" }, latest.Select(l => l.MachineName));
            Assert.Equal(new DateTime(2026, 3, 2, 6, 5, 0), latest[1].ReadAt);
            Assert.Equal(41.2m, latest[1].Temperature);
        }

        [Fact]
        public async Task Ex1_Two_readings_at_the_same_time_give_ONE_row_the_higher_Id()
        {
            var cs = await _db.FreshAsync();

            var filler = (await LatestReadings.GetAsync(cs)).Where(l => l.MachineId == 6).ToList();

            // GROUP BY MachineId with MAX(ReadAt), joined back to Readings, returns BOTH rows here.
            Assert.Single(filler);
            Assert.Equal(73.4m, filler[0].Temperature);
        }

        [Fact]
        public async Task Ex1_A_machine_without_readings_is_still_on_the_dashboard()
        {
            var cs = await _db.FreshAsync();

            var oven = (await LatestReadings.GetAsync(cs)).Single(l => l.MachineName == "Oven");

            Assert.Null(oven.ReadAt);
            Assert.Null(oven.Temperature);
        }

        [Fact]
        public async Task Ex1_A_new_reading_shows_up()
        {
            var cs = await _db.FreshAsync();
            await _db.ExecuteAsync("INSERT INTO dbo.Readings (MachineId, ReadAt, Temperature) VALUES (8, '2026-03-02T07:00:00', 70.2)");

            var filler2 = (await LatestReadings.GetAsync(cs)).Single(l => l.MachineId == 8);

            Assert.Equal(70.2m, filler2.Temperature);
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex2_CounterTests
    {
        private readonly SqlServerDb _db;

        public Ex2_CounterTests(SqlServerDb db)
        {
            _db = db;
        }

        [Fact]
        public async Task Ex2_Parts_per_interval_from_an_absolute_counter()
        {
            var cs = await _db.FreshAsync();

            var intervals = await CounterIntervals.GetAsync(cs, 6);

            Assert.Equal(4, intervals.Count);   // five samples make four intervals
            Assert.Equal(new DateTime(2026, 3, 2, 6, 0, 0), intervals[0].FromTime);
            Assert.Equal(new DateTime(2026, 3, 2, 6, 15, 0), intervals[0].ToTime);
            Assert.Equal(new[] { 120, 130, 30, 150 }, intervals.Select(i => i.Parts));
        }

        [Fact]
        public async Task Ex2_A_counter_that_went_down_was_reset_and_counted_from_zero()
        {
            var cs = await _db.FreshAsync();

            var reset = (await CounterIntervals.GetAsync(cs, 6))[2];

            // 1250 then 30. Not -1220 parts: the PLC restarted and has made 30 since.
            Assert.Equal(new DateTime(2026, 3, 2, 6, 45, 0), reset.ToTime);
            Assert.Equal(30, reset.Parts);
        }

        [Fact]
        public async Task Ex2_Running_total_adds_up_the_intervals_so_far()
        {
            var cs = await _db.FreshAsync();

            var intervals = await CounterIntervals.GetAsync(cs, 6);

            Assert.Equal(new[] { 120, 250, 280, 430 }, intervals.Select(i => i.RunningTotal));
        }

        [Fact]
        public async Task Ex2_Other_machines_samples_are_not_mixed_in()
        {
            var cs = await _db.FreshAsync();

            var intervals = await CounterIntervals.GetAsync(cs, 8);

            var only = Assert.Single(intervals);
            Assert.Equal(60, only.Parts);
            Assert.Equal(60, only.RunningTotal);
            Assert.Empty(await CounterIntervals.GetAsync(cs, 9));
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex3_DowntimeTests
    {
        private static readonly DateTime ShiftStart = new DateTime(2026, 3, 2, 6, 0, 0);
        private static readonly DateTime ShiftEnd = new DateTime(2026, 3, 2, 8, 0, 0);
        private readonly SqlServerDb _db;

        public Ex3_DowntimeTests(SqlServerDb db)
        {
            _db = db;
        }

        [Fact]
        public async Task Ex3_Downtime_per_machine_most_first()
        {
            var cs = await _db.FreshAsync();

            var report = await DowntimeReport.GetAsync(cs, ShiftStart, ShiftEnd);

            Assert.Equal(new[] { 6, 7 }, report.Select(r => r.MachineId));
            Assert.Equal(new[] { 2100, 960 }, report.Select(r => r.DownSeconds));
            Assert.Equal(new[] { 2, 3 }, report.Select(r => r.Stops));
        }

        [Fact]
        public async Task Ex3_A_stop_still_open_at_the_end_counts_until_the_end_of_the_window()
        {
            var cs = await _db.FreshAsync();

            // Filler 1 went into Fault at 07:40 and nothing has happened since: 20 minutes in this window.
            var filler = (await DowntimeReport.GetAsync(cs, new DateTime(2026, 3, 2, 7, 0, 0), ShiftEnd)).Single(r => r.MachineId == 6);

            Assert.Equal(20 * 60, filler.DownSeconds);
        }

        [Fact]
        public async Task Ex3_A_stop_that_began_before_the_window_counts_only_from_the_window_start()
        {
            var cs = await _db.FreshAsync();

            // The capper stopped at 05:50. Between 05:00 and 06:00 that is 10 minutes, not 20.
            var report = await DowntimeReport.GetAsync(cs, new DateTime(2026, 3, 2, 5, 0, 0), ShiftStart);

            var capper = Assert.Single(report);
            Assert.Equal(7, capper.MachineId);
            Assert.Equal(10 * 60, capper.DownSeconds);
            Assert.Equal(1, capper.Stops);
        }

        [Fact]
        public async Task Ex3_A_window_with_no_stops_gives_an_empty_report()
        {
            var cs = await _db.FreshAsync();

            Assert.Empty(await DowntimeReport.GetAsync(cs, new DateTime(2026, 3, 2, 6, 40, 0), new DateTime(2026, 3, 2, 6, 55, 0)));
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex4_EquipmentTreeTests
    {
        private readonly SqlServerDb _db;

        public Ex4_EquipmentTreeTests(SqlServerDb db)
        {
            _db = db;
        }

        [Fact]
        public async Task Ex4_Everything_under_an_area_at_any_depth()
        {
            var cs = await _db.FreshAsync();

            var tree = await EquipmentTree.GetSubtreeAsync(cs, 2);

            Assert.Equal(new[]
            {
                "Packaging",
                "Packaging / Line 1",
                "Packaging / Line 1 / Capper 1",
                "Packaging / Line 1 / Filler 1",
                "Packaging / Line 2",
                "Packaging / Line 2 / Filler 2",
            }, tree.Select(n => n.Path));
            Assert.Equal(new[] { 0, 1, 2, 2, 1, 2 }, tree.Select(n => n.Depth));
            Assert.Equal("Machine", tree[3].Level);
            Assert.Equal(6, tree[3].Id);
        }

        [Fact]
        public async Task Ex4_The_whole_plant_from_the_top()
        {
            var cs = await _db.FreshAsync();

            var tree = await EquipmentTree.GetSubtreeAsync(cs, 1);

            Assert.Equal(10, tree.Count);
            Assert.Equal("Plant / Processing / Oven", tree.Last().Path);
            Assert.Equal(3, tree.Max(n => n.Depth));
        }

        [Fact]
        public async Task Ex4_A_leaf_is_a_tree_of_one_and_an_unknown_id_is_empty()
        {
            var cs = await _db.FreshAsync();

            var mixer = Assert.Single(await EquipmentTree.GetSubtreeAsync(cs, 9));
            Assert.Equal("Mixer", mixer.Path);
            Assert.Equal(0, mixer.Depth);
            Assert.Empty(await EquipmentTree.GetSubtreeAsync(cs, 99));
        }

        [Fact]
        public async Task Ex4_A_loop_in_the_data_fails_fast_instead_of_running_for_ever()
        {
            var cs = await _db.FreshAsync();
            // Someone moved Packaging under Filler 1, which is itself under Packaging.
            await _db.ExecuteAsync("UPDATE dbo.Equipment SET ParentId = 6 WHERE Id = 2");

            var error = await Assert.ThrowsAsync<SqlException>(() => EquipmentTree.GetSubtreeAsync(cs, 2));

            Assert.Equal(530, error.Number);   // "The maximum recursion ... has been exhausted"
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex5_SettingsTests
    {
        private readonly SqlServerDb _db;

        public Ex5_SettingsTests(SqlServerDb db)
        {
            _db = db;
        }

        [Fact]
        public async Task Ex5_New_changed_and_unchanged_settings_are_told_apart()
        {
            var cs = await _db.FreshAsync();

            var result = await SettingsWriter.SaveAsync(cs, 6, new Dictionary<string, string>
            {
                ["Speed"] = "130",        // changed
                ["Temperature"] = "72",   // the same as before
                ["Pressure"] = "2.5",     // new
            });

            Assert.Equal(1, result.Inserted);
            Assert.Equal(1, result.Updated);
            Assert.Equal(1, result.Unchanged);
            Assert.Equal("130", await _db.ScalarAsync<string>("SELECT Value FROM dbo.MachineSettings WHERE MachineId = 6 AND Name = N'Speed'"));
            Assert.Equal("2.5", await _db.ScalarAsync<string>("SELECT Value FROM dbo.MachineSettings WHERE MachineId = 6 AND Name = N'Pressure'"));
        }

        [Fact]
        public async Task Ex5_Other_machines_and_settings_not_in_the_list_are_left_alone()
        {
            var cs = await _db.FreshAsync();

            await SettingsWriter.SaveAsync(cs, 6, new Dictionary<string, string> { ["Speed"] = "130" });

            Assert.Equal("90", await _db.ScalarAsync<string>("SELECT Value FROM dbo.MachineSettings WHERE MachineId = 7 AND Name = N'Speed'"));
            Assert.Equal(3, await _db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.MachineSettings"));
        }

        [Fact]
        public async Task Ex5_A_change_of_upper_and_lower_case_is_a_change()
        {
            var cs = await _db.FreshAsync();
            await SettingsWriter.SaveAsync(cs, 7, new Dictionary<string, string> { ["Mode"] = "auto" });

            var result = await SettingsWriter.SaveAsync(cs, 7, new Dictionary<string, string> { ["Mode"] = "AUTO" });

            Assert.Equal(1, result.Updated);
            Assert.Equal("AUTO", await _db.ScalarAsync<string>("SELECT Value FROM dbo.MachineSettings WHERE MachineId = 7 AND Name = N'Mode'"));
        }

        [Fact]
        public async Task Ex5_Three_thousand_settings_in_one_go()
        {
            var cs = await _db.FreshAsync();
            var many = Enumerable.Range(1, 3000).ToDictionary(i => "P" + i, i => i.ToString());

            // 3,000 x 2 ordinary parameters would break SQL Server's limit of 2,100. One table parameter does not.
            var result = await SettingsWriter.SaveAsync(cs, 8, many);

            Assert.Equal(3000, result.Inserted);
            Assert.Equal(3000, await _db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.MachineSettings WHERE MachineId = 8"));
        }

        [Fact]
        public async Task Ex5_An_empty_list_changes_nothing()
        {
            var cs = await _db.FreshAsync();

            var result = await SettingsWriter.SaveAsync(cs, 6, new Dictionary<string, string>());

            Assert.Equal(0, result.Inserted + result.Updated + result.Unchanged);
        }

        [Fact]
        public async Task Ex5_Saving_the_same_list_twice_is_harmless()
        {
            var cs = await _db.FreshAsync();
            var settings = new Dictionary<string, string> { ["Speed"] = "130", ["Pressure"] = "2.5" };

            await SettingsWriter.SaveAsync(cs, 6, settings);
            var again = await SettingsWriter.SaveAsync(cs, 6, settings);

            Assert.Equal(0, again.Inserted);
            Assert.Equal(0, again.Updated);
            Assert.Equal(2, again.Unchanged);
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex6_RecipeHistoryTests
    {
        private readonly SqlServerDb _db;

        public Ex6_RecipeHistoryTests(SqlServerDb db)
        {
            _db = db;
        }

        private Task<DateTime> ServerNowAsync()
        {
            return _db.ScalarAsync<DateTime>("SELECT SYSUTCDATETIME()");
        }

        private async Task ChangeRecipeAsync(decimal targetTemp, string by)
        {
            // A short pause, so that the versions are clearly apart in time.
            await _db.ExecuteAsync("WAITFOR DELAY '00:00:00.050'; UPDATE dbo.Recipes SET TargetTemp = " +
                                   targetTemp.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                                   ", ChangedBy = N'" + by + "' WHERE Id = 1; WAITFOR DELAY '00:00:00.050';");
        }

        [Fact]
        public async Task Ex6_The_recipe_as_it_was_at_a_moment_in_the_past()
        {
            var cs = await _db.FreshAsync();
            var beforeChanges = await ServerNowAsync();
            await ChangeRecipeAsync(90.0m, "ana");
            var betweenChanges = await ServerNowAsync();
            await ChangeRecipeAsync(88.0m, "ben");

            var first = await RecipeHistory.GetAsOfAsync(cs, 1, beforeChanges);
            var second = await RecipeHistory.GetAsOfAsync(cs, 1, betweenChanges);
            var now = await RecipeHistory.GetAsOfAsync(cs, 1, await ServerNowAsync());

            Assert.Equal(85.0m, first.TargetTemp);
            Assert.Equal("seed", first.ChangedBy);
            Assert.Equal(90.0m, second.TargetTemp);
            Assert.Equal("ana", second.ChangedBy);
            Assert.Equal(88.0m, now.TargetTemp);
            Assert.Equal("Tomato soup", now.Name);
        }

        [Fact]
        public async Task Ex6_Before_the_recipe_existed_there_is_nothing()
        {
            var cs = await _db.FreshAsync();

            Assert.Null(await RecipeHistory.GetAsOfAsync(cs, 1, new DateTime(2000, 1, 1)));
            Assert.Null(await RecipeHistory.GetAsOfAsync(cs, 2, await ServerNowAsync()));
        }

        [Fact]
        public async Task Ex6_Every_version_oldest_first_each_ending_where_the_next_begins()
        {
            var cs = await _db.FreshAsync();
            await ChangeRecipeAsync(90.0m, "ana");
            await ChangeRecipeAsync(88.0m, "ben");

            var history = await RecipeHistory.GetHistoryAsync(cs, 1);

            Assert.Equal(new[] { 85.0m, 90.0m, 88.0m }, history.Select(v => v.TargetTemp));
            Assert.Equal(new[] { "seed", "ana", "ben" }, history.Select(v => v.ChangedBy));
            Assert.Equal(history[0].ValidTo, history[1].ValidFrom);
            Assert.Equal(history[1].ValidTo, history[2].ValidFrom);
            Assert.Equal(9999, history[2].ValidTo.Year);   // the current version is valid "for ever"
        }
    }

    public class Ex7_CombineInCodeTests
    {
        // No database needed: the rows have already been read from two different systems.

        private static readonly WorkOrder[] Orders =
        {
            new WorkOrder("PO-1001", "Soup 400 g", 1200),
            new WorkOrder("PO-1002", "Soup 800 g", 600),
            new WorkOrder("PO-1003", "Sauce 250 g", 2000),
        };

        [Fact]
        public void Ex7_Each_order_with_its_lab_results_and_a_status()
        {
            var results = new[]
            {
                new LabResult("PO-1001", "salt", true),
                new LabResult("PO-1001", "viscosity", true),
                new LabResult("PO-1002", "salt", false),
                new LabResult("PO-1002", "viscosity", true),
            };

            var report = ReportJoiner.Combine(Orders, results);

            Assert.Equal(new[] { "PO-1001", "PO-1002", "PO-1003" }, report.Select(r => r.OrderNo));
            Assert.Equal(new[] { "released", "blocked", "not tested" }, report.Select(r => r.Status));
            Assert.Equal(new[] { 2, 1, 0 }, report.Select(r => r.Passed));
            Assert.Equal(new[] { 0, 1, 0 }, report.Select(r => r.Failed));
            Assert.Equal("Soup 800 g", report[1].Product);
        }

        [Fact]
        public void Ex7_Order_numbers_written_differently_by_the_two_systems_still_match()
        {
            var results = new[] { new LabResult("po-1002 ", "salt", true), new LabResult(" PO-1003", "salt", false) };

            var report = ReportJoiner.Combine(Orders, results);

            Assert.Equal(new[] { "not tested", "released", "blocked" }, report.Select(r => r.Status));
            Assert.Equal("PO-1002", report[1].OrderNo);   // the ERP spelling is kept
        }

        [Fact]
        public void Ex7_Results_for_other_orders_are_ignored()
        {
            var report = ReportJoiner.Combine(Orders, new[] { new LabResult("PO-9999", "salt", false) });

            Assert.Equal(3, report.Count);
            Assert.All(report, r => Assert.Equal("not tested", r.Status));
        }

        [Fact]
        public void Ex7_The_lab_results_are_read_once_not_once_per_order()
        {
            var orders = Enumerable.Range(1, 2000).Select(i => new WorkOrder("PO-" + i, "Soup", 100)).ToList();
            var results = new CountingSequence<LabResult>(
                Enumerable.Range(1, 6000).Select(i => new LabResult("PO-" + (i % 2000 + 1), "test " + i, i % 7 != 0)).ToList());

            var report = ReportJoiner.Combine(orders, results);

            Assert.Equal(1, results.Enumerations);
            Assert.Equal(2000, report.Count);
            Assert.Equal(6000, report.Sum(r => r.Passed + r.Failed));
        }
    }

    public class Ex8_LinqSqlTests
    {
        // No database needed: EF6 translates LINQ into SQL without connecting, and query.ToString()
        // shows the SQL. A query that EF6 cannot translate fails right here.

        private static string SqlOf<T>(IQueryable<T> query)
        {
            var sql = query.ToString();
            Assert.StartsWith("SELECT", sql.TrimStart());
            return sql;
        }

        [Fact]
        public void Ex8_Averages_are_grouped_by_the_database_not_in_memory()
        {
            using (var db = PlantContext.ForSqlOnly())
            {
                var sql = SqlOf(LinqReports.AverageTemperatures(db, new DateTime(2026, 3, 2), new DateTime(2026, 3, 3)));

                Assert.Contains("GROUP BY", sql);
                Assert.Contains("AVG(", sql);
                Assert.Contains("[dbo].[Equipment]", sql);
            }
        }

        [Fact]
        public void Ex8_Latest_readings_are_one_query_for_all_machines()
        {
            using (var db = PlantContext.ForSqlOnly())
            {
                var sql = SqlOf(LinqReports.LatestReadings(db));

                Assert.Contains("TOP (1)", sql);   // EF6 writes "the first of each group" as OUTER APPLY ... TOP (1)
            }
        }

        [Fact]
        public void Ex8_Readings_per_day_translate_without_DateTime_Date()
        {
            using (var db = PlantContext.ForSqlOnly())
            {
                // With r.ReadAt.Date this line throws NotSupportedException ("The specified type
                // member 'Date' is not supported in LINQ to Entities").
                var sql = SqlOf(LinqReports.ReadingsPerDay(db, 6));

                Assert.Contains("GROUP BY", sql);
                Assert.Contains("MAX(", sql);
            }
        }
    }

    [Collection(SqlServerCollection.Name)]
    public class Ex8_LinqResultTests
    {
        private readonly SqlServerDb _db;

        public Ex8_LinqResultTests(SqlServerDb db)
        {
            _db = db;
        }

        [Fact]
        public async Task Ex8_Average_temperature_per_machine_on_one_day()
        {
            var cs = await _db.FreshAsync();
            using (var db = PlantContext.Create(cs))
            {
                var averages = LinqReports.AverageTemperatures(db, new DateTime(2026, 3, 2), new DateTime(2026, 3, 3)).ToList();

                Assert.Equal(new[] { 6, 7, 8, 9 }, averages.Select(a => a.MachineId));
                Assert.Equal(new[] { 4, 2, 1, 1 }, averages.Select(a => a.Count));
                Assert.Equal(72.475m, averages[0].Average);
                Assert.Equal(40.6m, averages[1].Average);
                Assert.Equal("Filler 1", averages[0].MachineName);
            }
        }

        [Fact]
        public async Task Ex8_Latest_readings_agree_with_exercise_1()
        {
            var cs = await _db.FreshAsync();
            using (var db = PlantContext.Create(cs))
            {
                var latest = LinqReports.LatestReadings(db).ToList();

                Assert.Equal(new[] { 6, 7, 8, 9 }, latest.Select(r => r.MachineId));
                Assert.Equal(6L, latest[0].Id);   // the tie at 06:02 goes to the higher Id
                Assert.Equal(new[] { 73.4m, 41.2m, 69.9m, 55.0m }, latest.Select(r => r.Temperature));
            }
        }

        [Fact]
        public async Task Ex8_Readings_per_day_for_one_machine()
        {
            var cs = await _db.FreshAsync();
            using (var db = PlantContext.Create(cs))
            {
                var days = LinqReports.ReadingsPerDay(db, 6).ToList();

                Assert.Equal(new[] { new DateTime(2026, 3, 1), new DateTime(2026, 3, 2) }, days.Select(d => d.Day));
                Assert.Equal(new[] { 2, 4 }, days.Select(d => d.Count));
                Assert.Equal(new[] { 70.5m, 73.4m }, days.Select(d => d.Highest));
            }
        }
    }
}

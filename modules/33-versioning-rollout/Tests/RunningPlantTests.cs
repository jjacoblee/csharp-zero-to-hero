using System;
using System.Collections.Generic;
using System.Linq;
using M33.RunningPlant.Support;
using Newtonsoft.Json.Linq;
using Xunit;
#if USE_SOLUTIONS
using M33.RunningPlant.Solutions;
#else
using M33.RunningPlant.Exercises;
#endif

namespace M33.RunningPlant.Tests
{
    public class Ex1_TolerantReaderTests
    {
        private static ReadResult Read(string json)
        {
            return new TolerantReader().Read(json);
        }

        [Fact]
        public void Ex1_A_complete_message_is_read()
        {
            var result = Read("{\"version\":3,\"lineId\":\"L5\",\"good\":410,\"scrap\":9,\"shift\":\"Night\"}");
            Assert.True(result.Ok);
            Assert.Equal("L5", result.Report.LineId);
            Assert.Equal(410, result.Report.Good);
            Assert.Equal(9, result.Report.Scrap);
            Assert.Equal("Night", result.Report.Shift);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void Ex1_A_missing_optional_field_gets_its_default()
        {
            var result = Read("{\"version\":3,\"lineId\":\"L5\",\"good\":410,\"scrap\":9}");
            Assert.True(result.Ok);
            Assert.Equal("unknown", result.Report.Shift);
        }

        [Fact]
        public void Ex1_Unknown_fields_are_kept_not_rejected()
        {
            var result = Read("{\"version\":3,\"lineId\":\"L5\",\"good\":410,\"scrap\":9,\"oee\":0.83,\"operator\":{\"id\":7}}");
            Assert.True(result.Ok);
            Assert.Equal(new[] { "oee", "operator" }, result.Report.Unknown.Keys.OrderBy(k => k));
            Assert.Equal(0.83, result.Report.Unknown["oee"].Value<double>());
            Assert.Equal(7, result.Report.Unknown["operator"]["id"].Value<int>());
        }

        [Fact]
        public void Ex1_A_whole_number_written_with_a_decimal_point_is_accepted()
        {
            var result = Read("{\"version\":3,\"lineId\":\"L6\",\"good\":410.0,\"scrap\":0.0}");
            Assert.True(result.Ok);
            Assert.Equal(410, result.Report.Good);
        }

        [Fact]
        public void Ex1_Every_problem_is_reported_at_once()
        {
            var result = Read("{\"version\":3,\"good\":\"many\",\"scrap\":-1}");
            Assert.False(result.Ok);
            Assert.Null(result.Report);
            Assert.Contains("lineId is missing", result.Errors);
            Assert.Contains("good must be a whole number", result.Errors);
            Assert.Contains("scrap cannot be negative", result.Errors);
            Assert.Equal(3, result.Errors.Count);
        }

        [Fact]
        public void Ex1_A_fraction_of_a_part_is_not_a_count()
        {
            var result = Read("{\"version\":3,\"lineId\":\"L6\",\"good\":410.5,\"scrap\":0}");
            Assert.Equal(new[] { "good must be a whole number" }, result.Errors);
        }

        [Fact]
        public void Ex1_A_missing_count_is_reported()
        {
            var result = Read("{\"version\":3,\"lineId\":\"L6\",\"good\":null}");
            Assert.Contains("good is missing", result.Errors);
            Assert.Contains("scrap is missing", result.Errors);
        }

        [Fact]
        public void Ex1_An_old_version_is_refused_with_a_hint()
        {
            var result = Read("{\"version\":2,\"lineId\":\"L3\",\"good\":300,\"scrap\":12}");
            Assert.Equal(new[] { "version must be 3 (upgrade it first)" }, result.Errors);
        }

        [Fact]
        public void Ex1_Something_that_is_not_a_JSON_object_is_one_clear_error()
        {
            Assert.Equal(new[] { "not a JSON object" }, Read("garbage").Errors);
            Assert.Equal(new[] { "not a JSON object" }, Read("[1,2,3]").Errors);
        }

        [Fact]
        public void Ex1_ReadCount_on_its_own()
        {
            var errors = new List<string>();
            Assert.Equal(12, TolerantReader.ReadCount(JObject.Parse("{\"n\":12}"), "n", errors));
            Assert.Equal(0, TolerantReader.ReadCount(JObject.Parse("{\"n\":true}"), "n", errors));
            Assert.Equal(new[] { "n must be a whole number" }, errors);
        }
    }

    public class Ex2_MessageUpgraderTests
    {
        [Fact]
        public void Ex2_Version_1_count_included_the_rejects()
        {
            var v2 = MessageUpgrader.V1ToV2(JObject.Parse("{\"line\":\"L1\",\"count\":124,\"rejects\":4}"));
            Assert.Equal(2, v2.Value<int>("version"));
            Assert.Equal("L1", v2.Value<string>("lineId"));
            Assert.Equal(120, v2.Value<long>("good"));
            Assert.Equal(4, v2.Value<long>("scrap"));
            Assert.Null(v2["line"]);
            Assert.Null(v2["count"]);
        }

        [Fact]
        public void Ex2_Version_1_without_rejects_had_none()
        {
            var v2 = MessageUpgrader.V1ToV2(JObject.Parse("{\"line\":\"L2\",\"count\":50}"));
            Assert.Equal(50, v2.Value<long>("good"));
            Assert.Equal(0, v2.Value<long>("scrap"));
        }

        [Fact]
        public void Ex2_Other_fields_survive_an_upgrade_step()
        {
            var v2 = MessageUpgrader.V1ToV2(JObject.Parse("{\"line\":\"L2\",\"count\":50,\"site\":\"Berlin\"}"));
            Assert.Equal("Berlin", v2.Value<string>("site"));
        }

        [Fact]
        public void Ex2_A_step_does_not_change_its_input()
        {
            var v1 = JObject.Parse("{\"line\":\"L2\",\"count\":50}");
            MessageUpgrader.V1ToV2(v1);
            var v2 = JObject.Parse("{\"version\":2,\"lineId\":\"L3\",\"good\":1,\"scrap\":0}");
            MessageUpgrader.V2ToV3(v2);
            Assert.Equal("{\"line\":\"L2\",\"count\":50}", v1.ToString(Newtonsoft.Json.Formatting.None));
            Assert.Equal(2, v2.Value<int>("version"));
            Assert.Null(v2["shift"]);
        }

        [Fact]
        public void Ex2_Version_2_to_3_adds_the_shift()
        {
            var v3 = MessageUpgrader.V2ToV3(JObject.Parse("{\"version\":2,\"lineId\":\"L3\",\"good\":300,\"scrap\":12}"));
            Assert.Equal(3, v3.Value<int>("version"));
            Assert.Equal("unknown", v3.Value<string>("shift"));
            Assert.Equal(300, v3.Value<long>("good"));
        }

        [Fact]
        public void Ex2_Upgrade_lifts_version_1_all_the_way_to_3()
        {
            var v3 = JObject.Parse(new MessageUpgrader().Upgrade("{\"line\":\"L1\",\"count\":124,\"rejects\":4}"));
            Assert.Equal(3, v3.Value<int>("version"));
            Assert.Equal(120, v3.Value<long>("good"));
            Assert.Equal("unknown", v3.Value<string>("shift"));
        }

        [Fact]
        public void Ex2_A_current_message_passes_through_unchanged()
        {
            var json = "{\"version\":3,\"lineId\":\"L5\",\"good\":410,\"scrap\":9,\"shift\":\"Night\"}";
            Assert.Equal(json, new MessageUpgrader().Upgrade(json));
        }

        [Fact]
        public void Ex2_A_message_from_the_future_is_refused_not_guessed()
        {
            var error = Assert.Throws<NewerVersionException>(() => new MessageUpgrader().Upgrade("{\"version\":4,\"lineId\":\"L5\"}"));
            Assert.Equal(4, error.Version);
        }

        [Fact]
        public void Ex2_Upgraded_messages_are_readable_by_the_current_reader()
        {
            var upgraded = new MessageUpgrader().Upgrade("{\"version\":2,\"lineId\":\"L4\",\"good\":80,\"scrap\":1,\"oee\":0.83}");
            var result = new TolerantReader().Read(upgraded);
            Assert.True(result.Ok, string.Join("; ", result.Errors));
            Assert.Contains("oee", result.Report.Unknown.Keys);
        }
    }

    public class Ex3_ExpandContractTests
    {
        private static FakeTable OldTable()
        {
            var table = new FakeTable("Id", "Count");
            for (var id = 1; id <= 5; id++) table.Set(id, "Count", (long)(id * 100));
            return table;
        }

        [Fact]
        public void Ex3_Save_writes_both_columns_so_old_code_still_works()
        {
            var table = OldTable();
            table.AddColumn("GoodCount");
            new TransitionRepository(table).Save(9, 777);
            Assert.Equal(777L, table.Get(9, "GoodCount"));
            Assert.Equal(777L, table.Get(9, "Count"));
        }

        [Fact]
        public void Ex3_Load_reads_the_new_column_and_falls_back_to_the_old_one()
        {
            var table = OldTable();
            table.AddColumn("GoodCount");
            var repo = new TransitionRepository(table);
            repo.Save(2, 250);
            Assert.Equal(250, repo.Load(2));
            Assert.Equal(300, repo.Load(3));
        }

        [Fact]
        public void Ex3_A_row_written_by_old_code_after_the_expand_is_still_read_correctly()
        {
            var table = OldTable();
            table.AddColumn("GoodCount");
            table.Set(6, "Count", 600L);       // a plant still running v1 inserts a row
            Assert.Equal(600, new TransitionRepository(table).Load(6));
        }

        [Fact]
        public void Ex3_Backfill_copies_in_small_batches_until_done()
        {
            var table = OldTable();
            table.AddColumn("GoodCount");
            var repo = new TransitionRepository(table);

            Assert.Equal(2, repo.Backfill(2));
            Assert.Equal(2, repo.Backfill(2));
            Assert.Equal(1, repo.Backfill(2));
            Assert.Equal(0, repo.Backfill(2));
            Assert.All(table.Ids, id => Assert.Equal(table.Get(id, "Count"), table.Get(id, "GoodCount")));
        }

        [Fact]
        public void Ex3_Backfill_never_overwrites_a_value_the_new_code_wrote()
        {
            var table = OldTable();
            table.AddColumn("GoodCount");
            var repo = new TransitionRepository(table);
            table.Set(1, "GoodCount", 111L);     // written by new code
            repo.Backfill(100);
            Assert.Equal(111L, table.Get(1, "GoodCount"));
        }

        [Fact]
        public void Ex3_Backfill_writes_only_the_rows_it_changes()
        {
            var table = OldTable();
            table.AddColumn("GoodCount");
            var before = table.Writes;
            new TransitionRepository(table).Backfill(3);
            Assert.Equal(3, table.Writes - before);
        }

        [Fact]
        public void Ex3_Contract_waits_for_the_backfill()
        {
            var table = OldTable();
            table.AddColumn("GoodCount");
            var running = new[] { AppVersion.Transition, AppVersion.Transition };
            Assert.False(ExpandContract.CanContract(table, running));
            new TransitionRepository(table).Backfill(100);
            Assert.True(ExpandContract.CanContract(table, running));
        }

        [Fact]
        public void Ex3_Contract_waits_for_the_last_old_program()
        {
            var table = OldTable();
            table.AddColumn("GoodCount");
            new TransitionRepository(table).Backfill(100);
            Assert.False(ExpandContract.CanContract(table, new[] { AppVersion.Transition, AppVersion.OldColumnOnly }));
            Assert.True(ExpandContract.CanContract(table, new[] { AppVersion.Transition, AppVersion.NewColumnOnly }));
        }

        [Fact]
        public void Ex3_No_contract_before_the_expand()
        {
            Assert.False(ExpandContract.CanContract(OldTable(), new[] { AppVersion.NewColumnOnly }));
        }
    }

    public class Ex4_RolloutFlagsTests
    {
        private static RolloutFlags Flags()
        {
            var flags = new RolloutFlags();
            flags.Define("new-oee-screen", new FlagRule(false)
                .ForPlant("berlin", true)
                .ForLine("berlin", "L3", false)
                .ForLine("austin", "L1", true));
            flags.Define("everywhere", new FlagRule(true));
            return flags;
        }

        [Fact]
        public void Ex4_The_global_default_applies_without_overrides()
        {
            var d = Flags().Decide("new-oee-screen", "austin", "L2");
            Assert.False(d.On);
            Assert.Equal(FlagReason.GlobalDefault, d.Because);
            Assert.True(Flags().IsOn("everywhere", "austin", "L2"));
        }

        [Fact]
        public void Ex4_A_plant_override_beats_the_default()
        {
            var d = Flags().Decide("new-oee-screen", "berlin", "L1");
            Assert.True(d.On);
            Assert.Equal(FlagReason.PlantOverride, d.Because);
        }

        [Fact]
        public void Ex4_A_line_override_beats_the_plant()
        {
            var d = Flags().Decide("new-oee-screen", "berlin", "L3");
            Assert.False(d.On);
            Assert.Equal(FlagReason.LineOverride, d.Because);
            Assert.True(Flags().IsOn("new-oee-screen", "austin", "L1"));
        }

        [Fact]
        public void Ex4_Names_are_not_case_sensitive()
        {
            Assert.True(Flags().IsOn("New-OEE-Screen", "Berlin", "l1"));
            Assert.False(Flags().IsOn("new-oee-screen", "BERLIN", "l3"));
        }

        [Fact]
        public void Ex4_An_unknown_feature_is_off()
        {
            var d = Flags().Decide("new-oee-sreen", "berlin", "L1");
            Assert.False(d.On);
            Assert.Equal(FlagReason.UnknownFeature, d.Because);
        }

        [Fact]
        public void Ex4_The_kill_switch_beats_everything()
        {
            var flags = new RolloutFlags();
            flags.Define("new-oee-screen", new FlagRule(true).ForPlant("berlin", true).ForLine("berlin", "L3", true).Kill());
            var d = flags.Decide("new-oee-screen", "berlin", "L3");
            Assert.False(d.On);
            Assert.Equal(FlagReason.KillSwitch, d.Because);
        }

        [Fact]
        public void Ex4_Redefining_a_rule_takes_effect_at_once()
        {
            var flags = Flags();
            flags.Define("new-oee-screen", new FlagRule(true));
            Assert.True(flags.IsOn("new-oee-screen", "berlin", "L3"));
        }
    }

    public class Ex5_ReleaseSwitcherTests
    {
        private static ReleaseSwitcher Switcher(FakeSlotHost host)
        {
            return new ReleaseSwitcher(host, healthChecks: 10, healthyInARow: 3, watchChecks: 5, maxErrorRate: 0.02);
        }

        [Fact]
        public void Ex5_A_good_release_moves_the_traffic_to_the_other_slot()
        {
            var host = new FakeSlotHost("blue", "2.4.0");
            var result = Switcher(host).Release("2.5.0");

            Assert.Equal(ReleaseOutcome.Completed, result.Outcome);
            Assert.Equal("green", result.ActiveSlot);
            Assert.Equal("2.5.0", result.ActiveVersion);
            Assert.Equal("2.4.0", host.VersionIn("blue"));
            Assert.True(host.IsRunning("blue"), "Keep the previous version running for a quick rollback.");
        }

        [Fact]
        public void Ex5_The_steps_happen_in_a_safe_order()
        {
            var host = new FakeSlotHost("blue", "2.4.0");
            Switcher(host).Release("2.5.0");
            Assert.Equal(new[] { "install 2.5.0 in green", "start green", "route to green" }, host.Log);
        }

        [Fact]
        public void Ex5_A_version_that_never_gets_healthy_never_gets_traffic()
        {
            var host = new FakeSlotHost("blue", "2.4.0");
            host.ScriptHealth("2.5.0", false);
            var result = Switcher(host).Release("2.5.0");

            Assert.Equal(ReleaseOutcome.NeverHealthy, result.Outcome);
            Assert.Equal("blue", host.ActiveSlot);
            Assert.False(host.IsRunning("green"));
            Assert.DoesNotContain("route to green", host.Log);
        }

        [Fact]
        public void Ex5_Health_must_hold_several_times_in_a_row()
        {
            var host = new FakeSlotHost("blue", "2.4.0");
            host.ScriptHealth("2.5.0", true, true, false, true, true, false, true, true, false, true);
            Assert.Equal(ReleaseOutcome.NeverHealthy, Switcher(host).Release("2.5.0").Outcome);
        }

        [Fact]
        public void Ex5_A_slow_start_is_fine_if_it_settles()
        {
            var host = new FakeSlotHost("blue", "2.4.0");
            host.ScriptHealth("2.5.0", false, false, false, false, true, true, true);
            Assert.Equal(ReleaseOutcome.Completed, Switcher(host).Release("2.5.0").Outcome);
        }

        [Fact]
        public void Ex5_Errors_after_the_switch_roll_back_automatically()
        {
            var host = new FakeSlotHost("blue", "2.4.0");
            host.ScriptErrors("2.5.0", 0.0, 0.01, 0.30);
            var result = Switcher(host).Release("2.5.0");

            Assert.Equal(ReleaseOutcome.RolledBack, result.Outcome);
            Assert.Equal("blue", result.ActiveSlot);
            Assert.Equal("2.4.0", result.ActiveVersion);
            Assert.False(host.IsRunning("green"));
            Assert.Equal(new[] { "install 2.5.0 in green", "start green", "route to green", "route to blue", "stop green" }, host.Log);
        }

        [Fact]
        public void Ex5_An_error_rate_exactly_at_the_limit_is_tolerated()
        {
            var host = new FakeSlotHost("blue", "2.4.0");
            host.ScriptErrors("2.5.0", 0.02);
            Assert.Equal(ReleaseOutcome.Completed, Switcher(host).Release("2.5.0").Outcome);
        }

        [Fact]
        public void Ex5_A_manual_rollback_goes_back_to_the_previous_version()
        {
            var host = new FakeSlotHost("blue", "2.4.0");
            var switcher = Switcher(host);
            switcher.Release("2.5.0");

            Assert.True(switcher.Rollback());
            Assert.Equal("blue", host.ActiveSlot);
            Assert.Equal("2.4.0", host.VersionIn(host.ActiveSlot));
        }

        [Fact]
        public void Ex5_There_is_nothing_to_roll_back_to_on_a_fresh_server()
        {
            var host = new FakeSlotHost("blue", "2.4.0");
            Assert.False(Switcher(host).Rollback());
            Assert.Equal("blue", host.ActiveSlot);
        }

        [Fact]
        public void Ex5_The_next_release_goes_into_the_slot_that_is_now_idle()
        {
            var host = new FakeSlotHost("blue", "2.4.0");
            var switcher = Switcher(host);
            switcher.Release("2.5.0");
            var result = switcher.Release("2.6.0");
            Assert.Equal("blue", result.ActiveSlot);
            Assert.Equal("2.6.0", result.ActiveVersion);
            Assert.Equal("2.5.0", host.VersionIn("green"));
        }
    }

    public class Ex6_CompatibilitySuiteTests
    {
        [Fact]
        public void Ex6_Todays_code_reads_every_message_ever_sent()
        {
            var failures = CompatibilitySuite.Run(SavedPayloads.All(), CompatibilitySuite.Pipeline);
            Assert.Empty(failures);
        }

        [Fact]
        public void Ex6_A_pipeline_that_throws_is_reported_by_name_and_the_run_goes_on()
        {
            var payloads = SavedPayloads.All().Take(3).ToList();
            var failures = CompatibilitySuite.Run(payloads, json => { throw new FormatException("bad"); });

            Assert.Equal(3, failures.Count);
            Assert.Equal("v1 from the 2019 collector: threw FormatException: bad", failures[0]);
        }

        [Fact]
        public void Ex6_A_wrong_meaning_is_caught_even_when_nothing_throws()
        {
            // A "simplified" v1 conversion that forgot that count included the rejects.
            Func<string, ProductionReport> forgetful = json =>
            {
                var o = JObject.Parse(json);
                return new ProductionReport(o.Value<string>("line"), o.Value<long>("count"), o["rejects"] == null ? 0 : o.Value<long>("rejects"), "unknown", null);
            };

            var failures = CompatibilitySuite.Run(SavedPayloads.All().Take(1), forgetful);
            Assert.Equal(new[] { "v1 from the 2019 collector: good expected 120, got 124" }, failures);
        }

        [Fact]
        public void Ex6_Each_wrong_field_is_its_own_line()
        {
            var payload = new SavedPayload("sample", "{}", "L1", 10, 2);
            var failures = CompatibilitySuite.Run(new[] { payload }, json => new ProductionReport("L9", 11, 3, "unknown", null));
            Assert.Equal(new[]
            {
                "sample: lineId expected L1, got L9",
                "sample: good expected 10, got 11",
                "sample: scrap expected 2, got 3",
            }, failures);
        }

        [Fact]
        public void Ex6_A_message_from_the_future_shows_up_as_a_clear_failure()
        {
            var future = new SavedPayload("v4 from the pilot plant", "{\"version\":4,\"lineId\":\"L9\",\"good\":1,\"scrap\":0}", "L9", 1, 0);
            var failures = CompatibilitySuite.Run(new[] { future }, CompatibilitySuite.Pipeline);
            Assert.Single(failures);
            Assert.StartsWith("v4 from the pilot plant: threw NewerVersionException", failures[0]);
        }
    }
}

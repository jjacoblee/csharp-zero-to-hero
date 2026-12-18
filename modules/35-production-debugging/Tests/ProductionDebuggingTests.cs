using System;
using System.Collections.Generic;
using System.Linq;
using M35.ProductionDebugging.Support;
using Xunit;
#if USE_SOLUTIONS
using M35.ProductionDebugging.Solutions;
#else
using M35.ProductionDebugging.Exercises;
#endif

namespace M35.ProductionDebugging.Tests
{
    public class Ex1_AlertRuleTests
    {
        private static AlertChange[] Feed(AlertRule rule, params double[] values)
        {
            return values.Select(rule.Observe).ToArray();
        }

        [Fact]
        public void One_sample_above_the_limit_does_not_fire()
        {
            var rule = new AlertRule(fireAbove: 100, clearBelow: 60, forSamples: 3);

            Assert.Equal(new[] { AlertChange.None, AlertChange.None }, Feed(rule, 150, 40));
            Assert.False(rule.Firing);
        }

        [Fact]
        public void It_fires_after_enough_samples_above_in_a_row()
        {
            var rule = new AlertRule(100, 60, 3);

            Assert.Equal(new[] { AlertChange.None, AlertChange.None, AlertChange.Fired }, Feed(rule, 120, 130, 125));
            Assert.True(rule.Firing);
        }

        [Fact]
        public void A_dip_resets_the_count()
        {
            var rule = new AlertRule(100, 60, 3);

            Feed(rule, 120, 130, 90, 120, 130);

            Assert.False(rule.Firing);
            Assert.Equal(AlertChange.Fired, rule.Observe(140));
        }

        [Fact]
        public void It_reports_Fired_only_once()
        {
            var rule = new AlertRule(100, 60, 2);

            Assert.Equal(new[] { AlertChange.None, AlertChange.Fired, AlertChange.None, AlertChange.None }, Feed(rule, 120, 120, 120, 120));
        }

        [Fact]
        public void Between_the_limits_it_keeps_firing()
        {
            var rule = new AlertRule(100, 60, 2);
            Feed(rule, 120, 120);

            Assert.Equal(new[] { AlertChange.None, AlertChange.None, AlertChange.None }, Feed(rule, 90, 80, 70));
            Assert.True(rule.Firing);
        }

        [Fact]
        public void It_clears_after_enough_samples_below_the_lower_limit()
        {
            var rule = new AlertRule(100, 60, 2);
            Feed(rule, 120, 120);

            Assert.Equal(new[] { AlertChange.None, AlertChange.Cleared }, Feed(rule, 50, 40));
            Assert.False(rule.Firing);
        }

        [Fact]
        public void A_value_hovering_at_the_limit_does_not_flap()
        {
            var rule = new AlertRule(100, 60, 2);

            var changes = Feed(rule, 101, 101, 99, 101, 99, 101, 99, 101);

            Assert.Equal(1, changes.Count(c => c == AlertChange.Fired));
            Assert.DoesNotContain(AlertChange.Cleared, changes);
        }

        [Fact]
        public void Missing_data_resets_the_counts()
        {
            var rule = new AlertRule(100, 60, 2);

            Feed(rule, 120, double.NaN, 120);

            Assert.False(rule.Firing);
        }

        [Fact]
        public void Missing_data_does_not_clear_a_firing_alert()
        {
            var rule = new AlertRule(100, 60, 2);
            Feed(rule, 120, 120);

            Feed(rule, double.NaN, double.NaN, double.NaN);

            Assert.True(rule.Firing);
        }
    }

    public class Ex2_LatencyTests
    {
        private static readonly double[] Ten = { 12, 3, 7, 1, 9, 5, 10, 2, 8, 4 };

        [Fact]
        public void The_median_of_ten_values_is_the_fifth_smallest()
        {
            Assert.Equal(5, LatencyStats.Percentile(Ten, 50));
        }

        [Fact]
        public void Nearest_rank_rounds_the_rank_up()
        {
            Assert.Equal(10, LatencyStats.Percentile(Ten, 81));   // ceiling(8.1) = 9th value
            Assert.Equal(12, LatencyStats.Percentile(Ten, 95));   // ceiling(9.5) = 10th
            Assert.Equal(1, LatencyStats.Percentile(Ten, 1));
        }

        [Fact]
        public void The_100th_percentile_is_the_maximum()
        {
            Assert.Equal(12, LatencyStats.Percentile(Ten, 100));
        }

        [Fact]
        public void The_callers_list_is_not_sorted_in_place()
        {
            var values = new List<double>(Ten);

            LatencyStats.Percentile(values, 50);

            Assert.Equal(Ten, values);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        [InlineData(101)]
        public void A_percentile_outside_0_to_100_is_refused(double p)
        {
            Assert.Throws<ArgumentException>(() => LatencyStats.Percentile(Ten, p));
        }

        [Fact]
        public void No_values_is_refused()
        {
            Assert.Throws<ArgumentException>(() => LatencyStats.Percentile(new double[0], 50));
        }

        [Fact]
        public void The_average_hides_what_p99_shows()
        {
            var values = Enumerable.Repeat(20.0, 98).Concat(new[] { 4000.0, 4000.0 }).ToList();

            Assert.Equal(99.6, values.Average(), 1);
            Assert.Equal(20, LatencyStats.Percentile(values, 50));
            Assert.Equal(4000, LatencyStats.Percentile(values, 99));
        }

        [Fact]
        public void By_breaks_requests_down_slowest_first()
        {
            var requests = new List<RequestRecord>();
            for (var i = 0; i < 100; i++) requests.Add(new RequestRecord("/orders", i % 2 == 0 ? "L1" : "L4", 20 + i % 10));
            requests.Add(new RequestRecord("/orders", "L4", 3000));
            requests.Add(new RequestRecord("/orders", "L4", 3200));

            var rows = LatencyStats.By(requests, r => r.LineId);

            Assert.Equal(new[] { "L4", "L1" }, rows.Select(r => r.Key));
            Assert.Equal(52, rows[0].Count);
            Assert.Equal(3200, rows[0].P99);
            Assert.Equal(50, rows[1].Count);
            Assert.Equal(28, rows[1].P99);
        }

        [Fact]
        public void By_orders_equal_p99_by_key()
        {
            var requests = new[] { new RequestRecord("/b", "L1", 10), new RequestRecord("/a", "L1", 10) };

            Assert.Equal(new[] { "/a", "/b" }, LatencyStats.By(requests, r => r.Endpoint).Select(r => r.Key));
        }
    }

    public class Ex3_WaitGraphTests
    {
        [Fact]
        public void Two_threads_waiting_for_each_other_are_a_deadlock()
        {
            var cycle = WaitGraph.FindDeadlock(Samples.HungService());

            Assert.Equal(new[]
            {
                "T1 (order poller) holds OrderQueue, waits for LineCache",
                "T5 (line sync) holds LineCache, waits for OrderQueue",
            }, cycle);
        }

        [Fact]
        public void A_cycle_of_three_starts_at_the_first_name()
        {
            var threads = new[]
            {
                new ThreadState("T7", "A", "C"),
                new ThreadState("T3", "B", "A"),
                new ThreadState("T5", "C", "B"),
            };

            Assert.Equal(new[]
            {
                "T3 holds A, waits for B",
                "T5 holds B, waits for C",
                "T7 holds C, waits for A",
            }, WaitGraph.FindDeadlock(threads));
        }

        [Fact]
        public void A_long_wait_is_not_a_deadlock()
        {
            var threads = new[]
            {
                new ThreadState("T1", "Db", "Queue"),
                new ThreadState("T2", null, "Db") { Doing = "in SqlCommand.ExecuteReader" },
                new ThreadState("T3", "Queue"),
            };

            Assert.Empty(WaitGraph.FindDeadlock(threads));
        }

        [Fact]
        public void Nobody_waiting_is_not_a_deadlock()
        {
            Assert.Empty(WaitGraph.FindDeadlock(new[] { new ThreadState("T1", null, "A") }));
        }

        [Fact]
        public void A_thread_stuck_behind_the_deadlock_is_not_part_of_it()
        {
            var cycle = WaitGraph.FindDeadlock(Samples.HungService());

            Assert.DoesNotContain(cycle, line => line.StartsWith("T9"));
            Assert.DoesNotContain(cycle, line => line.StartsWith("T12"));
        }

        [Fact]
        public void The_head_blocker_is_the_thread_that_is_not_waiting()
        {
            var threads = new[]
            {
                new ThreadState("T3", "Queue"),
                new ThreadState("T1", "Db", "Queue"),
                new ThreadState("T2", null, "Db") { Doing = "in SqlCommand.ExecuteReader" },
            };

            Assert.Equal("T2: in SqlCommand.ExecuteReader", WaitGraph.HeadBlocker(threads, "T3"));
        }

        [Fact]
        public void A_thread_that_is_not_waiting_is_its_own_answer()
        {
            var threads = new[] { new ThreadState("T1", null, "A") };

            Assert.Equal("T1", WaitGraph.HeadBlocker(threads, "T1"));
        }

        [Fact]
        public void Behind_a_deadlock_the_answer_is_deadlock()
        {
            Assert.Equal("deadlock", WaitGraph.HeadBlocker(Samples.HungService(), "T9 (HTTP request)"));
        }

        [Fact]
        public void A_lock_nobody_holds_is_reported()
        {
            var threads = new[] { new ThreadState("T1", "Signal") };

            Assert.Equal("Signal: not held (lost wake-up?)", WaitGraph.HeadBlocker(threads, "T1"));
        }

        [Fact]
        public void An_unknown_thread_is_refused()
        {
            Assert.Throws<ArgumentException>(() => WaitGraph.HeadBlocker(Samples.HungService(), "T99"));
        }
    }

    public class Ex4_LeakTests
    {
        private static readonly DateTime Eight = new DateTime(2026, 3, 14, 8, 0, 0);

        private static HeapSnapshot At(int hour, params object[] typeThenBytes)
        {
            var bytes = new Dictionary<string, long>();
            for (var i = 0; i < typeThenBytes.Length; i += 2) bytes[(string)typeThenBytes[i]] = Convert.ToInt64(typeThenBytes[i + 1]);
            return new HeapSnapshot(Eight.AddHours(hour), bytes);
        }

        [Fact]
        public void The_type_that_grows_every_hour_is_the_suspect()
        {
            var suspects = LeakFinder.Suspects(Samples.FourHours(), 1000000);

            var suspect = Assert.Single(suspects);
            Assert.Equal("TagChangedHandler", suspect.Type);
            Assert.Equal(2100000, suspect.FirstBytes);
            Assert.Equal(8600000, suspect.LastBytes);
            Assert.Equal(6500000 / 3.0, suspect.BytesPerHour, 3);
        }

        [Fact]
        public void The_biggest_type_is_not_a_suspect_if_it_does_not_keep_growing()
        {
            var suspects = LeakFinder.Suspects(Samples.FourHours(), 0);

            Assert.DoesNotContain(suspects, s => s.Type == "System.Byte[]");
            Assert.DoesNotContain(suspects, s => s.Type == "LineCacheEntry");   // grew overall, dipped once
        }

        [Fact]
        public void Small_growth_is_ignored()
        {
            var suspects = LeakFinder.Suspects(new[] { At(0, "A", 100), At(1, "A", 200) }, 1000);

            Assert.Empty(suspects);
        }

        [Fact]
        public void Snapshots_are_taken_in_time_order_whatever_order_they_come_in()
        {
            var suspects = LeakFinder.Suspects(new[] { At(2, "A", 3000), At(0, "A", 1000), At(1, "A", 2000) }, 1);

            Assert.Equal(1000, Assert.Single(suspects).BytesPerHour, 3);
        }

        [Fact]
        public void A_type_missing_from_a_snapshot_counts_as_zero_there()
        {
            var suspects = LeakFinder.Suspects(new[] { At(0, "A", 1), At(1, "A", 2, "New", 500), At(2, "A", 3, "New", 900) }, 100);

            Assert.Equal("New", Assert.Single(suspects).Type);
        }

        [Fact]
        public void Suspects_are_sorted_fastest_growing_first()
        {
            var suspects = LeakFinder.Suspects(new[] { At(0, "Slow", 0, "Fast", 0), At(1, "Slow", 10, "Fast", 50) }, 1);

            Assert.Equal(new[] { "Fast", "Slow" }, suspects.Select(s => s.Type));
        }

        [Fact]
        public void One_snapshot_is_not_a_trend()
        {
            Assert.Throws<ArgumentException>(() => LeakFinder.Suspects(new[] { At(0, "A", 1) }, 0));
            Assert.Throws<ArgumentException>(() => LeakFinder.Suspects(new[] { At(0, "A", 1), At(0, "A", 2) }, 0));
        }
    }

    public class Ex5_ChangeHuntTests
    {
        private static readonly DateTime Tue = new DateTime(2026, 3, 10, 0, 0, 0);

        private static readonly ChangeRecord[] Log =
        {
            new ChangeRecord(Tue.AddHours(10), "MES service 4.2.0", "release"),
            new ChangeRecord(Tue.AddHours(30), "Windows updates on MES-01", "IT"),
            new ChangeRecord(Tue.AddHours(26), "line 4 added to LineCache config", "Anna"),
            new ChangeRecord(Tue.AddHours(50), "PLC firmware on line 2", "controls"),
        };

        [Fact]
        public void Between_lists_the_changes_in_the_window_oldest_first()
        {
            var changes = ChangeHunt.Between(Log, Tue.AddHours(20), Tue.AddHours(40));

            Assert.Equal(new[] { "line 4 added to LineCache config", "Windows updates on MES-01" }, changes.Select(c => c.What));
        }

        [Fact]
        public void A_change_at_the_last_good_moment_is_not_a_suspect_one_at_the_first_bad_is()
        {
            var changes = ChangeHunt.Between(Log, Tue.AddHours(10), Tue.AddHours(26));

            Assert.Equal(new[] { "line 4 added to LineCache config" }, changes.Select(c => c.What));
        }

        [Fact]
        public void Between_refuses_a_window_the_wrong_way_round()
        {
            Assert.Throws<ArgumentException>(() => ChangeHunt.Between(Log, Tue.AddHours(40), Tue.AddHours(20)));
        }

        [Theory]
        [InlineData(2, 1)]
        [InlineData(10, 1)]
        [InlineData(10, 9)]
        [InlineData(1000, 1)]
        [InlineData(1000, 371)]
        [InlineData(1000, 999)]
        public void FirstBad_finds_the_first_bad_version(int count, int firstBad)
        {
            var versions = Enumerable.Range(0, count).ToList();

            Assert.Equal(firstBad, ChangeHunt.FirstBad(versions, v => v >= firstBad));
        }

        [Fact]
        public void FirstBad_needs_about_log2_tests()
        {
            var versions = Enumerable.Range(0, 1000).ToList();
            var tests = 0;

            ChangeHunt.FirstBad(versions, v => { tests++; return v >= 371; });

            Assert.True(tests <= 10, "Took " + tests + " tests; 1,000 versions need at most 10.");
        }

        [Fact]
        public void FirstBad_never_tests_the_known_ends()
        {
            var tested = new List<int>();

            ChangeHunt.FirstBad(Enumerable.Range(0, 50).ToList(), v => { tested.Add(v); return v >= 20; });

            Assert.DoesNotContain(0, tested);
            Assert.DoesNotContain(49, tested);
        }

        [Fact]
        public void FirstBad_needs_a_good_and_a_bad_version()
        {
            Assert.Throws<ArgumentException>(() => ChangeHunt.FirstBad(new[] { 1 }, v => true));
        }
    }

    public class Ex6_TimelineTests
    {
        private static readonly DateTime T = new DateTime(2026, 3, 14, 2, 0, 0);

        private static readonly LogLine[] Lines =
        {
            new LogLine("MES-01", T.AddSeconds(10), "o-4711", "order 4711 sent to line 3"),
            new LogLine("LINE-PC-3", T.AddSeconds(4), "o-4711", "order 4711 received"),
            new LogLine("MES-01", T.AddSeconds(2), "o-4711", "order 4711 created"),
            new LogLine("MES-01", T.AddSeconds(3), "o-4712", "order 4712 created"),
        };

        // LINE-PC-3's clock is 8 seconds behind (it lost its time sync).
        private static readonly Dictionary<string, TimeSpan> Clocks = new Dictionary<string, TimeSpan>
        {
            { "LINE-PC-3", TimeSpan.FromSeconds(-8) },
        };

        [Fact]
        public void Without_correction_the_line_receives_the_order_before_it_was_sent()
        {
            var raw = IncidentTimeline.Build(Lines, new Dictionary<string, TimeSpan>(), "o-4711");

            Assert.Equal(new[] { "order 4711 created", "order 4711 received", "order 4711 sent to line 3" }, raw.Select(e => e.Text));
        }

        [Fact]
        public void Corrected_clocks_put_the_events_in_their_real_order()
        {
            var timeline = IncidentTimeline.Build(Lines, Clocks, "o-4711");

            Assert.Equal(new[] { "order 4711 created", "order 4711 sent to line 3", "order 4711 received" }, timeline.Select(e => e.Text));
            Assert.Equal(T.AddSeconds(12), timeline[2].At);
        }

        [Fact]
        public void A_clock_that_is_ahead_is_moved_back()
        {
            var clocks = new Dictionary<string, TimeSpan> { { "MES-01", TimeSpan.FromSeconds(5) } };

            var timeline = IncidentTimeline.Build(new[] { Lines[0] }, clocks, null);

            Assert.Equal(T.AddSeconds(5), timeline[0].At);
        }

        [Fact]
        public void No_correlation_id_means_every_line()
        {
            Assert.Equal(4, IncidentTimeline.Build(Lines, Clocks, null).Count);
        }

        [Fact]
        public void Lines_at_the_same_moment_keep_their_order()
        {
            var same = new[] { new LogLine("A", T, null, "first"), new LogLine("B", T, null, "second"), new LogLine("C", T, null, "third") };

            Assert.Equal(new[] { "first", "second", "third" }, IncidentTimeline.Build(same, Clocks, null).Select(e => e.Text));
        }

        [Fact]
        public void Render_shows_time_since_the_first_entry()
        {
            var lines = IncidentTimeline.Render(IncidentTimeline.Build(Lines, Clocks, "o-4711"));

            Assert.Equal(new[]
            {
                "T+00:00:00.000 [MES-01] order 4711 created",
                "T+00:00:08.000 [MES-01] order 4711 sent to line 3",
                "T+00:00:10.000 [LINE-PC-3] order 4711 received",
            }, lines);
        }

        [Fact]
        public void Render_shows_milliseconds_and_hours()
        {
            var timeline = new[]
            {
                new TimelineEntry(T, "A", "alarm"),
                new TimelineEntry(T.AddHours(1).AddMinutes(2).AddSeconds(3).AddMilliseconds(45), "B", "restart"),
            };

            Assert.Equal("T+01:02:03.045 [B] restart", IncidentTimeline.Render(timeline)[1]);
        }

        [Fact]
        public void An_empty_timeline_renders_nothing()
        {
            Assert.Empty(IncidentTimeline.Render(new TimelineEntry[0]));
        }
    }
}

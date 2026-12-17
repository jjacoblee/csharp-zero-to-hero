using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using M35.ProductionDebugging.Solutions;
using M35.ProductionDebugging.Support;
using Xunit;

// Run with:  make examples M=35     (Windows: .\course examples 35)
// The examples use the finished classes from the Solutions folder, so they always run.
// Read the output: one incident, from the first alarm to the review, in six steps.

namespace M35.ProductionDebugging.Examples
{
    public class IncidentTour
    {
        private readonly ITestOutputHelper _output;

        public IncidentTour(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public void Step1_an_alert_that_calls_once_and_at_the_right_time()
        {
            // The order queue length, once a minute, from 01:50. Normal is 5 to 40; it gets stuck at 02:01.
            var queue = new double[] { 12, 30, 95, 20, 110, 15, 40, 8, 25, 60, 18, 120, 180, 260, 340, 420, 505, 590, 600 };
            var naive = new AlertRule(fireAbove: 80, clearBelow: 80, forSamples: 1);
            var good = new AlertRule(fireAbove: 80, clearBelow: 40, forSamples: 3);

            var start = new DateTime(2026, 3, 14, 1, 50, 0);
            int naivePages = 0;
            for (var i = 0; i < queue.Length; i++)
            {
                if (naive.Observe(queue[i]) == AlertChange.Fired) naivePages++;
                if (good.Observe(queue[i]) == AlertChange.Fired)
                {
                    _output.WriteLine("Fired at " + start.AddMinutes(i).ToString("HH:mm") + ", queue " + queue[i] + " and climbing.");
                }
            }

            _output.WriteLine("A plain 'above 80' alert paged " + naivePages + " times, twice for normal spikes. People learn to ignore that.");
            Assert.True(good.Firing);
        }

        [Fact]
        public void Step2_the_average_says_fine_the_p99_says_otherwise()
        {
            var random = new Random(35);
            var requests = new List<RequestRecord>();
            foreach (var line in new[] { "L1", "L2", "L3", "L4" })
            {
                for (var i = 0; i < 500; i++)
                {
                    var slow = line == "L4" && i % 20 == 0;   // L4 waits on the stuck queue now and then
                    requests.Add(new RequestRecord("/orders/next", line, slow ? 8000 + random.Next(2000) : 15 + random.Next(30)));
                }
            }

            var ms = requests.Select(r => r.Milliseconds).ToList();
            _output.WriteLine("average " + ms.Average().ToString("0", CultureInfo.InvariantCulture) + " ms: nothing alarming on the dashboard.");
            _output.WriteLine("p50 " + LatencyStats.Percentile(ms, 50) + " ms, p99 " + LatencyStats.Percentile(ms, 99) + " ms: one request in a hundred waits for seconds.");
            foreach (var row in LatencyStats.By(requests, r => r.LineId)) _output.WriteLine("  " + row);
            Assert.Equal("L4", LatencyStats.By(requests, r => r.LineId)[0].Key);
        }

        [Fact]
        public void Step3_the_thread_dump_shows_a_deadlock()
        {
            var dump = Samples.HungService();

            _output.WriteLine("Dump taken BEFORE the restart (dotnet-dump collect -p <pid>, or procdump -ma on .NET Framework):");
            foreach (var line in WaitGraph.FindDeadlock(dump)) _output.WriteLine("  " + line);
            foreach (var t in new[] { "T9 (HTTP request)", "T12 (HTTP request)" })
            {
                _output.WriteLine("  " + t + " is waiting for: " + WaitGraph.HeadBlocker(dump, t));
            }

            _output.WriteLine("Two locks taken in opposite orders. A restart 'fixes' it until the timing lines up again.");
            Assert.NotEmpty(WaitGraph.FindDeadlock(dump));
        }

        [Fact]
        public void Step4_the_memory_that_only_grows()
        {
            var snapshots = Samples.FourHours();

            foreach (var s in snapshots)
            {
                _output.WriteLine(s.TakenAt.ToString("HH:mm") + "  " + string.Join("  ", s.BytesByType.Select(kv => kv.Key + " " + kv.Value / 1000 + " kB")));
            }

            foreach (var suspect in LeakFinder.Suspects(snapshots, 1000000)) _output.WriteLine("Suspect: " + suspect);
            _output.WriteLine("Byte[] is the biggest, and steady. The handlers are smaller, and never stop growing:");
            _output.WriteLine("an event handler subscribed on every tag change and never unsubscribed.");
            Assert.Equal("TagChangedHandler", LeakFinder.Suspects(snapshots, 1000000)[0].Type);
        }

        [Fact]
        public void Step5_what_changed_and_which_change()
        {
            var tue = new DateTime(2026, 3, 10);
            var log = new[]
            {
                new ChangeRecord(tue.AddHours(10), "MES service 4.2.0", "release"),
                new ChangeRecord(tue.AddHours(26), "line 4 added to LineCache config", "Anna"),
                new ChangeRecord(tue.AddHours(30), "Windows updates on MES-01", "IT"),
                new ChangeRecord(tue.AddHours(50), "PLC firmware on line 2", "controls"),
            };

            _output.WriteLine("Worked Tuesday 20:00, first hang Thursday 02:14. Changes in between:");
            foreach (var c in ChangeHunt.Between(log, tue.AddHours(20), tue.AddHours(50.25))) _output.WriteLine("  " + c);

            // 4.2.0 is not the culprit (it ran fine for a day), but which of its 64 commits made the lock order risky?
            var tests = 0;
            var first = ChangeHunt.FirstBad(Enumerable.Range(0, 64).ToList(), commit => { tests++; return commit >= 41; });
            _output.WriteLine("Bisect over 64 commits on the test rig: commit " + first + " found in " + tests + " test runs.");
            Assert.Equal(41, first);
        }

        [Fact]
        public void Step6_the_timeline_for_the_review()
        {
            var t = new DateTime(2026, 3, 12, 2, 0, 0);
            var lines = new[]
            {
                new LogLine("MES-01", t.AddSeconds(841), null, "queue length alert fired"),
                new LogLine("MES-01", t.AddSeconds(14), "o-8812", "order 8812 created"),
                new LogLine("LINE-PC-4", t.AddSeconds(9), "o-8812", "order 8812 requested by line 4"),
                new LogLine("MES-01", t.AddSeconds(15), "o-8812", "T5 line sync takes LineCache, then OrderQueue"),
                new LogLine("MES-01", t.AddSeconds(15), null, "T1 order poller takes OrderQueue, then LineCache"),
                new LogLine("MES-01", t.AddSeconds(1500), null, "dump collected, service restarted"),
            };
            var clocks = new Dictionary<string, TimeSpan> { { "LINE-PC-4", TimeSpan.FromSeconds(-11) } };

            foreach (var line in IncidentTimeline.Render(IncidentTimeline.Build(lines, clocks, null))) _output.WriteLine(line);
            _output.WriteLine("Blameless: the timeline says what happened and when, not who to blame. The fix: one lock order everywhere.");
            Assert.Equal(6, IncidentTimeline.Build(lines, clocks, null).Count);
        }
    }
}

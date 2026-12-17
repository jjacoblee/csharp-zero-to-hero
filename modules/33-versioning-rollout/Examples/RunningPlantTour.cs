using System;
using System.Linq;
using M33.RunningPlant.Solutions;
using M33.RunningPlant.Support;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

// Run with:  make examples M=33     (Windows: .\course examples 33)
// The examples use the finished classes from the Solutions folder, so they always run.
// Read the output: each example prints what it shows.

namespace M33.RunningPlant.Examples
{
    public class RunningPlantTour
    {
        private readonly ITestOutputHelper _output;

        public RunningPlantTour(ITestOutputHelper output)
        {
            _output = output;
        }

        public class StrictReport
        {
            public int Version { get; set; }

            public string LineId { get; set; }

            public long Good { get; set; }

            public long Scrap { get; set; }
        }

        [Fact]
        public void A_strict_reader_breaks_when_a_sender_adds_a_field()
        {
            var fromNewCollector = "{\"version\":3,\"lineId\":\"L5\",\"good\":410,\"scrap\":9,\"oee\":0.83}";
            var strict = new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error };

            try
            {
                JsonConvert.DeserializeObject<StrictReport>(fromNewCollector, strict);
            }
            catch (JsonSerializationException error)
            {
                _output.WriteLine("strict reader: " + error.Message.Split('\n')[0]);
            }

            var tolerant = new TolerantReader().Read(fromNewCollector);
            _output.WriteLine("tolerant reader: " + tolerant.Report);
            Assert.True(tolerant.Ok);
        }

        [Fact]
        public void Every_message_ever_sent_is_lifted_to_the_current_version()
        {
            var upgrader = new MessageUpgrader();
            foreach (var payload in SavedPayloads.All())
            {
                _output.WriteLine(payload.Name);
                _output.WriteLine("   in:  " + payload.Json);
                _output.WriteLine("   out: " + upgrader.Upgrade(payload.Json));
            }

            Assert.Empty(CompatibilitySuite.Run(SavedPayloads.All(), CompatibilitySuite.Pipeline));
        }

        [Fact]
        public void A_rename_in_three_releases_with_no_downtime()
        {
            var table = new FakeTable("Id", "Count");
            for (var id = 1; id <= 7; id++) table.Set(id, "Count", (long)(id * 10));
            _output.WriteLine("before:   columns " + string.Join(", ", table.Columns));

            table.AddColumn("GoodCount");                                         // release 1: expand
            _output.WriteLine("expand:   columns " + string.Join(", ", table.Columns) + "  (old programs do not notice)");

            var repo = new TransitionRepository(table);                           // release 2: both
            repo.Save(8, 80);
            int copied, batch = 0;
            while ((copied = repo.Backfill(3)) > 0) _output.WriteLine("backfill: batch " + ++batch + " copied " + copied + " rows");
            _output.WriteLine("can contract with a v1 program still running? " + ExpandContract.CanContract(table, new[] { AppVersion.OldColumnOnly, AppVersion.Transition }));
            _output.WriteLine("can contract once it is upgraded?              " + ExpandContract.CanContract(table, new[] { AppVersion.Transition, AppVersion.Transition }));

            table.DropColumn("Count");                                            // release 3: contract
            _output.WriteLine("contract: columns " + string.Join(", ", table.Columns));
            Assert.Equal(80L, table.Get(8, "GoodCount"));
        }

        [Fact]
        public void A_feature_goes_out_one_line_at_a_time()
        {
            var flags = new RolloutFlags();
            var rings = new[]
            {
                new FlagRule(false).ForLine("berlin", "L3", true),                  // ring 0: one pilot line
                new FlagRule(false).ForPlant("berlin", true),                       // ring 1: the pilot plant
                new FlagRule(true),                                                 // ring 2: everyone
                new FlagRule(true).Kill(),                                          // something is wrong: off, now
            };

            foreach (var rule in rings)
            {
                flags.Define("new-oee-screen", rule);
                var where = new[] { "berlin/L3", "berlin/L1", "austin/L1" }
                    .Select(pl => pl + ": " + flags.Decide("new-oee-screen", pl.Split('/')[0], pl.Split('/')[1]));
                _output.WriteLine(string.Join("   ", where));
            }

            Assert.False(flags.IsOn("new-oee-screen", "berlin", "L3"));
        }

        [Fact]
        public void A_bad_release_rolls_itself_back()
        {
            var host = new FakeSlotHost("blue", "2.4.0");
            host.ScriptHealth("2.5.0", false, false, true, true, true);
            host.ScriptErrors("2.5.0", 0.00, 0.01, 0.12);

            var result = new ReleaseSwitcher(host, 10, 3, 5, 0.02).Release("2.5.0");
            foreach (var line in host.Log) _output.WriteLine(line);
            _output.WriteLine("=> " + result);

            Assert.Equal(ReleaseOutcome.RolledBack, result.Outcome);
        }

        [Fact]
        public void Semantic_versions_say_who_has_to_care()
        {
            // MAJOR.MINOR.PATCH for a shared library or a message contract:
            //   PATCH: a fix, nothing visible changes.        2.4.0 -> 2.4.1
            //   MINOR: something was ADDED; old users are fine. 2.4.1 -> 2.5.0
            //   MAJOR: something was removed or changed; every user must look. 2.5.0 -> 3.0.0
            var versions = new[] { "2.4.0", "2.4.1", "2.5.0", "3.0.0" }.Select(Version.Parse).ToList();
            for (var i = 1; i < versions.Count; i++)
            {
                var a = versions[i - 1];
                var b = versions[i];
                var kind = b.Major != a.Major ? "MAJOR: breaking, plan it" : b.Minor != a.Minor ? "MINOR: additive, safe" : "PATCH: fix only";
                _output.WriteLine(a + " -> " + b + ": " + kind);
            }

            Assert.True(versions[3] > versions[2]);
        }
    }
}

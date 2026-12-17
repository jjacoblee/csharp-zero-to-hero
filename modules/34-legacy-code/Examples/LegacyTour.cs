using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using M34.LegacyCode.Solutions;
using M34.LegacyCode.Support;
using Xunit;

// Run with:  make examples M=34     (Windows: .\course examples 34)
// The examples use the finished classes from the Solutions folder, so they always run.
// Read the output: each example prints what it shows.

namespace M34.LegacyCode.Examples
{
    public class LegacyTour
    {
        private readonly ITestOutputHelper _output;

        public LegacyTour(ITestOutputHelper output)
        {
            _output = output;
        }

        // Every order the golden master tries: weights at the printer's limits, the country spellings
        // seen in the order system, express or not, and three customers.
        private static List<Order> Corners()
        {
            var weights = Combinations.Around(new[] { 0.5m, 10m, 30m }, 0.01m);
            return Combinations.Of(weights, new[] { "DE", "UK", "uk", "US" }, new[] { false, true })
                .SelectMany(t => new[] { "Bosch", "acme", "Tata Steel Europe Limited" }
                    .Select(customer => new { t, customer }))
                .Select((x, i) => new Order(5000 + i, x.customer, x.t.Item2, x.t.Item1, x.t.Item3))
                .ToList();
        }

        [Fact]
        public void The_legacy_shift_report_cannot_even_run_on_a_developer_pc()
        {
            try
            {
                new LegacyShiftReport().Build("L1");
            }
            catch (InvalidOperationException error)
            {
                _output.WriteLine("Build(\"L1\") on this machine: " + error.Message);
                _output.WriteLine("And even with a database it would answer for whatever time it is now. Both need a seam.");
                return;
            }

            Assert.Fail("The legacy report should not reach a plant database from here.");
        }

        [Fact]
        public void A_golden_master_records_everything_the_printer_does()
        {
            var orders = Corners();
            var printer = new LegacyLabelPrinter();

            var snapshot = GoldenMaster.Record(orders, printer.Print, o => o.ToString());
            var lines = GoldenMaster.Lines(snapshot);

            _output.WriteLine(orders.Count + " orders, " + lines.Length + " lines of approved behaviour. The first three:");
            foreach (var line in lines.Take(15)) _output.WriteLine("  " + line);
            _output.WriteLine("Surprises it pinned down, which nobody would have written a test for:");
            _output.WriteLine("  " + lines.First(l => l.StartsWith("W: 10 KG")) + "   (no '.0' from 10 kg up, the 2016 fix only covered < 10)");
            _output.WriteLine("  " + lines.First(l => l.EndsWith("/ uk")) + "   (lowercase 'uk' is not mapped to GB)");
            _output.WriteLine("  " + lines.First(l => l.StartsWith("TO: TATA")) + "   (names cut at 20 characters)");
            Assert.Equal(orders.Count * 5, lines.Length);
        }

        [Fact]
        public void A_tidy_up_that_changed_behaviour_is_caught_before_it_ships()
        {
            var orders = Corners();
            var approved = GoldenMaster.Record(orders, new LegacyLabelPrinter().Print, o => o.ToString());

            // A well-meant clean-up: "always show one decimal" instead of the 2016 "add .0 below 10" fix.
            Func<Order, string> tidied = o => Regex.Replace(new LegacyLabelPrinter().Print(o), @"W: (\d+) KG", "W: $1.0 KG");

            var differences = GoldenMaster.Compare(approved, GoldenMaster.Record(orders, tidied, o => o.ToString()));

            _output.WriteLine(differences.Count + " lines differ. The first two:");
            foreach (var d in differences.Take(2)) _output.WriteLine("  " + d);
            _output.WriteLine("Is 'W: 10.0 KG' better? Maybe. But the forklift app parses this label: ask before you change it.");
            Assert.NotEmpty(differences);
        }

        [Fact]
        public void The_shift_report_runs_through_its_seams()
        {
            var rows = new List<CountRow>
            {
                new CountRow(new DateTime(2026, 3, 14, 22, 30, 0), 180, 2),
                new CountRow(new DateTime(2026, 3, 15, 3, 10, 0), 230, 7),
            };
            var report = new TestableShiftReport(new DateTime(2026, 3, 15, 2, 0, 0), rows);

            _output.WriteLine(report.Build("L1"));
            _output.WriteLine("It asked for " + report.AskedFrom.ToString("yyyy-MM-dd HH:mm") + " to " + report.AskedTo.ToString("yyyy-MM-dd HH:mm"));
            _output.WriteLine("Build() is the untouched 2009 code. Only the clock and the database were replaced.");
            Assert.Equal(new DateTime(2026, 3, 14, 22, 0, 0), report.AskedFrom);
        }

        [Fact]
        public void The_Acme_barcode_grows_beside_the_old_code()
        {
            var orders = Corners();
            var approved = GoldenMaster.Record(orders, new LegacyLabelPrinter().Print, o => o.ToString());
            var received = GoldenMaster.Record(orders, new LegacyLabelPrinter(Sscc.ForAcme).Print, o => o.ToString());

            var differences = GoldenMaster.Compare(approved, received);

            _output.WriteLine(differences.Count + " differences, every one a new SSCC line on an Acme label:");
            foreach (var d in differences.Take(3)) _output.WriteLine("  " + d);
            var acme = orders.Count(o => o.Customer == "acme");
            _output.WriteLine(acme + " Acme orders, " + (orders.Count - acme) + " other orders byte for byte unchanged.");
            Assert.All(differences, d => Assert.Contains("unexpected 'SSCC: ", d));
            Assert.Equal(acme, differences.Count);
        }

        [Fact]
        public void The_label_service_is_strangled_one_operation_at_a_time()
        {
            var legacy = new FakeLabelHandler("old");
            var modern = new FakeLabelHandler("new");
            var router = new StranglerRouter(legacy, modern);
            var operations = new[] { "print", "reprint", "void" };
            var order = new Order(1, "Bosch", "DE", 1m, false);

            foreach (var op in operations)
            {
                router.Migrate(op);
                foreach (var call in new[] { "print", "print", "reprint", "void", "reprint-2013" }) router.Handle(call, order);
                _output.WriteLine("after moving " + op + ": old system took " + string.Join(", ",
                    router.LegacyCallsSinceLastMove.Select(kv => kv.Key + " x" + kv.Value))
                    + "; can retire: " + router.CanRetireLegacy(operations));
            }

            _output.WriteLine("'reprint-2013' is on nobody's list. The returns-area scanner still calls it every day.");
            Assert.False(router.CanRetireLegacy(operations));
        }

        [Fact]
        public void A_week_of_parallel_run_finds_what_the_rewrite_gets_wrong()
        {
            var old = new LegacyLabelPrinter();
            // The rewrite, written from the specification. It is "correct". It is not the same.
            Func<Order, string> rewrite = o => old.Print(o).Replace("/ uk\n", "/ GB\n");
            var run = new ParallelRun<Order, string>(old.Print, rewrite, maxSamples: 3);

            var random = new Random(34);
            var countries = new[] { "DE", "DE", "DE", "US", "UK", "SE", "uk" };
            for (var i = 0; i < 1000; i++)
            {
                var order = new Order(i, "Bosch", countries[random.Next(countries.Length)], random.Next(1, 400) / 10m, random.Next(5) == 0);
                run.Run(order);
            }

            _output.WriteLine(run.Runs + " real orders, match rate " + run.MatchRate.ToString("P1", CultureInfo.InvariantCulture)
                + ", " + run.MismatchCount + " differences. Samples:");
            foreach (var m in run.Mismatches) _output.WriteLine("  " + m.Input + " -> old says '" + m.Legacy.Split('\n')[1] + "', new says '" + m.Candidate.Split('\n')[1] + "'");
            _output.WriteLine("Every label the plants used came from the old printer. Now someone decides: is 'uk' a bug to fix, or a carrier rule?");
            Assert.True(run.MismatchCount > 0);
        }
    }
}

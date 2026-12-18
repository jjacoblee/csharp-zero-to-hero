using System;
using System.Collections.Generic;
using System.Linq;
using M34.LegacyCode.Support;
using Xunit;
#if USE_SOLUTIONS
using M34.LegacyCode.Solutions;
#else
using M34.LegacyCode.Exercises;
#endif

namespace M34.LegacyCode.Tests
{
    public class Ex1_GoldenMasterTests
    {
        [Fact]
        public void Record_writes_a_heading_and_the_output_for_each_input()
        {
            var snapshot = GoldenMaster.Record(new[] { 1, 2 }, x => "v" + x, x => "n" + x);

            Assert.Equal("== n1\nv1\n== n2\nv2\n", snapshot);
        }

        [Fact]
        public void Record_keeps_every_line_of_a_multi_line_output()
        {
            var snapshot = GoldenMaster.Record(new[] { "x" }, x => "a\nb", x => x);

            Assert.Equal("== x\na\nb\n", snapshot);
        }

        [Fact]
        public void Record_writes_an_exception_down_as_behaviour()
        {
            var snapshot = GoldenMaster.Record(new[] { "x" }, x => { throw new InvalidOperationException("boom"); }, x => x);

            Assert.Equal("== x\nthrew InvalidOperationException: boom\n", snapshot);
        }

        [Fact]
        public void Record_keeps_going_after_an_exception()
        {
            Func<int, string> run = x =>
            {
                if (x == 1) throw new ArgumentException("one");
                return "ok " + x;
            };

            var snapshot = GoldenMaster.Record(new[] { 1, 2 }, run, x => x.ToString());

            Assert.Equal("== 1\nthrew ArgumentException: one\n== 2\nok 2\n", snapshot);
        }

        [Fact]
        public void Record_of_no_inputs_is_empty()
        {
            Assert.Equal("", GoldenMaster.Record(new int[0], x => "v", x => "n"));
        }

        [Fact]
        public void Record_of_the_legacy_printer_is_the_same_every_time()
        {
            var printer = new LegacyLabelPrinter();

            var first = GoldenMaster.Record(SampleOrders.Mixed(), printer.Print, o => o.ToString());
            var second = GoldenMaster.Record(SampleOrders.Mixed(), printer.Print, o => o.ToString());

            Assert.Equal(first, second);
            Assert.Contains("== #1001 Bosch DE 1.25kg\nORDER 00001001\nTO: BOSCH / DE\nW: 1.3 KG\nSVC: STANDARD\n", first);
        }

        [Fact]
        public void Compare_of_equal_snapshots_finds_nothing()
        {
            Assert.Empty(GoldenMaster.Compare("== a\nx\n", "== a\nx\n"));
        }

        [Fact]
        public void Compare_names_the_line_the_input_and_both_values()
        {
            var differences = GoldenMaster.Compare("== a\nW: 2.0 KG\n", "== a\nW: 2 KG\n");

            Assert.Equal(new[] { "a, line 1: expected 'W: 2.0 KG' but got 'W: 2 KG'" }, differences);
        }

        [Fact]
        public void Compare_reports_a_missing_line()
        {
            var differences = GoldenMaster.Compare("== a\nx\ny\n", "== a\nx\n");

            Assert.Equal(new[] { "a, line 2: expected 'y' but it is missing" }, differences);
        }

        [Fact]
        public void Compare_reports_an_unexpected_line()
        {
            var differences = GoldenMaster.Compare("== a\nx\n", "== a\nx\nSSCC: 1\n");

            Assert.Equal(new[] { "a, line 2: unexpected 'SSCC: 1'" }, differences);
        }

        [Fact]
        public void Compare_reports_every_difference_with_its_own_input()
        {
            var approved = "== a\n1\n== b\n2\n== c\n3\n";
            var received = "== a\n1\n== b\n20\n== c\n30\n";

            var differences = GoldenMaster.Compare(approved, received);

            Assert.Equal(new[]
            {
                "b, line 1: expected '2' but got '20'",
                "c, line 1: expected '3' but got '30'",
            }, differences);
        }

        [Fact]
        public void An_extra_line_in_one_input_does_not_shift_the_others()
        {
            var approved = "== a\nx\ny\n== b\nx\ny\n";
            var received = "== a\nx\ny\nSSCC: 1\n== b\nx\ny\n";

            Assert.Equal(new[] { "a, line 3: unexpected 'SSCC: 1'" }, GoldenMaster.Compare(approved, received));
        }

        [Fact]
        public void Compare_reports_missing_and_new_inputs()
        {
            var approved = "== a\n1\n== b\n2\n";
            var received = "== a\n1\n== c\n3\n";

            Assert.Equal(new[] { "b: missing", "c: new input" }, GoldenMaster.Compare(approved, received));
        }

        [Fact]
        public void Compare_finds_a_changed_rounding_rule_in_a_copy_of_the_printer()
        {
            var orders = new[] { new Order(1, "A", "DE", 2m, false), new Order(2, "B", "DE", 1.21m, false) };
            var approved = GoldenMaster.Record(orders, new LegacyLabelPrinter().Print, o => o.ToString());
            Func<Order, string> refactored = o => new LegacyLabelPrinter().Print(o).Replace("W: 2.0 KG", "W: 2 KG");

            var differences = GoldenMaster.Compare(approved, GoldenMaster.Record(orders, refactored, o => o.ToString()));

            Assert.Single(differences);
            Assert.Equal("#1 A DE 2kg, line 3: expected 'W: 2.0 KG' but got 'W: 2 KG'", differences[0]);
        }
    }

    public class Ex2_CombinationsTests
    {
        [Fact]
        public void Of_gives_every_combination_with_the_first_list_changing_slowest()
        {
            var all = Combinations.Of(new[] { 1, 2 }, new[] { "a", "b" }, new[] { true }).ToList();

            Assert.Equal(new[]
            {
                Tuple.Create(1, "a", true), Tuple.Create(1, "b", true),
                Tuple.Create(2, "a", true), Tuple.Create(2, "b", true),
            }, all);
        }

        [Fact]
        public void Of_gives_as_many_combinations_as_the_sizes_multiplied()
        {
            var all = Combinations.Of(new[] { 1, 2, 3 }, new[] { "DE", "UK", "uk", "US" }, new[] { true, false });

            Assert.Equal(24, all.Count());
            Assert.Equal(24, all.Distinct().Count());
        }

        [Fact]
        public void Of_with_an_empty_list_gives_nothing()
        {
            Assert.Empty(Combinations.Of(new[] { 1 }, new string[0], new[] { true }));
            Assert.Empty(Combinations.Of(new int[0], new[] { "a" }, new[] { true }));
        }

        [Fact]
        public void Around_gives_the_values_below_at_and_above_each_limit()
        {
            var values = Combinations.Around(new[] { 0.5m, 30m }, 0.01m);

            Assert.Equal(new[] { 0.49m, 0.5m, 0.51m, 29.99m, 30m, 30.01m }, values);
        }

        [Fact]
        public void Around_sorts_and_removes_duplicates()
        {
            var values = Combinations.Around(new[] { 2m, 1m }, 1m);

            Assert.Equal(new[] { 0m, 1m, 2m, 3m }, values);
        }

        [Fact]
        public void Around_no_limits_is_empty()
        {
            Assert.Empty(Combinations.Around(new decimal[0], 0.1m));
        }

        [Fact]
        public void Limits_and_combinations_together_find_the_printers_corners()
        {
            var weights = Combinations.Around(new[] { 0.5m, 10m, 30m }, 0.01m);
            var orders = Combinations.Of(weights, new[] { "DE", "UK", "uk" }, new[] { false, true })
                .Select((t, i) => new Order(i, "Bosch", t.Item2, t.Item1, t.Item3))
                .ToList();

            var labels = orders.Select(new LegacyLabelPrinter().Print).ToList();

            Assert.Equal(54, orders.Count);
            Assert.Contains(labels, l => l.Contains("W: <0.5 KG"));
            Assert.Contains(labels, l => l.Contains("W: 10 KG"));         // no ".0" from 10 kg up
            Assert.Contains(labels, l => l.Contains("W: 30.1 KG HEAVY"));
            Assert.Contains(labels, l => l.Contains("/ uk\n"));            // lowercase uk is not mapped to GB
        }
    }

    public class Ex3_SeamTests
    {
        private static readonly DateTime Afternoon = new DateTime(2026, 3, 14, 15, 30, 0);

        [Fact]
        public void The_report_uses_the_time_from_the_test()
        {
            var report = new TestableShiftReport(Afternoon, new List<CountRow>());

            Assert.StartsWith("Line L1 · shift B · 2026-03-14", report.Build("L1"));
        }

        [Fact]
        public void The_report_asks_the_database_for_the_shift_it_is_in()
        {
            var report = new TestableShiftReport(Afternoon, new List<CountRow>());

            report.Build("L1");

            Assert.Equal("L1", report.AskedLine);
            Assert.Equal(new DateTime(2026, 3, 14, 14, 0, 0), report.AskedFrom);
            Assert.Equal(new DateTime(2026, 3, 14, 22, 0, 0), report.AskedTo);
        }

        [Fact]
        public void A_night_shift_after_midnight_belongs_to_the_day_it_started()
        {
            var report = new TestableShiftReport(new DateTime(2026, 3, 15, 2, 0, 0), new List<CountRow>());

            var text = report.Build("L2");

            Assert.StartsWith("Line L2 · shift C · 2026-03-14", text);
            Assert.Equal(new DateTime(2026, 3, 14, 22, 0, 0), report.AskedFrom);
            Assert.Equal(new DateTime(2026, 3, 15, 6, 0, 0), report.AskedTo);
        }

        [Fact]
        public void Only_rows_inside_the_window_are_counted()
        {
            var rows = new List<CountRow>
            {
                new CountRow(new DateTime(2026, 3, 14, 13, 59, 0), 1000, 0),
                new CountRow(new DateTime(2026, 3, 14, 14, 0, 0), 200, 4),
                new CountRow(new DateTime(2026, 3, 14, 21, 59, 0), 210, 5),
                new CountRow(new DateTime(2026, 3, 14, 22, 0, 0), 1000, 0),
            };

            var text = new TestableShiftReport(Afternoon, rows).Build("L1");

            Assert.EndsWith(" good 410 scrap 9 (2.1 %)", text);
        }

        [Fact]
        public void The_whole_report_text_is_the_legacy_format()
        {
            var rows = new List<CountRow> { new CountRow(new DateTime(2026, 3, 14, 7, 0, 0), 500, 25) };

            var text = new TestableShiftReport(new DateTime(2026, 3, 14, 9, 0, 0), rows).Build("L3");

            Assert.Equal("Line L3 · shift A · 2026-03-14\n good 500 scrap 25 (4.8 %)", text);
        }

        [Fact]
        public void A_shift_with_no_rows_reports_zero_percent()
        {
            var text = new TestableShiftReport(new DateTime(2026, 3, 14, 23, 0, 0), new List<CountRow>()).Build("L1");

            Assert.Equal("Line L1 · shift C · 2026-03-14\n good 0 scrap 0 (0.0 %)", text);
        }
    }

    public class Ex4_SproutTests
    {
        [Fact]
        public void CheckDigit_of_the_GS1_example_is_7()
        {
            Assert.Equal(7, Sscc.CheckDigit("10614141123456789"));
        }

        [Fact]
        public void CheckDigit_of_all_zeros_is_0()
        {
            Assert.Equal(0, Sscc.CheckDigit("00000000000000000"));
        }

        [Fact]
        public void CheckDigit_weights_the_rightmost_digit_by_3()
        {
            Assert.Equal(7, Sscc.CheckDigit("00000000000000001"));   // 1 x 3 = 3, 10 - 3 = 7
            Assert.Equal(9, Sscc.CheckDigit("00000000000000010"));   // 1 x 1 = 1, 10 - 1 = 9
        }

        [Theory]
        [InlineData(null)]
        [InlineData("1061414112345678")]
        [InlineData("106141411234567890")]
        [InlineData("1061414112345678X")]
        [InlineData("10614141 23456789")]
        public void CheckDigit_refuses_anything_but_17_digits(string digits)
        {
            Assert.Throws<ArgumentException>(() => Sscc.CheckDigit(digits));
        }

        [Fact]
        public void Build_puts_extension_prefix_padded_serial_and_check_digit_together()
        {
            Assert.Equal("106141411234567897", Sscc.Build(1, "0614141", 123456789));
            Assert.Equal("040123450000010022", Sscc.Build(0, "4012345", 1002));
        }

        [Fact]
        public void Build_with_a_ten_digit_prefix_leaves_six_digits_for_the_serial()
        {
            var sscc = Sscc.Build(3, "4012345678", 42);

            Assert.Equal("34012345678000042", sscc.Substring(0, 17));
            Assert.Equal(18, sscc.Length);
        }

        [Theory]
        [InlineData(-1, "4012345", 1L)]
        [InlineData(10, "4012345", 1L)]
        [InlineData(0, "401234", 1L)]
        [InlineData(0, "40123456789", 1L)]
        [InlineData(0, "4012345", -1L)]
        [InlineData(0, "4012345", 1000000000L)]
        [InlineData(0, "40123A5", 1L)]
        public void Build_refuses_what_does_not_fit(int extension, string prefix, long serial)
        {
            Assert.Throws<ArgumentException>(() => Sscc.Build(extension, prefix, serial));
        }

        [Fact]
        public void Every_built_number_has_18_digits_and_a_valid_check_digit()
        {
            foreach (var serial in new[] { 0L, 7L, 1002L, 999999999L })
            {
                var sscc = Sscc.Build(0, Sscc.AcmeCompanyPrefix, serial);

                Assert.Equal(18, sscc.Length);
                Assert.Equal(sscc[17] - '0', Sscc.CheckDigit(sscc.Substring(0, 17)));
            }
        }

        [Fact]
        public void With_the_sprout_only_Acme_labels_change()
        {
            var before = new LegacyLabelPrinter();
            var after = new LegacyLabelPrinter(Sscc.ForAcme);

            foreach (var order in SampleOrders.Mixed())
            {
                var old = before.Print(order);
                var now = after.Print(order);
                if (old.Contains("ACME CORP")) Assert.Equal(old + "\nSSCC: " + Sscc.ForAcme(order), now);
                else Assert.Equal(old, now);
            }

            Assert.EndsWith("SSCC: 040123450000010022", after.Print(SampleOrders.Mixed()[1]));
        }
    }

    public class Ex5_StranglerTests
    {
        private static readonly Order AnOrder = new Order(1001, "Bosch", "DE", 1m, false);

        [Fact]
        public void At_first_everything_goes_to_the_old_system()
        {
            var legacy = new FakeLabelHandler("old");
            var router = new StranglerRouter(legacy, new FakeLabelHandler("new"));

            Assert.Equal("old:print:1001", router.Handle("print", AnOrder));
            Assert.Equal("old:void:1001", router.Handle("void", AnOrder));
            Assert.Equal(2, legacy.Calls);
        }

        [Fact]
        public void A_migrated_operation_goes_to_the_new_system()
        {
            var modern = new FakeLabelHandler("new");
            var router = new StranglerRouter(new FakeLabelHandler("old"), modern);
            router.Migrate("print");

            Assert.Equal("new:print:1001", router.Handle("print", AnOrder));
            Assert.Equal("old:void:1001", router.Handle("void", AnOrder));
            Assert.Equal(1, modern.Calls);
        }

        [Fact]
        public void Operation_names_are_matched_without_regard_to_case()
        {
            var router = new StranglerRouter(new FakeLabelHandler("old"), new FakeLabelHandler("new"));
            router.Migrate("print");

            Assert.Equal("new:PRINT:1001", router.Handle("PRINT", AnOrder));
        }

        [Fact]
        public void An_operation_nobody_knows_goes_to_the_old_system()
        {
            var router = new StranglerRouter(new FakeLabelHandler("old"), new FakeLabelHandler("new"));
            router.Migrate("print");

            Assert.Equal("old:reprint-2013:1001", router.Handle("reprint-2013", AnOrder));
        }

        [Fact]
        public void Calls_to_the_old_system_are_counted_per_operation()
        {
            var router = new StranglerRouter(new FakeLabelHandler("old"), new FakeLabelHandler("new"));
            router.Migrate("print");

            router.Handle("void", AnOrder);
            router.Handle("void", AnOrder);
            router.Handle("print", AnOrder);
            router.Handle("reprint", AnOrder);

            Assert.Equal(2, router.LegacyCallsSinceLastMove["void"]);
            Assert.Equal(1, router.LegacyCallsSinceLastMove["reprint"]);
            Assert.False(router.LegacyCallsSinceLastMove.ContainsKey("print"));
        }

        [Fact]
        public void Moving_an_operation_back_sends_it_to_the_old_system_again()
        {
            var router = new StranglerRouter(new FakeLabelHandler("old"), new FakeLabelHandler("new"));
            router.Migrate("print");
            router.MoveBack("print");

            Assert.Equal("old:print:1001", router.Handle("print", AnOrder));
        }

        [Fact]
        public void The_old_system_cannot_retire_while_an_operation_is_not_migrated()
        {
            var router = new StranglerRouter(new FakeLabelHandler("old"), new FakeLabelHandler("new"));
            router.Migrate("print");
            router.Migrate("reprint");

            Assert.False(router.CanRetireLegacy(new[] { "print", "reprint", "void" }));
        }

        [Fact]
        public void The_old_system_can_retire_when_everything_moved_and_nothing_reaches_it()
        {
            var router = new StranglerRouter(new FakeLabelHandler("old"), new FakeLabelHandler("new"));
            foreach (var op in new[] { "print", "reprint", "void" }) router.Migrate(op);
            router.Handle("print", AnOrder);
            router.Handle("void", AnOrder);

            Assert.True(router.CanRetireLegacy(new[] { "print", "reprint", "void" }));
        }

        [Fact]
        public void A_forgotten_caller_keeps_the_old_system_alive()
        {
            var legacy = new FakeLabelHandler("old");
            var router = new StranglerRouter(legacy, new FakeLabelHandler("new"));
            foreach (var op in new[] { "print", "reprint", "void" }) router.Migrate(op);

            router.Handle("reprint-2013", AnOrder);   // the scanner in the returns area

            Assert.False(router.CanRetireLegacy(new[] { "print", "reprint", "void" }));
            Assert.Equal(1, legacy.CallsFor("reprint-2013"));
        }
    }

    public class Ex6_ParallelRunTests
    {
        [Fact]
        public void The_caller_always_gets_the_old_result()
        {
            var run = new ParallelRun<int, string>(x => "old " + x, x => "new " + x);

            Assert.Equal("old 1", run.Run(1));
        }

        [Fact]
        public void Equal_results_are_counted_as_matches()
        {
            var run = new ParallelRun<int, int>(x => x * 2, x => x + x);

            for (var i = 0; i < 5; i++) run.Run(i);

            Assert.Equal(5, run.Runs);
            Assert.Equal(5, run.Matches);
            Assert.Empty(run.Mismatches);
            Assert.Equal(1.0, run.MatchRate);
        }

        [Fact]
        public void A_difference_is_kept_with_the_input_and_both_answers()
        {
            var run = new ParallelRun<int, int>(x => x * 2, x => x == 3 ? 7 : x * 2);

            for (var i = 0; i < 5; i++) run.Run(i);

            var mismatch = Assert.Single(run.Mismatches);
            Assert.Equal(3, mismatch.Input);
            Assert.Equal("6", mismatch.Legacy);
            Assert.Equal("7", mismatch.Candidate);
            Assert.Equal(0.8, run.MatchRate, 3);
        }

        [Fact]
        public void The_new_codes_exceptions_never_reach_the_caller()
        {
            var run = new ParallelRun<int, string>(x => "ok", x => { throw new NullReferenceException(); });

            Assert.Equal("ok", run.Run(1));
            Assert.Equal("threw NullReferenceException", Assert.Single(run.Mismatches).Candidate);
        }

        [Fact]
        public void The_old_codes_exception_reaches_the_caller_unchanged()
        {
            var original = new InvalidOperationException("printer offline");
            var run = new ParallelRun<int, string>(x => { throw original; }, x => "fine");

            var thrown = Assert.Throws<InvalidOperationException>(() => run.Run(1));

            Assert.Same(original, thrown);
            Assert.Equal("threw InvalidOperationException", Assert.Single(run.Mismatches).Legacy);
        }

        [Fact]
        public void Both_throwing_the_same_type_is_a_match()
        {
            var run = new ParallelRun<int, string>(x => { throw new ArgumentException("a"); }, x => { throw new ArgumentException("b"); });

            Assert.Throws<ArgumentException>(() => run.Run(1));

            Assert.Equal(1, run.Matches);
        }

        [Fact]
        public void Different_exception_types_are_a_mismatch()
        {
            var run = new ParallelRun<int, string>(x => { throw new ArgumentException(); }, x => { throw new FormatException(); });

            Assert.Throws<ArgumentException>(() => run.Run(1));

            Assert.Equal(0, run.Matches);
            Assert.Equal(1, run.MismatchCount);
        }

        [Fact]
        public void A_custom_comparison_decides_what_counts_as_the_same()
        {
            var run = new ParallelRun<int, string>(x => "ACME CORP", x => "Acme Corp",
                (a, b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase));

            run.Run(1);

            Assert.Equal(1, run.Matches);
        }

        [Fact]
        public void Only_the_first_samples_are_kept_but_every_mismatch_is_counted()
        {
            var run = new ParallelRun<int, int>(x => x, x => -x - 1, maxSamples: 3);

            for (var i = 0; i < 10; i++) run.Run(i);

            Assert.Equal(10, run.MismatchCount);
            Assert.Equal(3, run.Mismatches.Count);
            Assert.Equal(new[] { 0, 1, 2 }, run.Mismatches.Select(m => m.Input));
        }

        [Fact]
        public void The_new_code_runs_for_every_request()
        {
            var calls = 0;
            var run = new ParallelRun<int, int>(x => x, x => { calls++; return x; });

            for (var i = 0; i < 4; i++) run.Run(i);

            Assert.Equal(4, calls);
        }

        [Fact]
        public void A_parallel_run_of_two_printers_finds_the_one_order_they_disagree_on()
        {
            var old = new LegacyLabelPrinter();
            Func<Order, string> rewritten = o => old.Print(o).Replace("/ uk\n", "/ GB\n");
            var run = new ParallelRun<Order, string>(old.Print, rewritten);

            foreach (var order in SampleOrders.Mixed()) run.Run(order);

            Assert.Equal(1005, Assert.Single(run.Mismatches).Input.OrderId);
        }
    }
}

from lib import *


class S34E1a(Sol):
    title = "34 · Solution 1a · GoldenMaster.Record"
    goal = "Traced with two inputs: one prints a label, the other makes the old code throw"
    module, anchor = "34", "public static string Record<T>"
    steps = [
        ("var snapshot = new StringBuilder()", "The whole recording is one text: easy to save, diff and review.", "\"\""),
        ("snapshot.Append(\"== \").Append(describe(input))", "A heading names the input, so a later difference can say which order it was.", "== #1001 Bosch DE 1.25kg"),
        ("output = run(input)", "Run the OLD code, unchanged.", "ORDER 00001001\\nTO: BOSCH / DE ..."),
        ("snapshot.Append(output).Append(\"\\n\")", "Every line of the label goes in as it is.", "5 lines so far"),
        ("output = run(input)", "Second input: this time the old code throws.", "input 2"),
        ("output = \"threw \" + error.GetType().Name", "That is recorded as behaviour, with its type and message.", "threw FormatException: ..."),
        ("return snapshot.ToString()", "The approved file. It is checked into the repository.", "approved.txt"),
    ]
    why = [
        "The method does not know what a label is. `run` and `describe` are passed in, so the same golden master records labels, reports or prices.",
        "An exception is recorded, not rethrown. If the old code throws for some input, the refactored code must throw for the same input, and the golden master has to be able to say so.",
        "The output is plain text on purpose. In a pull request the reviewer sees exactly which labels changed, line by line.",
        "Nothing in the snapshot may change from run to run: no times, no random ids, no dictionary order. Otherwise the golden master fails every day and people learn to ignore it.",
    ]


class S34E1b(Sol):
    title = "34 · Solution 1b · GoldenMaster.Compare"
    goal = "Traced with the Acme barcode added: one new line in the #1002 label"
    module, anchor = "34", "public static IReadOnlyList<string> Compare"
    steps = [
        ((2, 3), "Split both recordings into blocks: one per input, heading plus lines.", "6 blocks, 6 blocks"),
        ("var other = actual.FirstOrDefault", "Find the same input in the new recording, by its heading.", "#1001 found"),
        ("if (e == a) continue", "Line by line within the block. #1001 is identical.", "no differences"),
        ("for (var i = 0; i < Math.Max", "Block #1002: the new recording has 5 lines, the approved one 4.", "lines 1-4 equal"),
        ("else if (e == null)", "Line 5 exists only in the new one.", "e: null, a: \"SSCC: ...\""),
        ("differences.Add(where + \"unexpected '\"", "Reported with the input and the line number inside that label.", "#1002 acme US 12kg, line 5: unexpected 'SSCC: 0401...'"),
        ("if (expected.All(b => b.Heading != block.Heading))", "Inputs that only exist in the new recording are reported last.", "none"),
        ("return differences", "One difference, exactly the one that was intended.", "1 difference"),
    ]
    why = [
        "Comparing input by input is what makes the result readable. A plain line-by-line comparison would report every line after the new one as different, a thousand differences for one change.",
        "Each message names the input and the line within its block, so you can find the case without counting lines in a 1,000-line file.",
        "Missing and new inputs are reported too. A golden master that silently skips an input has stopped protecting it.",
        "Real tools (ApprovalTests, Verify) show the same information as a side-by-side diff in your diff tool, and approving means copying the new file over the old one.",
    ]


class S34E2(Sol):
    title = "34 · Solution 2 · Combinations.Of and Around"
    goal = "Traced with the printer's weight limits 0.5, 10 and 30, a step of 0.01"
    module, anchor = "34", "public static IReadOnlyList<decimal> Around"
    steps = [
        ("return limits", "Start from the limits the code checks: found by reading the conditions, not guessed.", "0.5, 10, 30"),
        (".SelectMany", "Each limit becomes three values: just below, at, just above.", "0.49 0.5 0.51 9.99 10 10.01 ..."),
        (".Distinct()", "Two limits close together would produce the same value twice.", "9 values"),
        (".OrderBy(value => value)", "Sorted, so the recording reads from light to heavy.", "0.49 ... 30.01"),
        (".ToList()", "Run the query now, once. These 9 weights, times 4 countries, times 2, times 3 customers: 216 orders.", "216 orders"),
    ]
    why = [
        "Off-by-one mistakes live exactly at the limits: `> 30` or `>= 30`, `< 0.5` or `<= 0.5`. Three values per limit settle it, whichever way the code is written.",
        "`decimal` is used for weights because the printer uses it. With `double`, 0.49 + 0.01 is not exactly 0.5, and the 'at the limit' value would miss the limit.",
        "`Of` (in the same file) is three nested loops with `yield return`, the first list changing slowest, so the recording is grouped in a predictable order.",
        "The real data's spellings are values too: `UK` and `uk` both occur in the order system, and they print differently. Combinations only find what you put in.",
    ]


class S34E3(Sol):
    title = "34 · Solution 3 · TestableShiftReport.LoadCounts"
    goal = "Traced at 02:00 on 15 March: the report asks for the night shift"
    module, anchor = "34", "protected override IList<CountRow> LoadCounts"
    steps = [
        ((2, 4), "Remember the question. The test checks it: did the 2009 code ask for the right shift?", "L1, 14 Mar 22:00 to 15 Mar 06:00"),
        ("var inWindow = new List<CountRow>()", "Answer like the real query would.", "[]"),
        ("if (row.At >= from && row.At < to)", "22:30 on the 14th: inside. 03:10 on the 15th: inside.", "2 rows"),
        ("if (row.At >= from && row.At < to)", "13:00 on the 14th, from the day shift: outside, as the SQL WHERE clause would decide.", "skipped"),
        ("return inWindow", "Build() adds them up exactly as it does in the plant.", "good 410, scrap 9"),
    ]
    why = [
        "`Now()` (just above it) returns the fixed time from the constructor. Together the two overrides remove everything that made the report untestable, and nothing else.",
        "The double filters like the real query. A double that returned every row would hide a wrong window: the night-shift date logic could be broken and the test would still pass.",
        "Recording the question (`AskedFrom`, `AskedTo`) lets a test check the part of the old code that is easiest to get wrong: which shift 2 a.m. belongs to.",
        "The base class's `Build` is not touched and not overridden. The test runs the real 2009 logic.",
    ]


class S34E4a(Sol):
    title = "34 · Solution 4a · Sscc.CheckDigit"
    goal = "Traced with the GS1 example 10614141123456789"
    module, anchor = "34", "public static int CheckDigit"
    steps = [
        ("if (digits == null || digits.Length != 17)", "17 digits exactly. Anything else is refused.", "17 characters"),
        ("var c = digits[16 - i]", "i = 0 is the RIGHTMOST digit.", "i 0: '9'"),
        ("if (c < '0' || c > '9')", "Every character must be a digit.", "'9' ok"),
        ("sum += (c - '0') * (i % 2 == 0 ? 3 : 1)", "Weights 3, 1, 3, 1 from the right.", "9 x 3 = 27"),
        ("sum += (c - '0') * (i % 2 == 0 ? 3 : 1)", "...all 17 digits.", "sum: 143"),
        ("return (10 - sum % 10) % 10", "What brings 143 up to 150.", "7"),
    ]
    why = [
        "Counting from the right is the GS1 rule for every number length (GTIN-8 to SSCC-18), so the rightmost digit is always weighted 3.",
        "`c - '0'` turns a character into its digit: characters are numbers, and '0' to '9' are consecutive.",
        "The last `% 10` turns a check digit of 10 into 0, for sums that are already a multiple of 10.",
        "A scanner at the customer's dock does the same sum. If it disagrees, the pallet is rejected there, not in your test.",
    ]


class S34E4b(Sol):
    title = "34 · Solution 4b · Sscc.Build"
    goal = "Traced with Acme's prefix 4012345 and order 1002"
    module, anchor = "34", "public static string Build"
    steps = [
        ("if (extension < 0 || extension > 9)", "The extension digit: 0.", "0"),
        ("if (companyPrefix == null || companyPrefix.Length < 7", "Acme's GS1 company prefix has 7 digits.", "4012345"),
        ("var width = 16 - companyPrefix.Length", "17 digits minus the extension and the prefix: 9 left for the serial.", "width: 9"),
        ("if (digits.Length > width)", "1002 has 4 digits: fits.", "\"1002\""),
        ("var body = extension + companyPrefix + digits.PadLeft", "Join them, the serial padded with zeros.", "04012345000001002"),
        ("return body + CheckDigit(body)", "Add the check digit.", "040123450000010022"),
    ]
    why = [
        "Every input is checked before anything is built. A wrong SSCC is worse than none: it identifies some other pallet.",
        "A serial that does not fit is refused, never cut. Cutting would give two pallets the same number.",
        "`extension + companyPrefix` works because C# turns the int into text when one side of `+` is a string. It reads oddly; `extension.ToString()` would be clearer, and both are fine.",
        "This class has no idea that legacy code exists. That is the point of a sprout: it is small, new and tested on its own, and the old printer calls `ForAcme` in exactly one place.",
    ]


class S34E5(Sol):
    title = "34 · Solution 5 · StranglerRouter.Handle and CanRetireLegacy"
    goal = "Traced with print migrated, then everything migrated, then the returns scanner"
    module, anchor = "34", "public string Handle"
    steps = [
        ("if (_migrated.Contains(operation))", "print is migrated: the new service answers.", "new:print:1001"),
        ("_legacyCalls.TryGetValue(operation, out calls)", "void is not: count it first.", "void: 0"),
        ("_legacyCalls[operation] = calls + 1", "", "void: 1"),
        ("return _legacy.Handle(operation, order)", "The old service answers, as it always has.", "old:void:1001"),
        ("if (_migrated.Contains(operation))", "Later, everything is migrated. Then 'reprint-2013' arrives: on nobody's list.", "not migrated"),
        ("return _legacy.Handle(operation, order)", "Unknown operations go to the OLD service, which has always handled everything.", "old:reprint-2013:1001"),
    ]
    why = [
        "The default is the old system. Sending an operation nobody knows to the new one would break a caller on the day you find out it exists.",
        "Counting the old system's calls per operation is the evidence for retiring it. `CanRetireLegacy` (next in the file) says yes only when every listed operation is migrated and the count since the last move is zero.",
        "The forgotten caller is not a made-up case. Every large migration finds one: a scanner, a macro, a partner's script, a report that runs once a quarter.",
        "Both services implement the same `ILabelHandler`. That interface is the abstraction the whole move happens behind (branch by abstraction).",
    ]


class S34E6a(Sol):
    title = "34 · Solution 6a · ParallelRun.Run, both sides"
    goal = "Traced with order #24 to 'uk': the rewrite prints GB"
    module, anchor = "34", "public TOut Run"
    rows = (0, 20)
    steps = [
        ((2, 3), "Room for each side's result or exception.", ""),
        ("try { legacyResult = _legacy(input); }", "The old printer runs first.", "A: TO: BOSCH / uk"),
        ("try { candidateResult = _candidate(input); }", "Then the rewrite, also inside a try.", "B: TO: BOSCH / GB"),
        ("if (legacyError != null || candidateError != null)", "Neither threw.", "no exceptions"),
        ("match = _same(legacyResult, candidateResult)", "Compare the two labels.", "match: false"),
    ]
    why = [
        "Each side runs in its own `try`. The new code's exceptions must never reach the caller, and the old code's exception is kept to be rethrown at the end.",
        "When either side throws, they match only if both threw the same type. The old code throwing and the new one returning a label is a difference worth knowing about.",
        "`_same` defaults to `Equals`, and can be replaced: comparing labels without regard to case, or ignoring a timestamp line.",
    ]


class S34E6b(Sol):
    title = "34 · Solution 6b · ParallelRun.Run, keeping score"
    goal = "Traced with the same order: a mismatch, and the old label returned"
    module, anchor = "34", "public TOut Run"
    rows = (22, 38)
    steps = [
        ("Runs++", "Every request counts.", "Runs: 24"),
        ("MismatchCount++", "Not a match: count it.", "MismatchCount: 3"),
        ("if (_mismatches.Count < _maxSamples)", "Keep the first samples only. A week of traffic could be a million differences.", "3 < 100"),
        ("_mismatches.Add(new Mismatch<TIn>(input, legacy, candidate))", "The input and what each side did: enough to reproduce it.", "#24 uk 13.4kg"),
        ("if (legacyError != null)", "The old printer did not throw.", "no"),
        ("return legacyResult", "The caller gets the OLD label. Production behaves exactly as before.", "TO: BOSCH / uk"),
    ]
    why = [
        "The caller cannot tell a parallel run is happening: same result, same exceptions. `ExceptionDispatchInfo` rethrows the old exception with its original stack trace, so even the logs look the same.",
        "Samples are capped; counts are not. The match rate needs every request, the investigation needs only a few examples of each kind.",
        "In production the new side often runs on a background thread with a time limit, so a slow rewrite cannot slow the caller down. The comparison logic stays the same.",
        "Only for work without side effects. Calculating a label twice is free; printing it twice is a second label on the pallet.",
    ]

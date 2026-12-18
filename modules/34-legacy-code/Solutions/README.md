# Solutions explained · 34 · Legacy code: changing what you are afraid to touch

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### GoldenMaster.Record

*Traced with two inputs: one prints a label, the other makes the old code throw*

![Line-by-line walkthrough of GoldenMaster.Record](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public static string Record<T>(IEnumerable<T> inputs, Func<T, string> run, Func<T, string> describe)
{
    var snapshot = new StringBuilder();
    foreach (var input in inputs)
    {
        snapshot.Append("== ").Append(describe(input)).Append("\n");

        string output;
        try
        {
            output = run(input);
        }
        catch (Exception error)
        {
            output = "threw " + error.GetType().Name + ": " + error.Message;
        }

        snapshot.Append(output).Append("\n");
    }

    return snapshot.ToString();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The whole recording is one text: easy to save, diff and review. | `""` |
| 6 | A heading names the input, so a later difference can say which order it was. | `== #1001 Bosch DE 1.25kg` |
| 11 | Run the OLD code, unchanged. | `ORDER 00001001\nTO: BOSCH / DE ...` |
| 18 | Every line of the label goes in as it is. | `5 lines so far` |
| 11 | Second input: this time the old code throws. | `input 2` |
| 15 | That is recorded as behaviour, with its type and message. | `threw FormatException: ...` |
| 21 | The approved file. It is checked into the repository. | `approved.txt` |

**Why it is written this way**

- The method does not know what a label is. `run` and `describe` are passed in, so the same golden master records labels, reports or prices.
- An exception is recorded, not rethrown. If the old code throws for some input, the refactored code must throw for the same input, and the golden master has to be able to say so.
- The output is plain text on purpose. In a pull request the reviewer sees exactly which labels changed, line by line.
- Nothing in the snapshot may change from run to run: no times, no random ids, no dictionary order. Otherwise the golden master fails every day and people learn to ignore it.

### GoldenMaster.Compare

*Traced with the Acme barcode added: one new line in the #1002 label*

![Line-by-line walkthrough of GoldenMaster.Compare](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public static IReadOnlyList<string> Compare(string approved, string received)
{
    var expected = Blocks(approved);
    var actual = Blocks(received);
    var differences = new List<string>();

    foreach (var block in expected)
    {
        var other = actual.FirstOrDefault(b => b.Heading == block.Heading);
        if (other == null)
        {
            differences.Add(block.Heading + ": missing");
            continue;
        }

        for (var i = 0; i < Math.Max(block.Lines.Count, other.Lines.Count); i++)
        {
            var e = i < block.Lines.Count ? block.Lines[i] : null;
            var a = i < other.Lines.Count ? other.Lines[i] : null;
            if (e == a) continue;

            var where = block.Heading + ", line " + (i + 1) + ": ";
            if (a == null) differences.Add(where + "expected '" + e + "' but it is missing");
            else if (e == null) differences.Add(where + "unexpected '" + a + "'");
            else differences.Add(where + "expected '" + e + "' but got '" + a + "'");
        }
    }

    foreach (var block in actual)
    {
        if (expected.All(b => b.Heading != block.Heading)) differences.Add(block.Heading + ": new input");
    }

    return differences;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–4 | Split both recordings into blocks: one per input, heading plus lines. | `6 blocks, 6 blocks` |
| 9 | Find the same input in the new recording, by its heading. | `#1001 found` |
| 20 | Line by line within the block. #1001 is identical. | `no differences` |
| 16 | Block #1002: the new recording has 5 lines, the approved one 4. | `lines 1-4 equal` |
| 24 | Line 5 exists only in the new one. | `e: null, a: "SSCC: ..."` |
| 24 | Reported with the input and the line number inside that label. | `#1002 acme US 12kg, line 5: unexpected 'SSCC: 0401...'` |
| 31 | Inputs that only exist in the new recording are reported last. | `none` |
| 34 | One difference, exactly the one that was intended. | `1 difference` |

**Why it is written this way**

- Comparing input by input is what makes the result readable. A plain line-by-line comparison would report every line after the new one as different, a thousand differences for one change.
- Each message names the input and the line within its block, so you can find the case without counting lines in a 1,000-line file.
- Missing and new inputs are reported too. A golden master that silently skips an input has stopped protecting it.
- Real tools (ApprovalTests, Verify) show the same information as a side-by-side diff in your diff tool, and approving means copying the new file over the old one.

## Exercise 2

### Combinations.Of and Around

*Traced with the printer's weight limits 0.5, 10 and 30, a step of 0.01*

![Line-by-line walkthrough of Combinations.Of and Around](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public static IReadOnlyList<decimal> Around(IEnumerable<decimal> limits, decimal step)
{
    return limits
        .SelectMany(limit => new[] { limit - step, limit, limit + step })
        .Distinct()
        .OrderBy(value => value)
        .ToList();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Start from the limits the code checks: found by reading the conditions, not guessed. | `0.5, 10, 30` |
| 4 | Each limit becomes three values: just below, at, just above. | `0.49 0.5 0.51 9.99 10 10.01 ...` |
| 5 | Two limits close together would produce the same value twice. | `9 values` |
| 6 | Sorted, so the recording reads from light to heavy. | `0.49 ... 30.01` |
| 7 | Run the query now, once. These 9 weights, times 4 countries, times 2, times 3 customers: 216 orders. | `216 orders` |

**Why it is written this way**

- Off-by-one mistakes live exactly at the limits: `> 30` or `>= 30`, `< 0.5` or `<= 0.5`. Three values per limit settle it, whichever way the code is written.
- `decimal` is used for weights because the printer uses it. With `double`, 0.49 + 0.01 is not exactly 0.5, and the 'at the limit' value would miss the limit.
- `Of` (in the same file) is three nested loops with `yield return`, the first list changing slowest, so the recording is grouped in a predictable order.
- The real data's spellings are values too: `UK` and `uk` both occur in the order system, and they print differently. Combinations only find what you put in.

## Exercise 3

### TestableShiftReport.LoadCounts

*Traced at 02:00 on 15 March: the report asks for the night shift*

![Line-by-line walkthrough of TestableShiftReport.LoadCounts](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
protected override IList<CountRow> LoadCounts(string lineId, DateTime from, DateTime to)
{
    AskedLine = lineId;
    AskedFrom = from;
    AskedTo = to;

    var inWindow = new List<CountRow>();
    foreach (var row in _rows)
    {
        if (row.At >= from && row.At < to) inWindow.Add(row);
    }

    return inWindow;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–5 | Remember the question. The test checks it: did the 2009 code ask for the right shift? | `L1, 14 Mar 22:00 to 15 Mar 06:00` |
| 7 | Answer like the real query would. | `[]` |
| 10 | 22:30 on the 14th: inside. 03:10 on the 15th: inside. | `2 rows` |
| 10 | 13:00 on the 14th, from the day shift: outside, as the SQL WHERE clause would decide. | `skipped` |
| 13 | Build() adds them up exactly as it does in the plant. | `good 410, scrap 9` |

**Why it is written this way**

- `Now()` (just above it) returns the fixed time from the constructor. Together the two overrides remove everything that made the report untestable, and nothing else.
- The double filters like the real query. A double that returned every row would hide a wrong window: the night-shift date logic could be broken and the test would still pass.
- Recording the question (`AskedFrom`, `AskedTo`) lets a test check the part of the old code that is easiest to get wrong: which shift 2 a.m. belongs to.
- The base class's `Build` is not touched and not overridden. The test runs the real 2009 logic.

## Exercise 4

### Sscc.CheckDigit

*Traced with the GS1 example 10614141123456789*

![Line-by-line walkthrough of Sscc.CheckDigit](../media/sol4a.gif)

<sub>[Open as a video](../media/sol4a.mp4) to pause on any step.</sub>

```csharp
public static int CheckDigit(string digits)
{
    if (digits == null || digits.Length != 17) throw new ArgumentException("17 digits are needed.");

    var sum = 0;
    for (var i = 0; i < 17; i++)
    {
        var c = digits[16 - i];
        if (c < '0' || c > '9') throw new ArgumentException("Not a digit: " + c);
        sum += (c - '0') * (i % 2 == 0 ? 3 : 1);
    }

    return (10 - sum % 10) % 10;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | 17 digits exactly. Anything else is refused. | `17 characters` |
| 8 | i = 0 is the RIGHTMOST digit. | `i 0: '9'` |
| 9 | Every character must be a digit. | `'9' ok` |
| 10 | Weights 3, 1, 3, 1 from the right. | `9 x 3 = 27` |
| 10 | ...all 17 digits. | `sum: 143` |
| 13 | What brings 143 up to 150. | `7` |

**Why it is written this way**

- Counting from the right is the GS1 rule for every number length (GTIN-8 to SSCC-18), so the rightmost digit is always weighted 3.
- `c - '0'` turns a character into its digit: characters are numbers, and '0' to '9' are consecutive.
- The last `% 10` turns a check digit of 10 into 0, for sums that are already a multiple of 10.
- A scanner at the customer's dock does the same sum. If it disagrees, the pallet is rejected there, not in your test.

### Sscc.Build

*Traced with Acme's prefix 4012345 and order 1002*

![Line-by-line walkthrough of Sscc.Build](../media/sol4b.gif)

<sub>[Open as a video](../media/sol4b.mp4) to pause on any step.</sub>

```csharp
public static string Build(int extension, string companyPrefix, long serial)
{
    if (extension < 0 || extension > 9) throw new ArgumentException("The extension digit is 0 to 9.");
    if (companyPrefix == null || companyPrefix.Length < 7 || companyPrefix.Length > 10)
    {
        throw new ArgumentException("A GS1 company prefix has 7 to 10 digits.");
    }

    if (serial < 0) throw new ArgumentException("The serial cannot be negative.");

    var width = 16 - companyPrefix.Length;
    var digits = serial.ToString();
    if (digits.Length > width) throw new ArgumentException("Serial longer than " + width + " digits.");

    var body = extension + companyPrefix + digits.PadLeft(width, '0');
    return body + CheckDigit(body);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The extension digit: 0. | `0` |
| 4 | Acme's GS1 company prefix has 7 digits. | `4012345` |
| 11 | 17 digits minus the extension and the prefix: 9 left for the serial. | `width: 9` |
| 13 | 1002 has 4 digits: fits. | `"1002"` |
| 15 | Join them, the serial padded with zeros. | `04012345000001002` |
| 16 | Add the check digit. | `040123450000010022` |

**Why it is written this way**

- Every input is checked before anything is built. A wrong SSCC is worse than none: it identifies some other pallet.
- A serial that does not fit is refused, never cut. Cutting would give two pallets the same number.
- `extension + companyPrefix` works because C# turns the int into text when one side of `+` is a string. It reads oddly; `extension.ToString()` would be clearer, and both are fine.
- This class has no idea that legacy code exists. That is the point of a sprout: it is small, new and tested on its own, and the old printer calls `ForAcme` in exactly one place.

## Exercise 5

### StranglerRouter.Handle and CanRetireLegacy

*Traced with print migrated, then everything migrated, then the returns scanner*

![Line-by-line walkthrough of StranglerRouter.Handle and CanRetireLegacy](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public string Handle(string operation, Order order)
{
    if (_migrated.Contains(operation)) return _modern.Handle(operation, order);

    int calls;
    _legacyCalls.TryGetValue(operation, out calls);
    _legacyCalls[operation] = calls + 1;
    return _legacy.Handle(operation, order);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | print is migrated: the new service answers. | `new:print:1001` |
| 6 | void is not: count it first. | `void: 0` |
| 7 |  | `void: 1` |
| 8 | The old service answers, as it always has. | `old:void:1001` |
| 3 | Later, everything is migrated. Then 'reprint-2013' arrives: on nobody's list. | `not migrated` |
| 8 | Unknown operations go to the OLD service, which has always handled everything. | `old:reprint-2013:1001` |

**Why it is written this way**

- The default is the old system. Sending an operation nobody knows to the new one would break a caller on the day you find out it exists.
- Counting the old system's calls per operation is the evidence for retiring it. `CanRetireLegacy` (next in the file) says yes only when every listed operation is migrated and the count since the last move is zero.
- The forgotten caller is not a made-up case. Every large migration finds one: a scanner, a macro, a partner's script, a report that runs once a quarter.
- Both services implement the same `ILabelHandler`. That interface is the abstraction the whole move happens behind (branch by abstraction).

## Exercise 6

### ParallelRun.Run, both sides

*Traced with order #24 to 'uk': the rewrite prints GB*

![Line-by-line walkthrough of ParallelRun.Run, both sides](../media/sol6a.gif)

<sub>[Open as a video](../media/sol6a.mp4) to pause on any step.</sub>

```csharp
public TOut Run(TIn input)
{
    TOut legacyResult = default(TOut), candidateResult = default(TOut);
    Exception legacyError = null, candidateError = null;

    try { legacyResult = _legacy(input); }
    catch (Exception error) { legacyError = error; }

    try { candidateResult = _candidate(input); }
    catch (Exception error) { candidateError = error; }

    bool match;
    if (legacyError != null || candidateError != null)
    {
        match = legacyError != null && candidateError != null
            && legacyError.GetType() == candidateError.GetType();
    }
    else
    {
        match = _same(legacyResult, candidateResult);
    }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–4 | Room for each side's result or exception. |  |
| 6 | The old printer runs first. | `A: TO: BOSCH / uk` |
| 9 | Then the rewrite, also inside a try. | `B: TO: BOSCH / GB` |
| 13 | Neither threw. | `no exceptions` |
| 20 | Compare the two labels. | `match: false` |

**Why it is written this way**

- Each side runs in its own `try`. The new code's exceptions must never reach the caller, and the old code's exception is kept to be rethrown at the end.
- When either side throws, they match only if both threw the same type. The old code throwing and the new one returning a label is a difference worth knowing about.
- `_same` defaults to `Equals`, and can be replaced: comparing labels without regard to case, or ignoring a timestamp line.

### ParallelRun.Run, keeping score

*Traced with the same order: a mismatch, and the old label returned*

![Line-by-line walkthrough of ParallelRun.Run, keeping score](../media/sol6b.gif)

<sub>[Open as a video](../media/sol6b.mp4) to pause on any step.</sub>

```csharp
    Runs++;
    if (match) Matches++;
    else
    {
        MismatchCount++;
        if (_mismatches.Count < _maxSamples)
        {
            var legacy = Describe(legacyResult, legacyError);
            var candidate = Describe(candidateResult, candidateError);
            _mismatches.Add(new Mismatch<TIn>(input, legacy, candidate));
        }
    }

    if (legacyError != null) ExceptionDispatchInfo.Capture(legacyError).Throw();
    return legacyResult;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | Every request counts. | `Runs: 24` |
| 5 | Not a match: count it. | `MismatchCount: 3` |
| 6 | Keep the first samples only. A week of traffic could be a million differences. | `3 < 100` |
| 10 | The input and what each side did: enough to reproduce it. | `#24 uk 13.4kg` |
| 14 | The old printer did not throw. | `no` |
| 15 | The caller gets the OLD label. Production behaves exactly as before. | `TO: BOSCH / uk` |

**Why it is written this way**

- The caller cannot tell a parallel run is happening: same result, same exceptions. `ExceptionDispatchInfo` rethrows the old exception with its original stack trace, so even the logs look the same.
- Samples are capped; counts are not. The match rate needs every request, the investigation needs only a few examples of each kind.
- In production the new side often runs on a background thread with a time limit, so a slow rewrite cannot slow the caller down. The comparison logic stays the same.
- Only for work without side effects. Calculating a label twice is free; printing it twice is a second label on the pallet.

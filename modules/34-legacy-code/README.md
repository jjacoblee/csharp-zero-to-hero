# 34 · Legacy code: changing what you are afraid to touch

**Level:** advanced · **Time:** 4–5 hours · **Prerequisites:** 05, 07, 11, 22 (33 helps)

> **Who this is for:** you have inherited a program that the plant depends on every day. Nobody who
> wrote it is still around, it has no tests, and the last person who changed it broke the UK labels
> for two days. Now it needs a new feature by March. This module is about changing such code safely:
> first pin down what it does, then cut it open in small places, grow the new code beside it, and
> move traffic over gradually, with the old code as the safety net the whole time.

<!-- real-world:start -->
## Real-world example

**The situation.** Every pallet that leaves your four plants gets its label from `LabelPrinter.cs`,
4,000 lines written by a contractor in 2009 and patched by six people since. Your biggest customer
now requires a GS1 SSCC barcode on every pallet from March. The code has no tests, a 600-line
`Print` method, and comments like `// 2011 RK: UK labels rejected by the carrier`.

**What goes wrong.** Option one: "let's rewrite it properly." Eighteen months later the rewrite
still does not match the old printer, because nobody wrote down the 40 special cases the old one
handles, and the old one kept changing meanwhile. Option two: edit the big method directly, test a
few labels by hand, and ship. Monday morning the forklift app cannot read the weight on half the
labels, because "2.0" became "2", and nobody knew the forklift app parsed labels at all.

**The solved pattern.** **Record before you change, change in small cuts, and keep the old code as
the safety net until the new code has proved itself on real traffic.** A golden master records
everything the printer does today; seams let you test the parts that touch clocks and databases;
the new feature grows as a small, tested "sprout" that the old method calls once; and when a part
is rewritten, it runs in parallel with the old one before it takes over, one operation at a time
(the strangler fig). These techniques come from Michael Feathers' *Working Effectively with Legacy
Code* (2004) and Martin Fowler's "strangler fig" (2004), and every large company that has code
older than its engineers uses them. GitHub moved its whole permission system this way with a
library they called Scientist.

**Interview version:** "Refactor this 30-line function to be cleaner."
**Job version:** add a feature to 4,000 lines of code you did not write, that has no tests and
cannot stop, without changing a single label you did not mean to change.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

**Legacy code** is not "old code". Michael Feathers defines it as **code without tests**: code you
cannot change and know that you did not break something. A two-month-old program with no tests is
legacy code; a 20-year-old one with good tests is not.

The fear is reasonable. Old code is full of decisions that look like mistakes and are not: the
"UK becomes GB" line is there because a carrier rejected labels in 2011. Some real mistakes have
become features: the forklift app depends on the weight format. **You cannot tell which is which by
reading the code.** So you do not start by improving it. You start by recording it.

```mermaid
flowchart LR
    gm["1 · Golden master<br/>record what it does today"] --> seam["2 · Seams<br/>make the hard parts testable"]
    seam --> sprout["3 · Sprout<br/>new code beside the old,<br/>one call into it"]
    sprout --> par["4 · Parallel run<br/>old and new on real traffic,<br/>old answer used"]
    par --> str["5 · Strangler fig<br/>move traffic one operation<br/>at a time, then retire the old"]
```

Each step leaves the system working, can be shipped on its own, and can be undone. There is never
a day when "the new system goes live" for everything at once.

### Key terms

| Term | Meaning |
|---|---|
| **legacy code** | code without tests (Feathers), whatever its age |
| **golden master** | everything the code produces for many inputs, saved; later runs are compared with it. Also *characterization test* or *approval test* |
| **characterize** | describe what code DOES, bugs included, not what it should do |
| **seam** | a place where you can change what code does without editing it there, for example a virtual method a test can override |
| **extract and override** | move a hard dependency (`DateTime.Now`, a database call) into a virtual method, then override it in a test subclass |
| **sprout** | write the new feature as new, separate, tested code, and call it from the old code in one line |
| **wrap** | call the old code from new code that adds something before or after it |
| **strangler fig** | put a router in front; move operations from old to new one by one until the old system gets nothing |
| **parallel run (shadow)** | send each request to old and new, use the old answer, and compare |
| **bug-for-bug compatible** | the new code reproduces the old code's mistakes, on purpose, until someone decides otherwise |
<!-- plain-words:end -->

> **On .NET Framework:** this is where most legacy code lives, so everything here is C# 7.3 and
> runs on Framework 4.8. Golden master tools exist for both: ApprovalTests.Net and Verify (Verify
> needs .NET Framework 4.7.2 or later and saves `*.verified.txt` files next to your tests). Seams in
> Framework code are often `virtual` methods or a constructor overload, because many old projects
> have no DI container; module 07 shows how to add one later. Web Forms and WCF services are
> strangled the same way: a reverse proxy (IIS URL Rewrite / ARR, or YARP in front) sends one URL at
> a time to the new ASP.NET Core service.

## What you need

- Modules 05 (generics and delegates), 07 (dependency injection), 11 (testing) and 22 (C# 7.3).
- `virtual` and `override`: a base class marks a method `virtual`, and a subclass may replace it
  with an `override`. Exercise 3 is built on that.
- Helpful: 33 (releases you can undo).
- The legacy code is in `Support/Legacy.cs`. Read it, do not change it: that is the situation you
  are practising.

## The short version, for experienced developers

- Golden master first: a cartesian product of a few values per input field, with values at every
  limit the code checks, recorded to text, compared input by input. It records exceptions too.
- Seams in order of preference: parameter or constructor injection (with an overload that keeps old
  callers working), extract interface, extract and override (`protected virtual`), and for statics
  a thin wrapper you can replace. Each change is a mechanical refactoring you can do without tests.
- New behaviour goes into sprouts (new class, fully tested) with one call from the old code.
  The golden master proves nothing else changed.
- Replacing a component: parallel run on real traffic (old answer returned, new answer compared,
  new code's exceptions swallowed and recorded, only for side-effect-free operations), then a
  strangler router that moves operations one at a time and can move them back.
- The old system is retired on evidence: zero traffic to it, including from callers nobody listed.

| You know (TypeScript / web) | Here |
|---|---|
| Jest snapshot tests (`toMatchSnapshot`) | the golden master |
| `jest.spyOn(Date, 'now')`, dependency injection in a constructor | seams |
| a new module imported by the old file | a sprout |
| a Next.js rewrite in front of an old PHP site, route by route | the strangler fig |
| `github/scientist` (also ported to JavaScript) | the parallel run |

## Golden master: record before you touch

A golden master is a very large snapshot test. You do not write expected values by hand; you
**run the old code** over many inputs and save everything it produces:

```text
== #5000 Bosch DE 0.49kg
ORDER 00005000
TO: BOSCH / DE
W: <0.5 KG
SVC: STANDARD
== #5001 acme DE 0.49kg
...
```

That file is checked into the repository. Every refactoring step is followed by a run that compares
the new output with it. Any difference stops you, and you decide: a mistake (undo it), or an
intended change (approve the new file in the same commit, so the review shows it).

**Which inputs?** Not a handful of typical orders. The surprises are at the corners, so combine a
few values per field, and put values right at every limit the code checks (`> 30`, `< 0.5`, `< 10`):
just below, exactly at, just above. 9 weights × 4 country spellings × express or not × 3 customers is
216 orders and takes milliseconds. This module's golden master found three behaviours nobody would
have written a test for: weights of 10 kg and more print without ".0", lowercase "uk" is not mapped
to "GB", and customer names are cut at 20 characters.

## Seams: testing code that reaches for the clock and the database

The old shift report called `DateTime.Now` and opened a `SqlConnection` to `PLANT-SQL-01` in the
middle of a long method. It cannot run on a build server, and its result depends on the time of
day. You need **seams**: places where a test can replace those two things without editing the
method that uses them.

| Seam | How | When |
|---|---|---|
| parameter | `Build(lineId, now)` | the method is small and has few callers |
| constructor | `ShiftReport(IClock clock, ICounts counts)` plus `ShiftReport() : this(new SystemClock(), new SqlCounts())` | the usual choice; old callers keep compiling |
| extract and override | move the call into `protected virtual DateTime Now()`; a test subclass overrides it | the class is created in 40 places you cannot change yet |
| wrapper for a static | `IPlantDb` around the static `PlantDb.Query`, used by the class | a static or a sealed third-party class |

The first move, **extracting** the call into its own method, is a mechanical refactoring: Visual
Studio's "Extract Method" does it without changing behaviour, so it is safe even with no tests. That
is the whole trick: you use only refactorings safe enough to do without tests until you have tests.
Exercise 3 uses extract and override, because the old class is already prepared that way.

## Sprouts: new code beside the old

The Acme barcode is new behaviour. Do not write it into the 600-line method. Write it as a new,
small, fully tested class (`Sscc`), and change the old code in **one** place: the printer gets an
optional barcode function, and calls it for Acme labels.

```mermaid
flowchart LR
    old["LegacyLabelPrinter.Print<br/>(unchanged, except one call)"] -->|"Acme only"| sprout["Sscc.ForAcme(order)<br/>new, 20 tests"]
    gm["golden master"] -. "proves every other label<br/>is byte for byte the same" .-> old
```

After the change, the golden master reports exactly one difference per Acme order, a new SSCC
line, and nothing else. That is the proof the review needs.

## Parallel run and the strangler fig: replacing a part

When a part really has to be rewritten (the label service moves to a new server, say), do not switch
over on a weekend. First run both:

```mermaid
sequenceDiagram
    participant C as Caller
    participant P as ParallelRun
    participant O as Old printer
    participant N as New printer
    C->>P: Print(order)
    P->>O: Print(order)
    O-->>P: label A
    P->>N: Print(order)
    N-->>P: label B (or an exception)
    P->>P: A == B? count it, keep the mismatch
    P-->>C: label A (always the old answer)
```

A week of real orders shows every case the rewrite gets wrong, including the ones no specification
mentions. Only side-effect-free work can run twice like this: calculating a label, yes; printing it,
booking a shipment, or sending a message, no.

Then a router moves operations one at a time. Each one can move back in a second. The old system is
switched off only when it has had **no** traffic for a while, because there is always a caller
nobody knew about: the returns-area scanner, a 2013 Excel macro, a partner's script.

## How large companies handle it

| Pattern | What it means | Where it comes from |
|---|---|---|
| Characterization tests | pin down behaviour before changing it | Michael Feathers, *Working Effectively with Legacy Code* |
| Approval / snapshot testing | the expected output is a saved file you approve | ApprovalTests, Verify, Jest snapshots |
| Seams and dependency-breaking | small, safe refactorings that make code testable | Feathers' catalogue of 24 techniques |
| Strangler fig | replace a system gradually behind one front door | Martin Fowler; how Amazon, Shopify and banks retire monoliths |
| Branch by abstraction | an interface in front of the old part, the new part behind the same interface | Paul Hammant, Google |
| Parallel run / shadow traffic | compare old and new on production traffic | GitHub Scientist, Twitter's Diffy, banks' parallel ledgers |
| Expand and contract for data | old and new code share the database during the move | module 33 |

## Run it

```bash
make examples M=34     # Windows: .\course examples 34    the tour in Examples/LegacyTour.cs
make test M=34         # Windows: .\course test 34        your exercises
make solutions M=34    # Windows: .\course solutions 34   the reference solutions
```

Read `Examples/LegacyTour.cs` first. It shows the old report failing on a developer PC, records a
golden master of 216 labels, catches a well-meant tidy-up that changed 96 labels, runs the shift
report through its seams, adds the Acme barcode with one difference per Acme label, strangles the
label service and finds the forgotten caller, and runs a rewrite in parallel over 1,000 orders.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3, and on Windows every test runs on .NET
Framework 4.8 and on .NET 10.

| # | You build | So that |
|---|---|---|
| 1 | the golden master: record and compare | every behaviour of the old code is pinned down before you touch it |
| 2 | input combinations and limits | the golden master covers the corners where the surprises are |
| 3 | a test subclass for the shift report | code that uses the clock and the plant database runs in a test |
| 4 | the SSCC barcode, as a sprout | the new feature is fully tested, and the old printer changes in one line |
| 5 | the strangler router | traffic moves to the new system one operation at a time, and can move back |
| 6 | the parallel run | the rewrite is compared with the old code on real traffic before it takes over |

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · Record before you touch: `GoldenMaster`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Record what code does for many inputs, and compare two recordings. File:
`Exercises/GoldenMaster.cs`. `Lines` and `Blocks` are written; you write `Record` and `Compare`.

**New ideas you will use**

- A generic method, `Record<T>`: the same golden master works for orders, strings or anything else.
- `Func<T, string>`: the code under test and the way to name an input are passed in.
- `StringBuilder` (module 01) to build the snapshot.
- `catch (Exception error)`: here, an exception is not a failure of the test, it is behaviour to record.
- `Blocks(snapshot)` gives one `SnapshotBlock` (heading, lines) per input.

**A plan in plain words**

`Record`: for each input, write "== " and its description, then the output (or "threw Type:
message"), each followed by "\n".

`Compare`:

1. Split both snapshots into blocks.
2. For each approved block, find the received block with the same heading. None: "missing".
3. Same heading: walk the lines by position; report changed, missing and unexpected lines.
4. Then every received heading that was not approved: "new input".

<details>
<summary>Hint 1</summary>

Comparing the whole snapshot line by line looks simpler, and fails badly: one extra line in the
first label shifts every later line, and you get a thousand differences for one change. That is
why the comparison is per input.

</details>

<details>
<summary>Hint 2</summary>

```csharp
var other = actual.FirstOrDefault(b => b.Heading == block.Heading);
```

</details>

**Common mistakes**

- Letting an exception escape `Record`. The old code throwing for some input is behaviour, and the refactored code must throw for the same input.
- Recording something that changes from run to run (a time, a random id, a dictionary's order). The golden master then fails every time and people learn to ignore it. Fix such inputs with a seam first.
- Approving a new snapshot without reading the differences.

**Check it:** `make test M=34 EX=1` &nbsp;·&nbsp; Windows: `.\course test 34 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Find the corners: `Combinations`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Build the inputs for a golden master. File: `Exercises/Combinations.cs`. You write `Of` and
`Around`.

**New ideas you will use**

- `yield return` (module 03): `Of` produces combinations one at a time instead of building a big list.
- `Tuple.Create(a, b, c)` and `Item1`, `Item2`, `Item3`. (C# 7.3 also has `(a, b, c)` value tuples; `Tuple` keeps the example plain.)
- LINQ `SelectMany`, `Distinct`, `OrderBy` (module 03).

**A plan in plain words**

1. `Of`: three nested loops, first list outside. Read the second and third lists into lists first.
2. `Around`: for every limit, the three values limit − step, limit, limit + step; then remove duplicates and sort.

<details>
<summary>Hint 1</summary>

```csharp
return limits
    .SelectMany(limit => new[] { limit - step, limit, limit + step })
    .Distinct()
    .OrderBy(value => value)
    .ToList();
```

</details>

**Common mistakes**

- Typical values only. The legacy printer behaves the same for 1 kg and 5 kg; it differs at 0.49 and 0.5, 9.99 and 10.
- Leaving out the spellings real data has. "UK" and "uk" are both in the order system, and they print differently.
- Too many fields with too many values: 10 fields with 10 values is ten billion inputs. A few values per field, chosen at the limits, is enough.

**Check it:** `make test M=34 EX=2` &nbsp;·&nbsp; Windows: `.\course test 34 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · Cut a seam: `TestableShiftReport`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Run the legacy shift report with a fixed time and rows from memory. File:
`Exercises/TestableShiftReport.cs`. The constructor and properties are written; you write the two
overrides.

**New ideas you will use**

- `protected virtual` and `override`: a subclass replaces one method and keeps the rest.
- A test double that records what it was asked, so a test can check the question as well as the answer.

**A plan in plain words**

1. `Now()`: return the time given to the constructor.
2. `LoadCounts(...)`: store the line and the window in the properties; return only the rows from the
   constructor with `from <= At < to`.

<details>
<summary>Hint 1</summary>

The filter matters. If the double returned every row, a test could not tell whether the report
asks for the right shift, and the night-shift date bug that this report once had would pass.

</details>

**Common mistakes**

- Changing `LegacyShiftReport.Build` to make it testable. The point is that `Build` stays exactly as it is, so the tests test the real logic.
- Overriding `Build` in the test subclass. Then you are testing your own copy.
- Leaving `DateTime.Now` in a test. The test passes in the afternoon and fails in the night shift.

**Check it:** `make test M=34 EX=3` &nbsp;·&nbsp; Windows: `.\course test 34 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · Grow the new feature beside the old code: `Sscc`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Build GS1 SSCC numbers (the 18-digit pallet number) as a sprout. File: `Exercises/Sscc.cs`. You
write `CheckDigit` and `Build`; `ForAcme` is the one call the legacy printer gets.

**New ideas you will use**

- A `char` is a number: `c - '0'` is the digit's value.
- `%` (remainder) for the check digit, and `PadLeft(width, '0')` for leading zeros.
- `ArgumentException` for input that cannot make a valid number.

**A plan in plain words**

`CheckDigit`: exactly 17 digits, or `ArgumentException`. From the rightmost digit leftwards,
multiply by 3, 1, 3, 1, …, add up; the answer is `(10 - sum % 10) % 10`.

`Build`: check the extension (0–9), the prefix (7–10 digits) and the serial (not negative, fits
in `16 - prefix.Length` digits); join extension, prefix and padded serial; add the check digit.

<details>
<summary>Hint 1</summary>

```csharp
var c = digits[16 - i];                       // i = 0 is the rightmost digit
sum += (c - '0') * (i % 2 == 0 ? 3 : 1);
```

</details>

**Common mistakes**

- Weighting from the left. The GS1 weights start at the right, which is why the same rule works for numbers of every length.
- Cutting a serial that is too long. Two pallets with the same SSCC is worse than a refused label.
- Writing the barcode logic into `LegacyLabelPrinter.Print`. It works, and nobody can test it.

**Check it:** `make test M=34 EX=4` &nbsp;·&nbsp; Windows: `.\course test 34 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Move one operation at a time: `StranglerRouter`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Route label requests to the old or the new service, and decide when the old one can go. File:
`Exercises/StranglerRouter.cs`. `Migrate` and `MoveBack` are written; you write `Handle` and
`CanRetireLegacy`.

**New ideas you will use**

- `ILabelHandler` (in `Support/`): both services answer the same interface. That is "branch by abstraction".
- `HashSet<string>` with `StringComparer.OrdinalIgnoreCase` for the migrated operations.
- A `Dictionary<string, int>` that counts calls per operation.

**A plan in plain words**

`Handle`: migrated: the new service. Otherwise count the call for that operation, then the old
service.

`CanRetireLegacy`: every listed operation is migrated, and no call reached the old service since
the last `Migrate`.

<details>
<summary>Hint 1</summary>

```csharp
int calls;
_legacyCalls.TryGetValue(operation, out calls);
_legacyCalls[operation] = calls + 1;
```

</details>

**Common mistakes**

- Sending unknown operations to the new service. The old one has handled everything for years; the default is the old one.
- Retiring the old system because the list of operations is migrated. The list is what people remember. The traffic is what actually happens.
- A switch that cannot go back. `MoveBack` is as important as `Migrate`.

**Check it:** `make test M=34 EX=5` &nbsp;·&nbsp; Windows: `.\course test 34 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Run old and new side by side: `ParallelRun`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Run every request through the old and the new code, return the old answer, and keep score. File:
`Exercises/ParallelRun.cs`. Everything but `Run` is written.

**New ideas you will use**

- Generics with two type parameters, `ParallelRun<TIn, TOut>`.
- `default(TOut)`: the "nothing yet" value of any type.
- `ExceptionDispatchInfo.Capture(error).Throw()` rethrows an exception you caught earlier, with its original stack trace.
- `Mismatch<TIn>` (in `Support/`) for one disagreement.

**A plan in plain words**

1. Run the old code in a `try`; keep its result or its exception.
2. Run the new code the same way.
3. Match: both returned equal results, or both threw the same exception type.
4. Count; keep a `Mismatch` while fewer than `maxSamples` are kept.
5. Rethrow the old exception if there was one; otherwise return the old result.

<details>
<summary>Hint 1</summary>

```csharp
TOut legacyResult = default(TOut);
Exception legacyError = null;
try { legacyResult = _legacy(input); }
catch (Exception error) { legacyError = error; }
```

</details>

**Common mistakes**

- Letting the new code's exception reach the caller. The whole point is that the new code cannot hurt production yet.
- Running the new code only when the old one succeeded. Old and new throwing differently is a difference too.
- Keeping every mismatch. A million orders a week with a 5 % difference is 50,000 objects; keep samples and a count.
- A parallel run of something with side effects. Two printed labels, two booked shipments.

**Check it:** `make test M=34 EX=6` &nbsp;·&nbsp; Windows: `.\course test 34 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

## Things a senior would point out

- **Do not start with a rewrite.** Rewrites of working systems are where projects go to die: the
  old system encodes years of decisions nobody wrote down.
- **Behaviour first, beauty later.** Clean up only under a golden master, in steps small enough
  that a difference points at one change.
- **Ask before you fix an odd behaviour.** Some "bug" is a carrier's rule or a downstream app's
  parser. Find out who depends on it, then fix it as a separate, announced change.
- **Make the first commit a pure refactoring.** Extract the seam, change nothing else, and let the
  golden master prove it. Behaviour changes come in their own commits.
- **Write down what you learn.** Every special case you discover gets a test with a name that
  explains it: `Lowercase_uk_is_not_mapped_because_carrier_X_requires_it`.
- **Count the callers before you remove anything.** Logs, Query Store, IIS logs. The list in
  people's heads is always shorter than the real one.
- **Keep the old code switchable for a while after the move.** Retire it in a separate release,
  weeks later.

**Where next:** module 35 is about what to do when production breaks anyway: finding a hang, a leak
or a slow request in a running system, and writing the timeline afterwards.

# 31 · Time, clocks and units

**Level:** advanced · **Time:** 4–5 hours · **Prerequisites:** 03, 22 (21 and 28 help)

> **Who this is for:** your program stores when things happened, how long they took, and how
> much of something there was: shift reports, downtime, OEE, counters, temperatures, weights.
> Every one of those numbers has a trap that a calculator does not show you: clocks that jump,
> nights that last nine hours, PLC clocks nobody has set in years, counters that wrap to zero,
> and kilograms that were really pounds. This module is the short list of those traps and the
> patterns that make them boring.

<!-- real-world:start -->
## Real-world example

**The situation.** On Monday 2 November the plant manager opens the OEE report for the weekend.
The night shift of Saturday shows 112 % performance. A downtime event on Sunday morning lasted
**minus** 52 minutes. Line 3 made 65,412 parts in ten minutes. Nobody touched the code; it has
worked for a year.

**What goes wrong.** Three ordinary-looking lines of code. The shift's length was
`start.AddHours(8)`, but on the night the clocks go back the night shift lasts nine hours, so
nine hours of parts were divided by eight. The downtime was `DateTime.Now - started`, and the
server's clock was corrected by time synchronization while the line was down. The part count
was `Math.Abs(now - before)` on a 16-bit PLC counter that went from 65,530 to 120.

**The solved pattern.** **Store instants in UTC, measure durations on a monotonic clock, and
let values carry their units and quality.** Local time is only for showing and for the shift
plan, converted through the time zone rules (never by adding hours). Durations come from a
`Stopwatch`, which nothing adjusts. Device clocks are corrected by an estimated offset. Raw
values become engineering units with a quality flag, counters know their size, and a quantity
knows whether it is kilograms or pounds. These are the same rules historians (OSIsoft PI, AVEVA,
Canary), OPC UA and every bank's ledger follow.

**Interview version:** "Write a function that adds N business days to a date."
**Job version:** know which clock you are reading, store UTC, convert through the time zone
database, and treat the two nights a year when the clocks change as test cases, not surprises.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

A computer has two kinds of clock, and they answer different questions.

The **wall clock** answers "what time is it?". It is the time of day you see in the corner of the
screen. Somebody can change it, and so can time synchronization, which Windows runs in the
background. When it is corrected, it **jumps**, forwards or backwards.

The **monotonic clock** answers "how much time has passed?". It only counts up, at a steady
rate, from some moment nobody cares about. Nobody can set it. In .NET it is `Stopwatch`.

```mermaid
flowchart LR
    q1{"What do you need?"} -->|"a time of day:<br/>when did it start?"| wall["wall clock<br/>DateTimeOffset.UtcNow<br/>can jump"]
    q1 -->|"a length of time:<br/>how long did it take?"| mono["monotonic clock<br/>Stopwatch<br/>never jumps"]
    wall --> store[("store in UTC")]
    store -->|"show it"| local["convert to the plant's local time<br/>through TimeZoneInfo"]
```

Then there is **local time**. The plant works in it ("the night shift starts at 22:00"), but it is
a bad way to store data: twice a year, daylight saving time skips an hour (02:30 does not exist
that night) or repeats one (01:30 happens twice). So the rule everyone ends up with is:

1. **Store UTC.** UTC never skips or repeats. Every server, PLC gateway and database agrees on it.
2. **Convert to local time only at the edges**: when you show a time, or when you turn the shift
   plan ("22:00 local") into instants. Use the time zone rules (`TimeZoneInfo`), never "add six
   hours", because the difference changes during the year.
3. **Measure durations on the monotonic clock**, never as "wall clock now minus wall clock then".

Numbers from machines need the same care. A PLC gives **raw counts**, not bar or °C: a value of
13824 means "half of the range". A counter is a fixed-size number that wraps to zero. A weight is
meaningless without its unit. So in this module a value always travels with what it means: its
unit, and its **quality** (Good, Uncertain, Bad), exactly as OPC UA and historians do.

### Key terms

| Term | Meaning |
|---|---|
| **UTC** | Coordinated Universal Time; the one time scale with no daylight saving, used for storing and exchanging times |
| **local time** | the time on the plant's clocks; differs from UTC by an offset that changes twice a year |
| **offset** | the difference between a local time and UTC at one instant, e.g. −05:00 for Chicago in summer |
| **time zone** | a place's rules for its offset over the years, e.g. `America/Chicago`; not the same as an offset |
| **daylight saving time (DST)** | moving the clocks one hour forward in spring and back in autumn |
| **invalid time** | a local time that never happens: the hour skipped in spring |
| **ambiguous time** | a local time that happens twice: the hour repeated in autumn |
| **wall clock** | the settable clock: `DateTimeOffset.UtcNow`, `DateTime.Now` |
| **monotonic clock** | a clock that only moves forward and is never adjusted: `Stopwatch` |
| **time synchronization (NTP, PTP)** | setting computers' clocks from a time server; NTP to milliseconds, PTP (IEEE 1588) to microseconds |
| **clock skew** | how far one device's clock is off from another's |
| **raw counts** | the integer an analog input card reports, before it is turned into units |
| **engineering units (EU)** | the real-world unit of a value: bar, °C, mm, kg |
| **quality** | how far a value can be trusted: Good, Uncertain or Bad |
| **rollover** | a counter going from its maximum back to 0, like a car's odometer |
| **dimension** | what a unit measures: mass, length, temperature |
<!-- plain-words:end -->

> **On .NET Framework:** everything here runs on Framework 4.8. `DateTimeOffset`,
> `TimeZoneInfo`, `Stopwatch` and `decimal` are the same. Differences: Framework only knows the
> **Windows** zone names (`"Central Standard Time"`), while modern .NET on Linux and macOS uses
> IANA names (`"America/Chicago"`) and on Windows accepts both; `Support/PlantZones` tries one,
> then the other. `DateOnly`, `TimeOnly`, `Stopwatch.GetElapsedTime` and `TimeProvider` are .NET
> 6 to 8 additions; on Framework use `DateTime.Date`, `TimeSpan`, `Stopwatch.GetTimestamp` and
> the `Microsoft.Bcl.TimeProvider` package (or an interface of your own, like `IWallClock` here).
> NodaTime, the library many teams use for serious time work, supports Framework 4.8.

## What you need

- Modules 03 (types, structs, `decimal` and `double`) and 22 (C# 7.3).
- Helpful: 21 (SQL Server: `datetime2`, `datetimeoffset`) and 28 (reading devices).
- No PLC. Clocks, devices and counters are fakes in `Support/`. The time zone rules come from
  your operating system, so the tests use real 2026 daylight saving dates.

## The short version, for experienced developers

- Store `DateTimeOffset` in UTC (or `datetime2` in UTC with a column name that says so, or
  `datetimeoffset`). `DateTime.Now` in stored data is a bug that waits for the first server in
  another zone or the first autumn.
- Convert local plans to instants with `TimeZoneInfo.ConvertTimeToUtc`, after deciding what to do
  with invalid (skipped) and ambiguous (repeated) local times. Compute a shift's end as the next
  shift's start, not start plus 8 hours.
- Durations: `Stopwatch` or `Stopwatch.GetTimestamp` differences. Wall clock differences can be
  negative, or an hour off.
- Device timestamps are as good as the device's clock. Keep both the source timestamp and the
  arrival timestamp (OPC UA does: `SourceTimestamp` and `ServerTimestamp`), and estimate skew from
  the minimum observed difference.
- Scaling is `euLow + (raw - rawLow) * spanEU / spanRaw`, plus a quality decision for values
  outside the range. Never turn a broken wire into a plausible number.
- Counters: a fixed width, rollover versus reset decided by plausibility, the first reading
  counts nothing.
- Units: carry them in the type, convert through a base unit, refuse to add mismatched
  dimensions or two absolute temperatures. Compare doubles with a tolerance; money in `decimal`.

| You know (TypeScript / JavaScript) | Here |
|---|---|
| `Date` (always UTC inside, shown in local) | `DateTimeOffset`; store UTC, convert for display |
| `Intl.DateTimeFormat(..., { timeZone: "America/Chicago" })` | `TimeZoneInfo.ConvertTime(instant, zone)` |
| `performance.now()`, `process.hrtime.bigint()` | `Stopwatch`, the monotonic clock |
| `Date.now()` | `DateTimeOffset.UtcNow`, the wall clock |
| Temporal API, Luxon, date-fns-tz | NodaTime, or `TimeZoneInfo` with care |
| `0.1 + 0.2 !== 0.3` | the same with `double`; `decimal` is exact for decimal fractions |
| branded types (`type Kg = number & { __brand: "kg" }`) | a `Quantity` that carries its `Unit` |

## Store UTC, convert at the edges

```csharp
// Storing: always UTC. The "o" format keeps the offset and round-trips exactly.
var started = DateTimeOffset.UtcNow;                  // 2026-07-01T14:30:00.0000000+00:00

// Showing: convert through the zone's rules.
var chicago = TimeZoneInfo.FindSystemTimeZoneById("Central Standard Time");
var shown = TimeZoneInfo.ConvertTime(started, chicago);   // 09:30 -05:00 in July, 08:30 -06:00 in January
```

`DateTime` has a `Kind` (Utc, Local, Unspecified), and much of the trouble with it comes from
values whose kind is wrong or lost on the way through a database. `DateTimeOffset` carries the
offset with it, so a stored value says unambiguously which instant it is. Prefer it.

A time zone is **not** an offset. "−06:00" is true for Chicago in January and wrong in July. The
zone (`Central Standard Time` on Windows, `America/Chicago` everywhere else) knows the rules,
including the years when the rules changed. Store the zone's **name** with a plant's
configuration, not a number of hours.

## The two nights a year

| Night shift, Chicago | Starts (local) | Ends (local) | Really lasts |
|---|---|---|---|
| an ordinary night | 22:00 | 06:00 | 8 hours |
| 7 to 8 March 2026 | 22:00 | 06:00 | **7 hours**: 02:00 to 03:00 is skipped |
| 31 October to 1 November 2026 | 22:00 | 06:00 | **9 hours**: 01:00 to 02:00 happens twice |

In spring the clocks jump from 02:00 to 03:00: a night shift from 22:00 to 06:00 is 7 hours long,
and 02:30 does not exist. In autumn they go back from 02:00 to 01:00: the same shift is 9 hours
long, and 01:30 happens twice. `TimeZoneInfo` tells you about both:

```csharp
zone.IsInvalidTime(new DateTime(2026, 3, 8, 2, 30, 0));     // true: skipped
zone.IsAmbiguousTime(new DateTime(2026, 11, 1, 1, 30, 0));  // true: happens twice
```

Your code must pick an answer for both. A common choice, used in this module: an invalid time
moves forward to the first one that exists; an ambiguous time is taken as standard time (the
second one). Then the length of a shift is **the next shift's start minus this shift's start**,
computed in UTC. Reports divide by that length, not by 8.

Different countries change on different weekends: the US on the second Sunday of March and the
first Sunday of November, the EU on the last Sundays of March and October. A company with plants
on both sides has two weeks a year when the time difference between them is one hour less.

## Durations: the monotonic clock

```csharp
var watch = Stopwatch.StartNew();
await RunRecipeAsync();
logger.Log("recipe took " + watch.Elapsed.TotalSeconds + " s");     // correct, always
```

`DateTime.Now - start` is wrong in three ways: on the night the clocks change it is an hour off,
when time synchronization corrects the clock it is off by the correction, and if the clock is set
back it can be negative. `Stopwatch` is immune to all three. Use the wall clock for **when**, the
monotonic clock for **how long**, and keep both when you record an event (exercise 2).

For timing loops (module 30) and timeouts the same applies: .NET's own timers and
`CancellationTokenSource.CancelAfter` already use a monotonic clock.

## Device clocks and skew

A PLC or a data logger stamps its own events. Its clock was set when it was commissioned and has
drifted ever since; some never had a battery. In a plant, the usual fixes are time synchronization
of the devices (NTP, or PTP for motion and power systems) and, where that is not possible,
**correcting** the device time in software.

Each message gives a little information: it left at device time *T* and arrived at our time *A*.
*A − T* is the clock difference **plus** the travel time, and travel time is never negative. So
the smallest *A − T* among recent messages is the best estimate of the difference. NTP itself
uses the same reasoning.

Keep both timestamps when you store events. When the estimate is wrong, you can recompute; when
you only kept the corrected time, the original is gone.

## From raw counts to engineering units, with a quality

```mermaid
flowchart LR
    s["pressure transmitter<br/>0 to 10 bar"] -->|"4 to 20 mA"| card["analog input card"]
    card -->|"raw counts<br/>0 to 27648"| plc["PLC tag"]
    plc --> conv["scale + quality<br/>(exercise 4)"]
    conv -->|"7.31 bar, Good"| hist[("historian / MES")]
```

The conversion is a straight line through two points: (rawLow, euLow) and (rawHigh, euHigh). The
interesting part is outside the line. A Siemens S7 card reports up to 32511 as "overrange", and
32767 for an overflow, which on many cards means a broken wire; a value of 0 counts on a 4–20 mA input can mean the transmitter
lost power. A little outside the range is still a measurement, but an uncertain one. Far outside is
not a measurement at all: it is **Bad**, and its value is NaN so that no average or chart can use
it by accident.

OPC UA, OPC DA, PI and every historian attach exactly this quality to each value. Keep it all the
way to the screen: show bad values greyed out, and leave them out of averages and OEE.

## Counters that wrap

A part counter in a PLC is a 16-bit (`0..65535`) or 32-bit number. After the top it goes to 0.
After a PLC restart or a counter reset it also starts at 0. Both look like "the counter went
down", and they mean different things:

| Readings | Rollover | Reset |
|---|---|---|
| 65,530 then 120 | 5 + 1 + 120 = **126 parts** | 120 parts since the reset |
| 300 then 12 | would be 65,248 parts in one minute: implausible | **12 parts** |

The rule: compute what a rollover would mean; if that is more parts than the line can make
between two readings, it was a reset. Module 24's `ProductionTally` sent absolute counters for
the same reason: a difference can always be recomputed, a lost difference cannot.

## Units and floating point

On 23 September 1999 NASA lost the Mars Climate Orbiter because one program reported impulse in
pound-force seconds and the other read it as newton seconds. Every plant has a smaller version:
a coil weight in pounds stored in a column called `weight`, a length in inches from a US machine,
a temperature in Fahrenheit from a supplier's sensor.

The fix is to make the unit part of the value: a `Quantity` holds a number **and** its unit,
converts through a base unit (kg, m, kelvin), and refuses to add kilograms to millimetres.
Temperatures have an offset (0 °C is 273.15 K), so two of them cannot be added at all; a
temperature **difference** can be.

Floating point adds its own trap: `0.1` cannot be stored exactly in a `double`, so adding it ten
times gives `0.9999999999999999`. Never compare measurements with `==`; compare with a relative
tolerance. Money and counted things go in `decimal` or `long`, which are exact.

## How large companies handle it

| Pattern | What it means | Where it comes from |
|---|---|---|
| UTC everywhere inside | storage, messages and logs in UTC; local time only on screens and in plans | ISO 8601, every cloud provider's logs, OPC UA |
| A time zone database | rules by zone name, updated with the operating system | the IANA tz database; Windows time zone updates |
| Two timestamps per event | when it happened at the source, when it was received | OPC UA SourceTimestamp and ServerTimestamp, Kafka event time and log append time |
| Monotonic clocks for durations | timers, timeouts and measurements never read the wall clock | Linux `CLOCK_MONOTONIC`, `Stopwatch`, Go's monotonic time |
| Time synchronization as infrastructure | servers and devices synced, drift monitored | NTP, PTP (IEEE 1588) in power, motion and telecom |
| Values with quality | every value carries Good, Uncertain or Bad | OPC, PI, AVEVA, Ignition |
| Units in the type | quantities carry units; conversions in one place | UnitsNet in .NET, F# units of measure, `pint` in Python |

## Run it

```bash
make examples M=31     # Windows: .\course examples 31    the tour in Examples/TimeAndUnitsTour.cs
make test M=31         # Windows: .\course test 31        your exercises
make solutions M=31    # Windows: .\course solutions 31   the reference solutions
```

Read `Examples/TimeAndUnitsTour.cs` first. It shows one instant in three zones, the 7, 8 and 9
hour night shifts, a downtime that measures minus one minute on the wall clock, how fine your
machine's `Stopwatch` is, a PLC clock that is 2 minutes 13 seconds slow, raw counts and a broken
wire, a counter that rolls over and resets, `0.1` added ten times, and pounds, Celsius and inches.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3, and on Windows every test runs on .NET
Framework 4.8 and on .NET 10.

| # | You build | So that |
|---|---|---|
| 1 | the shift calendar | a shift is found and measured correctly on every night, including the two a year when the clocks change |
| 2 | the downtime recorder | a stop is dated by the wall clock and measured by the monotonic clock |
| 3 | the clock skew estimator | timestamps from a device with a wrong clock are moved onto ours |
| 4 | the linear scale | raw counts become engineering units with a quality, and a broken wire never becomes a number |
| 5 | the counter tracker | rollovers and resets of a PLC counter are told apart |
| 6 | the quantity | values carry their units, convert safely and refuse nonsense |

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · Which shift was it? `ShiftCalendar`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

The plant runs three shifts: Day from 06:00, Late from 14:00, Night from 22:00, local time. Data is
stored in UTC. Given any instant, find the shift that was running, its production day, and when it
started and ended. File: `Exercises/ShiftCalendar.cs`. The constructor is written; you write
`ToUtc` and `ShiftAt`.

**New ideas you will use**

- `DateTime.SpecifyKind(value, DateTimeKind.Unspecified)` marks a date and time as "a wall-clock reading, zone not decided yet". `TimeZoneInfo` converts only that kind (or Local) from a zone.
- `zone.IsInvalidTime(local)` is true for a time skipped in spring.
- `TimeZoneInfo.ConvertTimeToUtc(local, zone)` turns a local reading into UTC by the zone's rules. `TimeZoneInfo.ConvertTime(instant, zone)` goes the other way, from a `DateTimeOffset` to the zone's local time.
- `new DateTimeOffset(utcDateTime, TimeSpan.Zero)` is the instant with offset zero.
- `Tuple.Create(a, b, c)` bundles three values without writing a class; `.Item1`, `.Item2` and `.Item3` read them back.

**A plan in plain words**

`ToUtc(localDate, localTime)`:

1. Add the time to the date and mark it `Unspecified`.
2. If it is invalid in the zone, add one hour.
3. Convert to UTC and return it as a `DateTimeOffset` with offset zero.

`ShiftAt(instant)`:

1. Find the plant's local date at that instant.
2. For the day before, that day and the day after: for each shift in the pattern, compute its start in UTC with `ToUtc`. Keep the start, the shift and the day.
3. Sort all those starts by time.
4. Walk them; the shift is the last start at or before the instant, and it ends at the next start.

<details>
<summary>Hint 1</summary>

Why three days? An instant at 03:00 on Tuesday belongs to Monday's night shift. An instant at
23:00 belongs to today's night shift, which ends tomorrow at 06:00. Listing yesterday, today and
tomorrow always contains both the start and the end you need.

</details>

<details>
<summary>Hint 2</summary>

```csharp
for (var i = starts.Count - 2; i >= 0; i--)
{
    if (starts[i].Item1 <= instant)
    {
        return new Shift(starts[i].Item2.Name, starts[i].Item3, starts[i].Item1, starts[i + 1].Item1);
    }
}
```

Walking backwards finds the last start at or before the instant. Starting at `Count - 2`
guarantees there is a next start for the end.

</details>

**Common mistakes**

- `start.AddHours(8)` for the end. It is right 363 nights a year.
- Converting with a fixed offset (`instant.AddHours(-6)`). Wrong half the year.
- Forgetting `SpecifyKind`. A `DateTime` whose `Kind` is `Utc` or `Local` makes `ConvertTimeToUtc(value, zone)` throw.
- Using `<` instead of `<=`: an event at exactly 06:00 belongs to the Day shift, not the Night.

**Check it:** `make test M=31 EX=1` &nbsp;·&nbsp; Windows: `.\course test 31 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · How long was the line down? `DowntimeRecorder`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Record a stop: when it started (a time of day, from the wall clock) and how long it lasted (from
the monotonic clock). If the wall clock was adjusted while the line was down, say so. File:
`Exercises/DowntimeRecorder.cs`. You write `Start` and `Stop`.

**New ideas you will use**

- Two clocks injected through interfaces: `IWallClock.UtcNow` and `IMonotonicClock.Elapsed`. In production one `SystemClocks` object is both; in tests `FakeClocks` lets you move them separately.
- `TimeSpan.Duration()` is the absolute value of a `TimeSpan`.
- `DowntimeRecorder.Tolerance` (1 second): disagreements smaller than that are ordinary clock noise.

**A plan in plain words**

`Start(reason)`:

1. Already down: throw `InvalidOperationException`.
2. Remember the reason, the wall clock's `UtcNow`, the monotonic clock's `Elapsed`. Mark as down.

`Stop()`:

1. Not down: throw `InvalidOperationException`.
2. `duration` = monotonic `Elapsed` now minus at the start.
3. `wallMoved` = wall `UtcNow` now minus at the start.
4. Adjusted if `(wallMoved - duration).Duration() > Tolerance`.
5. Mark as not down and return the event.

<details>
<summary>Hint 1</summary>

```csharp
var duration = _monotonic.Elapsed - _startedMonotonic;
var wallMoved = _wall.UtcNow - _startedWall;
var adjusted = (wallMoved - duration).Duration() > Tolerance;
```

</details>

**Common mistakes**

- Using the wall clock for the duration "because it is simpler". It is, until the first time sync during a stop.
- Using the monotonic clock for the start time. `Elapsed` is time since some arbitrary moment, not a time of day.
- Forgetting to reset the "down" flag in `Stop`, so the next `Start` is refused.

**Check it:** `make test M=31 EX=2` &nbsp;·&nbsp; Windows: `.\course test 31 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · A PLC clock nobody has set: `ClockSkewEstimator`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

A device stamps each message with its own clock. Estimate how far that clock is off from ours,
from the most recent messages, and move device timestamps onto our clock. File:
`Exercises/ClockSkewEstimator.cs`. The constructor and `Samples` are written.

**New ideas you will use**

- `Queue<T>`: `Enqueue` at the back, `Dequeue` from the front. With "dequeue while too many", it keeps the last N items: a sliding window.
- `Enumerable.Min()` works on `TimeSpan` values.
- A property with a `get` that throws when there is nothing to say yet.

**A plan in plain words**

1. `Observe`: enqueue `arrival - deviceTime`; while the queue holds more than `window` samples, dequeue one.
2. `Offset`: no samples, throw `InvalidOperationException`. Otherwise the smallest sample.
3. `ToServerTime(deviceTime)`: `deviceTime + Offset`.

<details>
<summary>Hint 1</summary>

Why the smallest and not the average? Every sample is "clock difference + travel time", and
travel time is only ever added, never subtracted. The average includes the average travel time,
and one slow message (a network hiccup of 2 seconds) moves it a lot. The minimum is off only by
the fastest message's travel time.

</details>

**Common mistakes**

- Averaging the samples. Slow messages pull the estimate away.
- Keeping every sample for ever. Device clocks drift, so last month's samples describe a different clock.
- Subtracting the wrong way round. Write one test with a device clock that is behind and one that is ahead.

**Check it:** `make test M=31 EX=3` &nbsp;·&nbsp; Windows: `.\course test 31 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · Raw counts to bar, with a quality: `LinearScale`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Convert a raw analog value to engineering units on a straight line, and decide how far it can be
trusted. File: `Exercises/LinearScale.cs`. The constructor (which computes the margin) is written;
you write `Convert`.

**New ideas you will use**

- `Measurement` (in `Support/`) is a value and a `Quality`. A Bad measurement carries `double.NaN`, "not a number", which poisons any sum or average it ends up in, so it cannot be used by accident.
- `Math.Min` and `Math.Max` to handle ranges given either way round.

**A plan in plain words**

1. `lowest` and `highest` of the raw range.
2. Below `lowest - margin` or above `highest + margin`: return Bad with `NaN`.
3. `value = euLow + (raw - rawLow) * (euHigh - euLow) / (rawHigh - rawLow)`.
4. Inside `[lowest, highest]`: Good. Otherwise (it is in the margin): Uncertain. Do not clamp the value.

<details>
<summary>Hint 1</summary>

```csharp
var quality = raw >= lowest && raw <= highest ? Quality.Good : Quality.Uncertain;
return new Measurement(value, quality);
```

</details>

**Common mistakes**

- Clamping an overrange value to the top of the range. 10.4 bar shown as 10.0 hides that the process is over its limit.
- Returning 0 for a broken wire. Zero is a plausible pressure; the average of the shift drops and nobody knows why.
- Integer division. With `int` raw values, `(raw - rawLow) / (rawHigh - rawLow)` is 0 for everything below the top. Do the arithmetic in `double`.

**Check it:** `make test M=31 EX=4` &nbsp;·&nbsp; Windows: `.\course test 31 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Rollover or reset? `CounterTracker`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Turn a stream of PLC counter readings into "parts made since the last reading", telling a
rollover from a reset. File: `Exercises/CounterTracker.cs`. The constructor is written; you write
`Next`.

**New ideas you will use**

- `long` for counts, so that a 32-bit counter's maximum (4,294,967,295) and sums over many shifts fit.
- `CounterStep` (in `Support/`): the parts counted and what happened (`First`, `Counted`, `RolledOver`, `Reset`).

**A plan in plain words**

1. Reading below 0 or above `maxValue`: throw `ArgumentOutOfRangeException`.
2. First reading ever: the step is `(0, First)`.
3. Reading at or above the last one: `(reading - last, Counted)`.
4. Below the last one: `rolled = (maxValue - last) + reading + 1`. If `rolled` is plausible, `(rolled, RolledOver)`; otherwise `(reading, Reset)`.
5. Remember the reading, in every case.

<details>
<summary>Hint 1</summary>

Why `+ 1`? From 65,530 to 65,535 is 5 counts, from 65,535 to 0 is one more, and from 0 to 120 is
120. Together 126.

</details>

**Common mistakes**

- `Math.Abs(reading - last)`. A rollover becomes 65,410 phantom parts.
- Counting the first reading as parts made. The counter may have been at 40,000 for months.
- Forgetting to remember the reading after a reset, so the next reading is compared with the old value.

**Check it:** `make test M=31 EX=5` &nbsp;·&nbsp; Windows: `.\course test 31 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Kilograms that know they are kilograms: `Quantity`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

A value with its unit, that converts between units of the same dimension and refuses everything
else. File: `Exercises/Quantity.cs`. The constructor, the properties and `ToString` are written;
you write `To`, `Plus` and `IsCloseTo`.

**New ideas you will use**

- `Unit` (in `Support/`): a symbol, a `Dimension`, and how to reach the base unit: `base = value * Factor + Offset`. Only temperatures have an offset.
- `UnitMismatchException(a, b)` for kilograms meeting millimetres.
- A relative tolerance: "within 0.1 % of the larger of the two" works for grams and for tonnes alike, where a fixed tolerance would not.

**A plan in plain words**

`To(target)`:

1. Different dimension: throw `UnitMismatchException`.
2. Convert to the base unit, then from the base unit to the target: `(inBase - target.Offset) / target.Factor`.

`Plus(other)`:

1. This is a temperature: throw `InvalidOperationException`.
2. Convert `other` to this unit (which refuses another dimension) and add.

`IsCloseTo(other, tolerance)`:

1. `b` = other in this unit. True if `|Value - b| <= tolerance * max(|Value|, |b|)`.

<details>
<summary>Hint 1</summary>

```csharp
var inBase = Value * Unit.Factor + Unit.Offset;
return new Quantity((inBase - target.Offset) / target.Factor, target);
```

180 °C: 180 × 1 + 273.15 = 453.15 K. To °F: (453.15 − 255.372) / 0.5556 = 356.

</details>

**Common mistakes**

- Converting temperatures with only the factor. 20 °C is not 36 °F.
- Returning the sum in the other quantity's unit. Pick one rule (this one's unit) and test it.
- `Value == other.Value` for equality. After one conversion the last digit is already different.

**Check it:** `make test M=31 EX=6` &nbsp;·&nbsp; Windows: `.\course test 31 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

## Things a senior would point out

- **Put the two DST nights in your test suite.** Shift reports, OEE, energy per hour and
  scheduled jobs all break on those nights. Tests with fixed dates (as here) catch it in
  March, not in production.
- **Name time columns with their meaning.** `StartedUtc`, `ReceivedUtc`, `DeviceTimestamp`.
  A column called `Time` will be filled with local time by the next person.
- **Inject the clock.** Code that calls `DateTime.Now` directly cannot be tested for midnight,
  month end or DST. `TimeProvider` (.NET 8) or an interface of your own fixes it.
- **Scheduled jobs and DST.** A job "every day at 02:30" does not run on the spring night and
  may run twice in autumn. Schedule in UTC, or choose and test the behaviour.
- **Monitor clock drift.** Graph the estimated skew of each device. A jump means somebody set
  the clock; a slow slope means the device needs time sync. Both are worth an alarm.
- **Quality is part of the value.** A historian without quality turns every broken wire into a
  plausible zero. Carry it from the device to the screen.
- **Counters beat deltas.** Ask devices for absolute counters and compute differences yourself:
  a lost message then loses nothing.
- **Units at the boundary.** Convert to your base units where data enters (the device driver,
  the import) and store the unit with every value that crosses a system boundary.
- **Don't build a units library for real.** The `Quantity` here teaches the idea. In production,
  UnitsNet (.NET) covers hundreds of units and is well tested.

**Where next:** module 32 is about what software that touches machines must do when something
fails: stale values, lost connections, writes that did not stick.

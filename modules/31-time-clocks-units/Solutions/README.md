# Solutions explained · 31 · Time, clocks and units

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### ShiftCalendar.ToUtc

*Traced with Chicago, 8 March 2026 at 02:30: a local time that never happens*

![Line-by-line walkthrough of ShiftCalendar.ToUtc](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public DateTimeOffset ToUtc(DateTime localDate, TimeSpan localTime)
{
    var local = DateTime.SpecifyKind(localDate.Date + localTime, DateTimeKind.Unspecified);
    if (_zone.IsInvalidTime(local)) local = local.AddHours(1);

    var utc = TimeZoneInfo.ConvertTimeToUtc(local, _zone);
    return new DateTimeOffset(utc, TimeSpan.Zero);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Date plus time of day, marked Unspecified: a clock reading, zone not decided yet. | `local: 2026-03-08 02:30`<br>`Kind: Unspecified` |
| 4 | Ask the zone's rules: does 02:30 exist that night? No, the clocks jumped from 02:00 to 03:00. | `IsInvalidTime: true` |
| 4 | Move to the first time that does exist. | `local: 03:30 (summer time)` |
| 6 | Convert by the zone's rules. In summer time Chicago is UTC-5. | `utc: 2026-03-08 08:30` |
| 7 | Hand it back as an instant with offset zero: UTC, and it says so. | `08:30 +00:00` |

**Why it is written this way**

- `SpecifyKind(..., Unspecified)` matters: `ConvertTimeToUtc(value, zone)` refuses a `DateTime` whose `Kind` says it is already UTC, or local to the server. An unspecified reading is exactly what a shift plan is: '22:00, on the plant's clocks'.
- The zone's rules (`TimeZoneInfo`) know when daylight saving starts and ends in every year. Adding or subtracting a fixed number of hours would be right only half the year.
- A skipped time needs a decision; moving forward by an hour is the common one (a shift planned for 02:30 starts at the first moment that exists after it). An ambiguous time (01:30 in autumn) is taken as standard time by `ConvertTimeToUtc`; that is a choice too, and the tests pin it.
- Returning `DateTimeOffset` with offset zero, instead of a `DateTime`, keeps the 'this is UTC' information attached to the value wherever it goes.

### ShiftCalendar.ShiftAt

*Traced with an event at 08:00 UTC on 1 November 2026: the night the clocks go back*

![Line-by-line walkthrough of ShiftCalendar.ShiftAt](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public Shift ShiftAt(DateTimeOffset instant)
{
    var today = TimeZoneInfo.ConvertTime(instant, _zone).Date;

    var starts = new List<Tuple<DateTimeOffset, ShiftPattern, DateTime>>();
    for (var day = today.AddDays(-1); day <= today.AddDays(1); day = day.AddDays(1))
    {
        foreach (var shift in _pattern)
        {
            starts.Add(Tuple.Create(ToUtc(day, shift.LocalStart), shift, day));
        }
    }

    starts.Sort((a, b) => a.Item1.CompareTo(b.Item1));

    for (var i = starts.Count - 2; i >= 0; i--)
    {
        if (starts[i].Item1 <= instant)
        {
            return new Shift(starts[i].Item2.Name, starts[i].Item3, starts[i].Item1,
                starts[i + 1].Item1);
        }
    }

    throw new InvalidOperationException("No shift start found before " + instant.ToString("o") + ".");
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | On the plant's clocks, 08:00 UTC is 02:00 on 1 November (winter time now). | `today: 2026-11-01` |
| 6–10 | For yesterday, today and tomorrow, every shift start in UTC, through ToUtc. | `9 starts`<br>`Oct 31 Night: 03:00 UTC on Nov 1` |
| 14 | Sort by the instant. | `... Oct 31 Night 03:00, Nov 1 Day 12:00 ...` |
| 18 | Walk back from the end: the last start at or before 08:00. | `Oct 31 Night: 03:00 <= 08:00` |
| 20 | It ends where the next one starts: 12:00 UTC. | `Night, Oct 31`<br>`03:00 to 12:00 = 9 hours` |
| 25 | Cannot happen with a non-empty pattern, but a clear error beats a wrong shift. |  |

**Why it is written this way**

- Three days of starts always surround the instant: an event at 03:00 belongs to yesterday's night shift, and one at 23:00 to a shift that ends tomorrow.
- The end is the next start, computed in UTC. On the autumn night 22:00 local is 03:00 UTC (summer time) and 06:00 local is 12:00 UTC (winter time): 9 hours, without any special case in the code.
- Walking from `Count - 2` backwards guarantees that `i + 1` exists, so every shift found has an end.
- `<=` puts an event at exactly 06:00 in the Day shift, the one that starts then. Boundaries belong to the new interval; the tests check it.
- The production day is the local date of the shift's start, so the night shift of 31 October is reported on 31 October even though most of it is on 1 November.

## Exercise 2

### DowntimeRecorder.Start

*Traced with a jam at station 4, at 09:00 on the wall clock*

![Line-by-line walkthrough of DowntimeRecorder.Start](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
public void Start(string reason)
{
    if (_down) throw new InvalidOperationException("Downtime is already being recorded (" + _reason + ").");

    _reason = reason;
    _startedWall = _wall.UtcNow;
    _startedMonotonic = _monotonic.Elapsed;
    _down = true;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | One stop at a time. A second Start is a bug in the caller; say so loudly. | `_down: false` |
| 5 | Remember why. | `reason: jam at station 4` |
| 6 | WHEN: from the wall clock, because people need a time of day. | `startedWall: 09:00:00` |
| 7 | And the monotonic clock's reading, to measure HOW LONG later. | `startedMonotonic: 3712.4 s` |
| 8 | Now it is down. | `_down: true` |

**Why it is written this way**

- Both clocks are read at the start. The wall reading is for the report ('started at 09:00'); the monotonic reading means nothing on its own and only becomes useful when it is subtracted from a later one.
- The clocks come in through interfaces (`IWallClock`, `IMonotonicClock`). In the service, one `SystemClocks` object is both; in the tests, `FakeClocks` can set the wall clock back during a stop, which is the whole point of the exercise.
- Refusing a second `Start` turns a silent data error (the first stop's start time overwritten) into an exception the caller notices at once.

### DowntimeRecorder.Stop

*Traced with a 4-minute stop during which time sync set the wall clock back 5 minutes*

![Line-by-line walkthrough of DowntimeRecorder.Stop](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
public DowntimeEvent Stop()
{
    if (!_down) throw new InvalidOperationException("No downtime is being recorded.");

    var duration = _monotonic.Elapsed - _startedMonotonic;
    var wallMoved = _wall.UtcNow - _startedWall;
    var adjusted = (wallMoved - duration).Duration() > Tolerance;

    _down = false;
    return new DowntimeEvent(_reason, _startedWall, duration, adjusted);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Stopping without a start is refused. | `_down: true` |
| 5 | How long: the monotonic difference. Nothing could have moved it. | `3952.4 - 3712.4 = 240 s`<br>`duration: 4 min` |
| 6 | How far the wall clock moved meanwhile. | `08:59 - 09:00 = -1 min` |
| 7 | They differ by 5 minutes, far more than a second: the wall clock was adjusted. | `&#124;-1 - 4&#124; = 5 min > 1 s`<br>`adjusted: true` |
| 9 | Ready for the next stop. | `_down: false` |
| 10 | Started at 09:00, lasted 4 minutes, clock adjusted: a true record, with a note. | `jam, 09:00, 4 min, adjusted` |

**Why it is written this way**

- The duration never uses the wall clock. A wall-clock difference is off by any correction made during the stop, can be negative, and is an hour off on the nights daylight saving changes.
- The wall difference is still computed, only to compare. A large disagreement is worth recording: someone reading the log later sees start and end times that do not add up, and the flag explains why.
- `Duration()` is the absolute value of a `TimeSpan`, so a clock moved forward and a clock moved back are both detected.
- The tolerance of one second ignores the small, constant corrections that time synchronization makes all the time. Only a real jump is reported.

## Exercise 3

### ClockSkewEstimator

*Traced with a window of 3 and a PLC clock that is 133 s slow*

![Line-by-line walkthrough of ClockSkewEstimator](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public void Observe(DateTimeOffset deviceTime, DateTimeOffset arrival)
{
    _samples.Enqueue(arrival - deviceTime);
    while (_samples.Count > _window) _samples.Dequeue();
}

public TimeSpan Offset
{
    get
    {
        if (_samples.Count == 0) throw new InvalidOperationException("No messages observed yet.");
        return _samples.Min();
    }
}

public DateTimeOffset ToServerTime(DateTimeOffset deviceTime)
{
    return deviceTime + Offset;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Message 1: A - T = 133 s + 180 ms travel. | `samples: [133.180]` |
| 3 | Messages 2 and 3: one fast, one held up for 0.9 s. | `samples: [133.180, 133.020, 133.900]` |
| 4 | Message 4 arrives: four samples, the window is 3. The oldest goes. | `samples: [133.020, 133.900, 133.060]` |
| 11 | Asked for the offset: there are samples, so there is an answer. | `Count: 3` |
| 12 | The smallest: the message that travelled fastest. | `Offset: 133.020 s` |
| 18 | A device stamp of 09:57:47 is really 10:00:00.02 on our clock. | `09:57:47 -> 10:00:00.020` |

**Why it is written this way**

- Every sample is the clock difference plus a travel time, and travel time can only be added. The minimum is therefore the closest to the truth, and it is off by just the fastest message's travel time.
- An average would include the average travel time, and one message stuck for a second would move it noticeably. The minimum ignores slow messages completely.
- The window forgets old samples. Device clocks drift (a few seconds a day is common), and somebody may set the clock; samples from yesterday describe a different clock.
- `Offset` throws when there is nothing to go on. Returning zero would quietly claim that the device's clock is perfect.
- NTP, the protocol that sets your PC's clock, uses the same idea: it prefers the exchanges with the shortest round trip, because they contain the least network delay.

## Exercise 4

### LinearScale.Convert

*Traced with 0..27648 counts = 0..10 bar, margin 17.6 %, and three readings*

![Line-by-line walkthrough of LinearScale.Convert](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public Measurement Convert(double raw)
{
    var lowest = Math.Min(_rawLow, _rawHigh);
    var highest = Math.Max(_rawLow, _rawHigh);

    if (raw < lowest - _margin || raw > highest + _margin) return new Measurement(double.NaN,
        Quality.Bad);

    var value = _euLow + (raw - _rawLow) * (_euHigh - _euLow) / (_rawHigh - _rawLow);
    var quality = raw >= lowest && raw <= highest ? Quality.Good : Quality.Uncertain;
    return new Measurement(value, quality);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–4 | The raw range, whichever way round it was given. | `lowest 0, highest 27648`<br>`margin 4866` |
| 6 | Reading 32767: above 27648 + 4866 = 32514. That is no measurement. | `raw 32767: Bad, NaN` |
| 9 | Reading 13824: on the line, 0 + 13824 x 10 / 27648. | `raw 13824: 5.0 bar` |
| 10 | Inside the raw range: Good. | `Good` |
| 9 | Reading 29000: past the top, but inside the margin. Same line, no clamping. | `raw 29000: 10.49 bar` |
| 10 | Outside the range, inside the margin: Uncertain. | `Uncertain` |
| 11 | A value always leaves with its quality. | `10.49 bar (Uncertain)` |

**Why it is written this way**

- The check for Bad comes first, so no arithmetic is done on a reading that means 'broken wire'. Its value is `double.NaN`: any sum or average that includes it becomes NaN too, which is loud, instead of quietly wrong.
- The formula is the straight line through (rawLow, euLow) and (rawHigh, euHigh). It works for reversed ranges as well (a level sensor that reads 100 % at the bottom), because nothing assumes low < high except the min/max for the range check.
- An overrange value is not clamped. 10.49 bar on a 10 bar transmitter means the process is over its limit, which is exactly what the operator must see.
- The margin is a percentage of the span, so the same scale class works for 0..27648 counts and for 4..20 mA.

## Exercise 5

### CounterTracker.Next

*Traced with a 16-bit counter, at most 1,000 parts between readings: 65530, 120, then 12*

![Line-by-line walkthrough of CounterTracker.Next](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public CounterStep Next(long reading)
{
    if (reading < 0 || reading > _maxValue) throw new ArgumentOutOfRangeException("reading",
        reading, "A counter of this size cannot hold " + reading + ".");

    CounterStep step;
    if (!_seen)
    {
        step = new CounterStep(0, CounterChange.First);
    }
    else if (reading >= _last)
    {
        step = new CounterStep(reading - _last, CounterChange.Counted);
    }
    else
    {
        var rolled = (_maxValue - _last) + reading + 1;
        step = rolled <= _maxPlausibleDelta
            ? new CounterStep(rolled, CounterChange.RolledOver)
            : new CounterStep(reading, CounterChange.Reset);
    }

    _last = reading;
    _seen = true;
    return step;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | 120 fits in 16 bits. A value that does not means the tag is mapped wrong. | `reading 120, last 65530` |
| 11 | 120 is below 65530: the counter went down. | `down` |
| 17 | If it rolled over: 5 to the top, 1 to zero, 120 up to the reading. | `rolled = 5 + 120 + 1 = 126` |
| 18 | 126 parts in one interval is possible: a rollover. | `126 <= 1000`<br>`+126 RolledOver` |
| 23 | Remember 120 for next time. | `last: 120` |
| 17 | Next reading 12, below 120. A rollover would mean 65,428 parts. | `rolled = 65415 + 12 + 1 = 65428` |
| 20 | Impossible for this line: the PLC restarted, and 12 were made since. | `+12 Reset` |
| 25 | Every reading has been remembered and explained. | `last: 12` |

**Why it is written this way**

- The rollover formula counts the steps from the last value up to the maximum, the one step from the maximum to zero, and the steps from zero up to the reading.
- Rollover and reset look identical in the data (the value went down). Only knowledge from outside the counter can tell them apart, here the most the line can make between two readings.
- The first reading counts nothing: the counter might have stood at 40,000 since last year. Counting it would add 40,000 parts to the first shift after every service restart.
- `long` holds a 32-bit counter's maximum (4,294,967,295) and the totals of many shifts without overflowing.
- `_last` is updated on every path, including a reset. Otherwise the next reading would be compared with a value from before the restart.

## Exercise 6

### Quantity

*Traced with 180 °C to °F, then 5 kg + 2 lb, then 20 °C + 20 °C*

![Line-by-line walkthrough of Quantity](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public Quantity To(Unit target)
{
    if (target.Dimension != Unit.Dimension) throw new UnitMismatchException(Unit, target);

    var inBase = Value * Unit.Factor + Unit.Offset;
    return new Quantity((inBase - target.Offset) / target.Factor, target);
}

public Quantity Plus(Quantity other)
{
    if (Unit.Dimension == Dimension.Temperature) throw new InvalidOperationException("Two temperatures cannot be added.");

    return new Quantity(Value + other.To(Unit).Value, Unit);
}

public bool IsCloseTo(Quantity other, double relativeTolerance)
{
    var b = other.To(Unit).Value;
    return Math.Abs(Value - b) <= relativeTolerance * Math.Max(Math.Abs(Value), Math.Abs(b));
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | °C to °F: both temperatures, so it may convert. | `Temperature = Temperature` |
| 5 | Into the base unit, kelvin: 180 x 1 + 273.15. | `inBase = 453.15 K` |
| 6 | Out of the base unit into °F: (453.15 - 255.372) / 0.5556. | `356 °F` |
| 11 | 5 kg + 2 lb: kilograms are not a temperature, so adding is allowed. | `Mass` |
| 13 | Convert 2 lb into kg first, then add. The result is in this quantity's unit. | `2 lb = 0.907 kg`<br>`5.907 kg` |
| 11 | 20 °C + 20 °C: refused. Adding two temperatures has no meaning. | `InvalidOperationException` |
| 18 | IsCloseTo: bring the other value into this unit. | `1000 kg vs 999.9988 kg` |
| 19 | Close if the gap is within the tolerance of the larger value. | `0.0012 <= 0.1`<br>`true` |

**Why it is written this way**

- Every unit is defined by how to reach one base unit per dimension (kg, m, K). So any conversion is two steps, into the base and out of it, and n units need n definitions instead of n x n conversion factors.
- The offset is what makes temperatures special: 0 °C is 273.15 K. Converting with the factor alone would turn 20 °C into 20 K.
- `Plus` converts through `To`, so adding millimetres to kilograms throws `UnitMismatchException` without a separate check.
- Two absolute temperatures cannot be added (20 °C + 20 °C is not 40 °C in any useful sense). A real units library has a separate type for a temperature difference; here the operation is simply refused.
- `IsCloseTo` uses a relative tolerance, so the same 0.1 % works for grams and for tonnes. `==` on doubles fails after a single conversion because the last binary digit differs.

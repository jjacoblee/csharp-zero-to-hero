from lib import *


class S31E1a(Sol):
    title = "31 · Solution 1a · ShiftCalendar.ToUtc"
    goal = "Traced with Chicago, 8 March 2026 at 02:30: a local time that never happens"
    module, anchor = "31", "public DateTimeOffset ToUtc"
    steps = [
        ("var local = DateTime.SpecifyKind", "Date plus time of day, marked Unspecified: a clock reading, zone not decided yet.", "local: 2026-03-08 02:30\nKind: Unspecified"),
        ("if (_zone.IsInvalidTime(local))", "Ask the zone's rules: does 02:30 exist that night? No, the clocks jumped from 02:00 to 03:00.", "IsInvalidTime: true"),
        ("local = local.AddHours(1)", "Move to the first time that does exist.", "local: 03:30 (summer time)"),
        ("var utc = TimeZoneInfo.ConvertTimeToUtc(local, _zone)", "Convert by the zone's rules. In summer time Chicago is UTC-5.", "utc: 2026-03-08 08:30"),
        ("return new DateTimeOffset(utc, TimeSpan.Zero)", "Hand it back as an instant with offset zero: UTC, and it says so.", "08:30 +00:00"),
    ]
    why = [
        "`SpecifyKind(..., Unspecified)` matters: `ConvertTimeToUtc(value, zone)` refuses a `DateTime` whose `Kind` says it is already UTC, or local to the server. An unspecified reading is exactly what a shift plan is: '22:00, on the plant's clocks'.",
        "The zone's rules (`TimeZoneInfo`) know when daylight saving starts and ends in every year. Adding or subtracting a fixed number of hours would be right only half the year.",
        "A skipped time needs a decision; moving forward by an hour is the common one (a shift planned for 02:30 starts at the first moment that exists after it). An ambiguous time (01:30 in autumn) is taken as standard time by `ConvertTimeToUtc`; that is a choice too, and the tests pin it.",
        "Returning `DateTimeOffset` with offset zero, instead of a `DateTime`, keeps the 'this is UTC' information attached to the value wherever it goes.",
    ]


class S31E1b(Sol):
    title = "31 · Solution 1b · ShiftCalendar.ShiftAt"
    goal = "Traced with an event at 08:00 UTC on 1 November 2026: the night the clocks go back"
    module, anchor = "31", "public Shift ShiftAt"
    steps = [
        ("var today = TimeZoneInfo.ConvertTime(instant, _zone).Date", "On the plant's clocks, 08:00 UTC is 02:00 on 1 November (winter time now).", "today: 2026-11-01"),
        (("for (var day = today.AddDays(-1)", "starts.Add(Tuple.Create"), "For yesterday, today and tomorrow, every shift start in UTC, through ToUtc.", "9 starts\nOct 31 Night: 03:00 UTC on Nov 1"),
        ("starts.Sort", "Sort by the instant.", "... Oct 31 Night 03:00, Nov 1 Day 12:00 ..."),
        ("if (starts[i].Item1 <= instant)", "Walk back from the end: the last start at or before 08:00.", "Oct 31 Night: 03:00 <= 08:00"),
        ("return new Shift(starts[i].Item2.Name", "It ends where the next one starts: 12:00 UTC.", "Night, Oct 31\n03:00 to 12:00 = 9 hours"),
        ("throw new InvalidOperationException", "Cannot happen with a non-empty pattern, but a clear error beats a wrong shift.", ""),
    ]
    why = [
        "Three days of starts always surround the instant: an event at 03:00 belongs to yesterday's night shift, and one at 23:00 to a shift that ends tomorrow.",
        "The end is the next start, computed in UTC. On the autumn night 22:00 local is 03:00 UTC (summer time) and 06:00 local is 12:00 UTC (winter time): 9 hours, without any special case in the code.",
        "Walking from `Count - 2` backwards guarantees that `i + 1` exists, so every shift found has an end.",
        "`<=` puts an event at exactly 06:00 in the Day shift, the one that starts then. Boundaries belong to the new interval; the tests check it.",
        "The production day is the local date of the shift's start, so the night shift of 31 October is reported on 31 October even though most of it is on 1 November.",
    ]


class S31E2a(Sol):
    title = "31 · Solution 2a · DowntimeRecorder.Start"
    goal = "Traced with a jam at station 4, at 09:00 on the wall clock"
    module, anchor = "31", "public void Start"
    steps = [
        ("if (_down) throw", "One stop at a time. A second Start is a bug in the caller; say so loudly.", "_down: false"),
        ("_reason = reason", "Remember why.", "reason: jam at station 4"),
        ("_startedWall = _wall.UtcNow", "WHEN: from the wall clock, because people need a time of day.", "startedWall: 09:00:00"),
        ("_startedMonotonic = _monotonic.Elapsed", "And the monotonic clock's reading, to measure HOW LONG later.", "startedMonotonic: 3712.4 s"),
        ("_down = true", "Now it is down.", "_down: true"),
    ]
    why = [
        "Both clocks are read at the start. The wall reading is for the report ('started at 09:00'); the monotonic reading means nothing on its own and only becomes useful when it is subtracted from a later one.",
        "The clocks come in through interfaces (`IWallClock`, `IMonotonicClock`). In the service, one `SystemClocks` object is both; in the tests, `FakeClocks` can set the wall clock back during a stop, which is the whole point of the exercise.",
        "Refusing a second `Start` turns a silent data error (the first stop's start time overwritten) into an exception the caller notices at once.",
    ]


class S31E2b(Sol):
    title = "31 · Solution 2b · DowntimeRecorder.Stop"
    goal = "Traced with a 4-minute stop during which time sync set the wall clock back 5 minutes"
    module, anchor = "31", "public DowntimeEvent Stop"
    steps = [
        ("if (!_down) throw", "Stopping without a start is refused.", "_down: true"),
        ("var duration = _monotonic.Elapsed - _startedMonotonic", "How long: the monotonic difference. Nothing could have moved it.", "3952.4 - 3712.4 = 240 s\nduration: 4 min"),
        ("var wallMoved = _wall.UtcNow - _startedWall", "How far the wall clock moved meanwhile.", "08:59 - 09:00 = -1 min"),
        ("var adjusted = (wallMoved - duration).Duration() > Tolerance", "They differ by 5 minutes, far more than a second: the wall clock was adjusted.", "|-1 - 4| = 5 min > 1 s\nadjusted: true"),
        ("_down = false", "Ready for the next stop.", "_down: false"),
        ("return new DowntimeEvent", "Started at 09:00, lasted 4 minutes, clock adjusted: a true record, with a note.", "jam, 09:00, 4 min, adjusted"),
    ]
    why = [
        "The duration never uses the wall clock. A wall-clock difference is off by any correction made during the stop, can be negative, and is an hour off on the nights daylight saving changes.",
        "The wall difference is still computed, only to compare. A large disagreement is worth recording: someone reading the log later sees start and end times that do not add up, and the flag explains why.",
        "`Duration()` is the absolute value of a `TimeSpan`, so a clock moved forward and a clock moved back are both detected.",
        "The tolerance of one second ignores the small, constant corrections that time synchronization makes all the time. Only a real jump is reported.",
    ]


class S31E3(Sol):
    title = "31 · Solution 3 · ClockSkewEstimator"
    goal = "Traced with a window of 3 and a PLC clock that is 133 s slow"
    module, anchor = "31", "public sealed class ClockSkewEstimator"
    rows = (16, 34)
    steps = [
        ("_samples.Enqueue(arrival - deviceTime)", "Message 1: A - T = 133 s + 180 ms travel.", "samples: [133.180]"),
        ("_samples.Enqueue(arrival - deviceTime)", "Messages 2 and 3: one fast, one held up for 0.9 s.", "samples: [133.180, 133.020, 133.900]"),
        ("while (_samples.Count > _window) _samples.Dequeue()", "Message 4 arrives: four samples, the window is 3. The oldest goes.", "samples: [133.020, 133.900, 133.060]"),
        ("if (_samples.Count == 0) throw", "Asked for the offset: there are samples, so there is an answer.", "Count: 3"),
        ("return _samples.Min()", "The smallest: the message that travelled fastest.", "Offset: 133.020 s"),
        ("return deviceTime + Offset", "A device stamp of 09:57:47 is really 10:00:00.02 on our clock.", "09:57:47 -> 10:00:00.020"),
    ]
    why = [
        "Every sample is the clock difference plus a travel time, and travel time can only be added. The minimum is therefore the closest to the truth, and it is off by just the fastest message's travel time.",
        "An average would include the average travel time, and one message stuck for a second would move it noticeably. The minimum ignores slow messages completely.",
        "The window forgets old samples. Device clocks drift (a few seconds a day is common), and somebody may set the clock; samples from yesterday describe a different clock.",
        "`Offset` throws when there is nothing to go on. Returning zero would quietly claim that the device's clock is perfect.",
        "NTP, the protocol that sets your PC's clock, uses the same idea: it prefers the exchanges with the shortest round trip, because they contain the least network delay.",
    ]


class S31E4(Sol):
    title = "31 · Solution 4 · LinearScale.Convert"
    goal = "Traced with 0..27648 counts = 0..10 bar, margin 17.6 %, and three readings"
    module, anchor = "31", "public Measurement Convert"
    steps = [
        (("var lowest", "var highest"), "The raw range, whichever way round it was given.", "lowest 0, highest 27648\nmargin 4866"),
        ("if (raw < lowest - _margin", "Reading 32767: above 27648 + 4866 = 32514. That is no measurement.", "raw 32767: Bad, NaN"),
        ("var value = _euLow", "Reading 13824: on the line, 0 + 13824 x 10 / 27648.", "raw 13824: 5.0 bar"),
        ("var quality = raw >= lowest", "Inside the raw range: Good.", "Good"),
        ("var value = _euLow", "Reading 29000: past the top, but inside the margin. Same line, no clamping.", "raw 29000: 10.49 bar"),
        ("var quality = raw >= lowest", "Outside the range, inside the margin: Uncertain.", "Uncertain"),
        ("return new Measurement(value, quality)", "A value always leaves with its quality.", "10.49 bar (Uncertain)"),
    ]
    why = [
        "The check for Bad comes first, so no arithmetic is done on a reading that means 'broken wire'. Its value is `double.NaN`: any sum or average that includes it becomes NaN too, which is loud, instead of quietly wrong.",
        "The formula is the straight line through (rawLow, euLow) and (rawHigh, euHigh). It works for reversed ranges as well (a level sensor that reads 100 % at the bottom), because nothing assumes low < high except the min/max for the range check.",
        "An overrange value is not clamped. 10.49 bar on a 10 bar transmitter means the process is over its limit, which is exactly what the operator must see.",
        "The margin is a percentage of the span, so the same scale class works for 0..27648 counts and for 4..20 mA.",
    ]


class S31E5(Sol):
    title = "31 · Solution 5 · CounterTracker.Next"
    goal = "Traced with a 16-bit counter, at most 1,000 parts between readings: 65530, 120, then 12"
    module, anchor = "31", "public CounterStep Next"
    steps = [
        ("if (reading < 0 || reading > _maxValue)", "120 fits in 16 bits. A value that does not means the tag is mapped wrong.", "reading 120, last 65530"),
        ("else if (reading >= _last)", "120 is below 65530: the counter went down.", "down"),
        ("var rolled = (_maxValue - _last) + reading + 1", "If it rolled over: 5 to the top, 1 to zero, 120 up to the reading.", "rolled = 5 + 120 + 1 = 126"),
        ("step = rolled <= _maxPlausibleDelta", "126 parts in one interval is possible: a rollover.", "126 <= 1000\n+126 RolledOver"),
        ("_last = reading", "Remember 120 for next time.", "last: 120"),
        ("var rolled = (_maxValue - _last) + reading + 1", "Next reading 12, below 120. A rollover would mean 65,428 parts.", "rolled = 65415 + 12 + 1 = 65428"),
        ("new CounterStep(reading, CounterChange.Reset)", "Impossible for this line: the PLC restarted, and 12 were made since.", "+12 Reset"),
        ("return step", "Every reading has been remembered and explained.", "last: 12"),
    ]
    why = [
        "The rollover formula counts the steps from the last value up to the maximum, the one step from the maximum to zero, and the steps from zero up to the reading.",
        "Rollover and reset look identical in the data (the value went down). Only knowledge from outside the counter can tell them apart, here the most the line can make between two readings.",
        "The first reading counts nothing: the counter might have stood at 40,000 since last year. Counting it would add 40,000 parts to the first shift after every service restart.",
        "`long` holds a 32-bit counter's maximum (4,294,967,295) and the totals of many shifts without overflowing.",
        "`_last` is updated on every path, including a reset. Otherwise the next reading would be compared with a value from before the restart.",
    ]


class S31E6(Sol):
    title = "31 · Solution 6 · Quantity"
    goal = "Traced with 180 °C to °F, then 5 kg + 2 lb, then 20 °C + 20 °C"
    module, anchor = "31", "public sealed class Quantity"
    rows = (17, 36)
    steps = [
        ("if (target.Dimension != Unit.Dimension)", "°C to °F: both temperatures, so it may convert.", "Temperature = Temperature"),
        ("var inBase = Value * Unit.Factor + Unit.Offset", "Into the base unit, kelvin: 180 x 1 + 273.15.", "inBase = 453.15 K"),
        ("return new Quantity((inBase - target.Offset) / target.Factor", "Out of the base unit into °F: (453.15 - 255.372) / 0.5556.", "356 °F"),
        ("if (Unit.Dimension == Dimension.Temperature)", "5 kg + 2 lb: kilograms are not a temperature, so adding is allowed.", "Mass"),
        ("return new Quantity(Value + other.To(Unit).Value, Unit)", "Convert 2 lb into kg first, then add. The result is in this quantity's unit.", "2 lb = 0.907 kg\n5.907 kg"),
        ("if (Unit.Dimension == Dimension.Temperature)", "20 °C + 20 °C: refused. Adding two temperatures has no meaning.", "InvalidOperationException"),
        ("var b = other.To(Unit).Value", "IsCloseTo: bring the other value into this unit.", "1000 kg vs 999.9988 kg"),
        ("return Math.Abs(Value - b) <= relativeTolerance", "Close if the gap is within the tolerance of the larger value.", "0.0012 <= 0.1\ntrue"),
    ]
    why = [
        "Every unit is defined by how to reach one base unit per dimension (kg, m, K). So any conversion is two steps, into the base and out of it, and n units need n definitions instead of n x n conversion factors.",
        "The offset is what makes temperatures special: 0 °C is 273.15 K. Converting with the factor alone would turn 20 °C into 20 K.",
        "`Plus` converts through `To`, so adding millimetres to kilograms throws `UnitMismatchException` without a separate check.",
        "Two absolute temperatures cannot be added (20 °C + 20 °C is not 40 °C in any useful sense). A real units library has a separate type for a temperature difference; here the operation is simply refused.",
        "`IsCloseTo` uses a relative tolerance, so the same 0.1 % works for grams and for tonnes. `==` on doubles fails after a single conversion because the last binary digit differs.",
    ]

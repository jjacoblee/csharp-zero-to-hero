# Solutions explained · 35 · Production debugging: when it breaks anyway

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### AlertRule.Observe

*Traced with fire above 80, clear below 40, 3 samples: queue 110, 15, 120, 180, 260*

![Line-by-line walkthrough of AlertRule.Observe](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
public AlertChange Observe(double value)
{
    _aboveInARow = value > _fireAbove ? _aboveInARow + 1 : 0;
    _belowInARow = value < _clearBelow ? _belowInARow + 1 : 0;

    if (!Firing && _aboveInARow >= _forSamples)
    {
        Firing = true;
        return AlertChange.Fired;
    }

    if (Firing && _belowInARow >= _forSamples)
    {
        Firing = false;
        return AlertChange.Cleared;
    }

    return AlertChange.None;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | 110: above 80. One in a row. | `above: 1` |
| 4 | Not below 40, so that count is 0. | `below: 0` |
| 18 | 1 is not 3: nothing yet. A single spike never pages. | `None` |
| 3 | 15: not above. The count starts again. | `above: 0` |
| 3 | 120, 180, 260: three in a row. | `above: 3` |
| 6 | Not firing yet, and 3 reached. | `fire` |
| 8–9 | Fire once. The next samples above 80 return None: one page, not one a minute. | `Fired` |
| 12 | Clearing needs 3 samples below 40, not just below 80. | `dead band 40..80` |

**Why it is written this way**

- Two counters, each reset by any sample that does not continue its streak, are the whole duration logic. Prometheus calls it `for: 3m`.
- Two limits make a dead band. A queue hovering at 80 sits inside it and changes nothing, exactly like a level switch with hysteresis.
- NaN needs no special case: every comparison with NaN is false, so a missing sample resets both counts. It can neither fire nor clear the alert.
- `Fired` and `Cleared` are returned only on the change. Whatever sends pages or messages acts on changes, never on states.

## Exercise 2

### LatencyStats.Percentile

*Traced with ten timings: 12 3 7 1 9 5 10 2 8 4, p = 95*

![Line-by-line walkthrough of LatencyStats.Percentile](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
public static double Percentile(IEnumerable<double> values, double p)
{
    var sorted = values.OrderBy(v => v).ToList();
    if (sorted.Count == 0) throw new ArgumentException("No values.");
    if (p <= 0 || p > 100) throw new ArgumentException("p must be above 0 and at most 100.");

    var rank = (int)Math.Ceiling(p / 100 * sorted.Count);
    return sorted[rank - 1];
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A sorted COPY. The caller's list is not touched. | `1 2 3 4 5 7 8 9 10 12` |
| 4 | There are values. | `10 values` |
| 5 | 95 is a valid percentile. | `p: 95` |
| 7 | 95 % of 10 is 9.5; round UP to the 10th value. | `rank: 10` |
| 8 | Ranks count from 1, lists from 0. | `12` |

**Why it is written this way**

- Nearest rank always returns a value that really occurred, which makes it easy to explain: 'one request in a hundred took 8.3 seconds or more'.
- Rounding the rank up is what makes p100 the maximum and keeps the result inside the list for every p above 0.
- Sorting is O(n log n). For millions of requests a monitoring system uses a histogram or a sketch (HdrHistogram, t-digest) instead; the meaning is the same.
- `By` (next in the file) groups requests by a key and computes p50 and p99 per group from that group's own timings. Percentiles are never averaged.

### LatencyStats.By

*Traced with 2,000 requests from lines L1 to L4*

![Line-by-line walkthrough of LatencyStats.By](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
public static IReadOnlyList<LatencyRow> By(IEnumerable<RequestRecord> requests,
    Func<RequestRecord, string> key)
{
    return requests
        .GroupBy(key)
        .Select(g =>
        {
            var ms = g.Select(r => r.Milliseconds).ToList();
            return new LatencyRow(g.Key, ms.Count, Percentile(ms, 50), Percentile(ms, 99));
        })
        .OrderByDescending(row => row.P99)
        .ThenBy(row => row.Key, StringComparer.Ordinal)
        .ToList();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | One group per line. | `L1 L2 L3 L4` |
| 8 | The timings of one line. | `L4: 500 timings` |
| 9 | Percentiles from that line's own requests. | `L4: p50 31, p99 9705` |
| 11 | Slowest tail first. | `L4, then the rest` |
| 12 | Equal p99s in a stable, predictable order. | `L1 L2 L3` |

**Why it is written this way**

- The key is a function, so the same method breaks down by line, endpoint, server or customer. Trying several keys is how you find the common factor of the slow requests.
- Each row's percentiles come from its own requests. Averaging per-server p99s gives a number that means nothing.
- The count matters: a p99 from 12 requests is a guess. Always show how many requests a percentile is based on.

## Exercise 3

### WaitGraph.FindDeadlock, following the arrows

*Traced with the 02:14 dump: T1 holds OrderQueue, T5 holds LineCache*

![Line-by-line walkthrough of WaitGraph.FindDeadlock, following the arrows](../media/sol3a.gif)

<sub>[Open as a video](../media/sol3a.mp4) to pause on any step.</sub>

```csharp
public static IReadOnlyList<string> FindDeadlock(IReadOnlyList<ThreadState> threads)
{
    foreach (var start in threads)
    {
        var path = new List<ThreadState>();
        var current = start;
        while (current != null && current.WaitsFor != null && !path.Contains(current))
        {
            path.Add(current);
            current = HolderOf(threads, current.WaitsFor);
        }

        if (current == null || current.WaitsFor == null) continue;

        var cycle = path.Skip(path.IndexOf(current)).ToList();
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Start from T1 (order poller). | `start: T1` |
| 7 | T1 waits for LineCache. | `path: T1` |
| 10 | LineCache is held by T5. | `current: T5` |
| 7 | T5 waits for OrderQueue, held by T1. | `path: T1, T5` |
| 7 | Back at T1, which is already on the path: the loop stops. | `current: T1 again` |
| 13 | It did not stop at a free thread: this is a cycle. | `cycle` |
| 15 | The cycle is the path from where T1 first appeared. | `T1, T5` |

**Why it is written this way**

- Every waiting thread has exactly one arrow (it waits for one lock, which has one holder), so following arrows needs no graph library: just a loop.
- The loop stops in three ways: a lock nobody holds (`current == null`), a thread that is not waiting (the end of a chain), or a thread already on the path (a cycle).
- A thread that only waits BEHIND a cycle, like T9, leads into the cycle; `IndexOf(current)` cuts its own part off, so only T1 and T5 are reported.

### WaitGraph.FindDeadlock, the report

*The cycle T1, T5, written so a person can act on it*

![Line-by-line walkthrough of WaitGraph.FindDeadlock, the report](../media/sol3b.gif)

<sub>[Open as a video](../media/sol3b.mp4) to pause on any step.</sub>

```csharp
        var cycle = path.Skip(path.IndexOf(current)).ToList();
        var first = cycle.IndexOf(cycle.OrderBy(t => t.Thread, StringComparer.Ordinal).First());
        var ordered = cycle.Skip(first).Concat(cycle.Take(first)).ToList();
        var lines = new List<string>();
        for (var i = 0; i < ordered.Count; i++)
        {
            var thread = ordered[i];
            var previous = ordered[(i + ordered.Count - 1) % ordered.Count];
            lines.Add(thread.Thread + " holds " + previous.WaitsFor + ",
                waits for " + thread.WaitsFor);
        }

        return lines;
    }

    return new List<string>();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 2 | Start at the smallest name, so the same deadlock always reads the same. | `first: T1` |
| 3 | Rotate the cycle; the order of the arrows stays. | `T1, T5` |
| 8 | For T1 the previous one is T5 (it wraps round). | `previous: T5` |
| 9 | T1 holds what T5 wants, and waits for LineCache. | `T1 holds OrderQueue, waits for LineCache` |
| 9 | T5 holds what T1 wants. | `T5 holds LineCache, waits for OrderQueue` |
| 13 | Two lines: two locks, taken in opposite orders. | `deadlock` |

**Why it is written this way**

- The lock a thread 'holds' in the report is the one the previous thread waits for. That pairs each lock with both of its threads, which is what the fix needs.
- A stable starting point (the smallest name) makes two dumps of the same deadlock produce the same text, so they can be compared or searched for.
- `HeadBlocker` (later in the file) follows the arrows the same way from one thread, and answers with the thread at the end of the chain, a lock nobody holds, or 'deadlock'.

## Exercise 4

### LeakFinder.Suspects

*Traced with four snapshots, 08:00 to 11:00*

![Line-by-line walkthrough of LeakFinder.Suspects](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public static IReadOnlyList<LeakSuspect> Suspects(IEnumerable<HeapSnapshot> snapshots,
    long minGrowthBytes)
{
    var series = snapshots.OrderBy(s => s.TakenAt).ToList();
    if (series.Count < 2) throw new ArgumentException("A trend needs at least two snapshots.");

    var hours = (series[series.Count - 1].TakenAt - series[0].TakenAt).TotalHours;
    if (hours <= 0) throw new ArgumentException("No time between the snapshots.");
    var types = series.SelectMany(s => s.BytesByType.Keys).Distinct();
    var suspects = new List<LeakSuspect>();

    foreach (var type in types)
    {
        var bytes = series.Select(s => BytesOf(s, type)).ToList();
        var steps = bytes.Zip(bytes.Skip(1), (before, after) => after > before);
        var alwaysGrows = steps.All(grew => grew);
        var growth = bytes[bytes.Count - 1] - bytes[0];
        if (!alwaysGrows || growth < minGrowthBytes) continue;

        suspects.Add(new LeakSuspect(type, bytes[0], bytes[bytes.Count - 1], growth / hours));
    }

    return suspects.OrderByDescending(s => s.BytesPerHour).ToList();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | In time order, whatever order they came in. | `08 09 10 11` |
| 7 | From the first to the last snapshot. | `3 hours` |
| 9 | Every type in any snapshot. | `Byte[] String LineCacheEntry TagChangedHandler` |
| 14 | Byte[]: one value per snapshot. | `9800 9900 9700 9850 kB` |
| 16 | Down from 9900 to 9700: not always growing. Big, but not a leak. | `false` |
| 15 | TagChangedHandler: each snapshot against the next. | `2100 4300 6400 8600` |
| 16 | Up, up, up. | `true` |
| 20 | 6.5 MB in 3 hours. | `+2.2 MB per hour` |

**Why it is written this way**

- `Zip` with the same list shifted by one pairs each value with the next, so 'grew every time' is one line.
- Strict growth across several snapshots is what separates a leak from a cache that is merely full at the moment.
- A type missing from a snapshot counts as 0 there, so a type that appears and then grows is found too.
- The minimum filters noise: a few kilobytes of growth over an hour is not worth an investigation.

## Exercise 5

### ChangeHunt.FirstBad

*Traced with 64 commits; the first bad one is 41*

![Line-by-line walkthrough of ChangeHunt.FirstBad](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static int FirstBad<T>(IReadOnlyList<T> versions, Func<T, bool> isBad)
{
    if (versions.Count < 2) throw new ArgumentException("Needs a good and a bad version.");

    var good = 0;
    var bad = versions.Count - 1;
    while (bad - good > 1)
    {
        var middle = good + (bad - good) / 2;
        if (isBad(versions[middle])) bad = middle;
        else good = middle;
    }

    return bad;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5–6 | Commit 0 is known good, commit 63 known bad. | `good 0, bad 63` |
| 9 | Test the middle of what is still in doubt. | `middle 31` |
| 11 | 31 is fine: everything before it is fine too. | `good 31, bad 63` |
| 9 |  | `middle 47` |
| 10 | 47 hangs: the first bad one is 47 or earlier. | `good 31, bad 47` |
| 7 | 39 good, 43 bad, 41 bad, 40 good... | `good 40, bad 41` |
| 14 | Neighbours: 41 is the first bad commit. 6 tests. | `41` |

**Why it is written this way**

- The two indexes always point at a known good and a known bad version, and each test halves the distance. That is why 64 versions take 6 tests and 1,000 take 10.
- `good + (bad - good) / 2` instead of `(good + bad) / 2` cannot overflow for very large lists. Here it never would; it is the habit that matters.
- The ends are never tested: the caller already knows them, and in a plant each test can mean deploying to a test rig.
- It assumes that once bad, every later version is bad. A flaky problem breaks that; then each test needs several runs.

## Exercise 6

### IncidentTimeline.Build

*Traced with LINE-PC-4, whose clock is 11 seconds behind*

![Line-by-line walkthrough of IncidentTimeline.Build](../media/sol6a.gif)

<sub>[Open as a video](../media/sol6a.mp4) to pause on any step.</sub>

```csharp
public static IReadOnlyList<TimelineEntry> Build(IEnumerable<LogLine> lines,
    IDictionary<string, TimeSpan> clockAhead, string correlationId)
{
    return lines
        .Where(l => correlationId == null || l.CorrelationId == correlationId)
        .Select(l => new TimelineEntry(Corrected(l, clockAhead), l.Server, l.Text))
        .OrderBy(e => e.At)
        .ToList();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | No id given: every line. With an id: only that order's lines. | `6 lines` |
| 6 | LINE-PC-4 wrote 02:00:09. It is 11 s behind, so ahead by -11 s. | `02:00:09 - (-11 s)` |
| 6 | Corrected: 02:00:20. MES-01 has no correction. | `02:00:20` |
| 7 | Sort by the corrected time. Equal times keep their log order. | `created, locks, requested, alert` |
| 8 | One timeline, true to the reference clock. | `6 entries` |

**Why it is written this way**

- Subtracting 'how far ahead' works for both directions: a clock 5 s ahead loses 5 s, a clock 11 s behind gains 11 s.
- The offsets come from evidence: an NTP log, or one event both servers logged (a request sent and received). Module 31 shows how far apart clocks drift.
- `OrderBy` is stable, so two lines from the same server at the same millisecond stay in the order that server wrote them.
- `Render` (next in the file) prints each entry relative to the first one: 'T+00:13:47.000' is easier to reason about than three timestamps.

### IncidentTimeline.Render

*Traced with the corrected timeline of the 02:14 hang*

![Line-by-line walkthrough of IncidentTimeline.Render](../media/sol6b.gif)

<sub>[Open as a video](../media/sol6b.mp4) to pause on any step.</sub>

```csharp
public static IReadOnlyList<string> Render(IReadOnlyList<TimelineEntry> timeline)
{
    if (timeline.Count == 0) return new List<string>();

    const string Elapsed = @"hh\:mm\:ss\.fff";
    var start = timeline[0].At;
    return timeline
        .Select(e => "T+" + (e.At - start).ToString(Elapsed) + " [" + e.Server + "] " + e.Text)
        .ToList();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | An empty timeline renders nothing. | `6 entries` |
| 5 | Hours, minutes, seconds, milliseconds. | `hh:mm:ss.fff` |
| 6 | Everything is measured from the first event. | `02:00:14` |
| 8 | The alert: 13 minutes 47 seconds after the order was created. | `T+00:13:47.000 [MES-01] queue length alert fired` |
| 9 | Ready to paste into the review. | `6 lines` |

**Why it is written this way**

- Relative times make the story readable: how long after the trigger did the alert fire, how long until service was restored.
- Milliseconds matter when the question is which of two threads went first.
- The server name in brackets keeps the source of every line visible, so nobody has to trust the merge blindly.

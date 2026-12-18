from lib import *


class S35E1(Sol):
    title = "35 · Solution 1 · AlertRule.Observe"
    goal = "Traced with fire above 80, clear below 40, 3 samples: queue 110, 15, 120, 180, 260"
    module, anchor = "35", "public AlertChange Observe"
    steps = [
        ("_aboveInARow = value > _fireAbove", "110: above 80. One in a row.", "above: 1"),
        ("_belowInARow = value < _clearBelow", "Not below 40, so that count is 0.", "below: 0"),
        ("return AlertChange.None", "1 is not 3: nothing yet. A single spike never pages.", "None"),
        ("_aboveInARow = value > _fireAbove", "15: not above. The count starts again.", "above: 0"),
        ("_aboveInARow = value > _fireAbove", "120, 180, 260: three in a row.", "above: 3"),
        ("if (!Firing && _aboveInARow >= _forSamples)", "Not firing yet, and 3 reached.", "fire"),
        ((7, 8), "Fire once. The next samples above 80 return None: one page, not one a minute.", "Fired"),
        ("if (Firing && _belowInARow >= _forSamples)", "Clearing needs 3 samples below 40, not just below 80.", "dead band 40..80"),
    ]
    why = [
        "Two counters, each reset by any sample that does not continue its streak, are the whole duration logic. Prometheus calls it `for: 3m`.",
        "Two limits make a dead band. A queue hovering at 80 sits inside it and changes nothing, exactly like a level switch with hysteresis.",
        "NaN needs no special case: every comparison with NaN is false, so a missing sample resets both counts. It can neither fire nor clear the alert.",
        "`Fired` and `Cleared` are returned only on the change. Whatever sends pages or messages acts on changes, never on states.",
    ]


class S35E2a(Sol):
    title = "35 · Solution 2a · LatencyStats.Percentile"
    goal = "Traced with ten timings: 12 3 7 1 9 5 10 2 8 4, p = 95"
    module, anchor = "35", "public static double Percentile"
    steps = [
        ("var sorted = values.OrderBy(v => v).ToList()", "A sorted COPY. The caller's list is not touched.", "1 2 3 4 5 7 8 9 10 12"),
        ("if (sorted.Count == 0)", "There are values.", "10 values"),
        ("if (p <= 0 || p > 100)", "95 is a valid percentile.", "p: 95"),
        ("var rank = (int)Math.Ceiling(p / 100 * sorted.Count)", "95 % of 10 is 9.5; round UP to the 10th value.", "rank: 10"),
        ("return sorted[rank - 1]", "Ranks count from 1, lists from 0.", "12"),
    ]
    why = [
        "Nearest rank always returns a value that really occurred, which makes it easy to explain: 'one request in a hundred took 8.3 seconds or more'.",
        "Rounding the rank up is what makes p100 the maximum and keeps the result inside the list for every p above 0.",
        "Sorting is O(n log n). For millions of requests a monitoring system uses a histogram or a sketch (HdrHistogram, t-digest) instead; the meaning is the same.",
        "`By` (next in the file) groups requests by a key and computes p50 and p99 per group from that group's own timings. Percentiles are never averaged.",
    ]


class S35E2b(Sol):
    title = "35 · Solution 2b · LatencyStats.By"
    goal = "Traced with 2,000 requests from lines L1 to L4"
    module, anchor = "35", "public static IReadOnlyList<LatencyRow> By"
    steps = [
        (".GroupBy(key)", "One group per line.", "L1 L2 L3 L4"),
        ("var ms = g.Select(r => r.Milliseconds).ToList()", "The timings of one line.", "L4: 500 timings"),
        ("return new LatencyRow(g.Key, ms.Count, Percentile(ms, 50), Percentile(ms, 99))", "Percentiles from that line's own requests.", "L4: p50 31, p99 9705"),
        (".OrderByDescending(row => row.P99)", "Slowest tail first.", "L4, then the rest"),
        (".ThenBy(row => row.Key, StringComparer.Ordinal)", "Equal p99s in a stable, predictable order.", "L1 L2 L3"),
    ]
    why = [
        "The key is a function, so the same method breaks down by line, endpoint, server or customer. Trying several keys is how you find the common factor of the slow requests.",
        "Each row's percentiles come from its own requests. Averaging per-server p99s gives a number that means nothing.",
        "The count matters: a p99 from 12 requests is a guess. Always show how many requests a percentile is based on.",
    ]


class S35E3a(Sol):
    title = "35 · Solution 3a · WaitGraph.FindDeadlock, following the arrows"
    goal = "Traced with the 02:14 dump: T1 holds OrderQueue, T5 holds LineCache"
    module, anchor = "35", "public static IReadOnlyList<string> FindDeadlock"
    rows = (0, 14)
    steps = [
        ("foreach (var start in threads)", "Start from T1 (order poller).", "start: T1"),
        ("while (current != null && current.WaitsFor != null && !path.Contains(current))", "T1 waits for LineCache.", "path: T1"),
        ("current = HolderOf(threads, current.WaitsFor)", "LineCache is held by T5.", "current: T5"),
        ("while (current != null && current.WaitsFor != null && !path.Contains(current))", "T5 waits for OrderQueue, held by T1.", "path: T1, T5"),
        ("while (current != null && current.WaitsFor != null && !path.Contains(current))", "Back at T1, which is already on the path: the loop stops.", "current: T1 again"),
        ("if (current == null || current.WaitsFor == null) continue", "It did not stop at a free thread: this is a cycle.", "cycle"),
        ("var cycle = path.Skip(path.IndexOf(current)).ToList()", "The cycle is the path from where T1 first appeared.", "T1, T5"),
    ]
    why = [
        "Every waiting thread has exactly one arrow (it waits for one lock, which has one holder), so following arrows needs no graph library: just a loop.",
        "The loop stops in three ways: a lock nobody holds (`current == null`), a thread that is not waiting (the end of a chain), or a thread already on the path (a cycle).",
        "A thread that only waits BEHIND a cycle, like T9, leads into the cycle; `IndexOf(current)` cuts its own part off, so only T1 and T5 are reported.",
    ]


class S35E3b(Sol):
    title = "35 · Solution 3b · WaitGraph.FindDeadlock, the report"
    goal = "The cycle T1, T5, written so a person can act on it"
    module, anchor = "35", "public static IReadOnlyList<string> FindDeadlock"
    rows = (14, 29)
    steps = [
        ("var first = cycle.IndexOf", "Start at the smallest name, so the same deadlock always reads the same.", "first: T1"),
        ("var ordered = cycle.Skip(first).Concat(cycle.Take(first))", "Rotate the cycle; the order of the arrows stays.", "T1, T5"),
        ("var previous = ordered[(i + ordered.Count - 1) % ordered.Count]", "For T1 the previous one is T5 (it wraps round).", "previous: T5"),
        ("lines.Add(thread.Thread + \" holds \"", "T1 holds what T5 wants, and waits for LineCache.", "T1 holds OrderQueue, waits for LineCache"),
        ("lines.Add(thread.Thread + \" holds \"", "T5 holds what T1 wants.", "T5 holds LineCache, waits for OrderQueue"),
        ("return lines", "Two lines: two locks, taken in opposite orders.", "deadlock"),
    ]
    why = [
        "The lock a thread 'holds' in the report is the one the previous thread waits for. That pairs each lock with both of its threads, which is what the fix needs.",
        "A stable starting point (the smallest name) makes two dumps of the same deadlock produce the same text, so they can be compared or searched for.",
        "`HeadBlocker` (later in the file) follows the arrows the same way from one thread, and answers with the thread at the end of the chain, a lock nobody holds, or 'deadlock'.",
    ]


class S35E4(Sol):
    title = "35 · Solution 4 · LeakFinder.Suspects"
    goal = "Traced with four snapshots, 08:00 to 11:00"
    module, anchor = "35", "public static IReadOnlyList<LeakSuspect> Suspects"
    steps = [
        ("var series = snapshots.OrderBy(s => s.TakenAt).ToList()", "In time order, whatever order they came in.", "08 09 10 11"),
        ("var hours = (series[series.Count - 1].TakenAt", "From the first to the last snapshot.", "3 hours"),
        ("var types = series.SelectMany", "Every type in any snapshot.", "Byte[] String LineCacheEntry TagChangedHandler"),
        ("var bytes = series.Select(s => BytesOf(s, type)).ToList()", "Byte[]: one value per snapshot.", "9800 9900 9700 9850 kB"),
        ("var alwaysGrows = steps.All(grew => grew)", "Down from 9900 to 9700: not always growing. Big, but not a leak.", "false"),
        ("var steps = bytes.Zip(bytes.Skip(1)", "TagChangedHandler: each snapshot against the next.", "2100 4300 6400 8600"),
        ("var alwaysGrows = steps.All(grew => grew)", "Up, up, up.", "true"),
        ("suspects.Add(new LeakSuspect", "6.5 MB in 3 hours.", "+2.2 MB per hour"),
    ]
    why = [
        "`Zip` with the same list shifted by one pairs each value with the next, so 'grew every time' is one line.",
        "Strict growth across several snapshots is what separates a leak from a cache that is merely full at the moment.",
        "A type missing from a snapshot counts as 0 there, so a type that appears and then grows is found too.",
        "The minimum filters noise: a few kilobytes of growth over an hour is not worth an investigation.",
    ]


class S35E5(Sol):
    title = "35 · Solution 5 · ChangeHunt.FirstBad"
    goal = "Traced with 64 commits; the first bad one is 41"
    module, anchor = "35", "public static int FirstBad"
    steps = [
        ((4, 5), "Commit 0 is known good, commit 63 known bad.", "good 0, bad 63"),
        ("var middle = good + (bad - good) / 2", "Test the middle of what is still in doubt.", "middle 31"),
        ("else good = middle", "31 is fine: everything before it is fine too.", "good 31, bad 63"),
        ("var middle = good + (bad - good) / 2", "", "middle 47"),
        ("if (isBad(versions[middle])) bad = middle", "47 hangs: the first bad one is 47 or earlier.", "good 31, bad 47"),
        ("while (bad - good > 1)", "39 good, 43 bad, 41 bad, 40 good...", "good 40, bad 41"),
        ("return bad", "Neighbours: 41 is the first bad commit. 6 tests.", "41"),
    ]
    why = [
        "The two indexes always point at a known good and a known bad version, and each test halves the distance. That is why 64 versions take 6 tests and 1,000 take 10.",
        "`good + (bad - good) / 2` instead of `(good + bad) / 2` cannot overflow for very large lists. Here it never would; it is the habit that matters.",
        "The ends are never tested: the caller already knows them, and in a plant each test can mean deploying to a test rig.",
        "It assumes that once bad, every later version is bad. A flaky problem breaks that; then each test needs several runs.",
    ]


class S35E6a(Sol):
    title = "35 · Solution 6a · IncidentTimeline.Build"
    goal = "Traced with LINE-PC-4, whose clock is 11 seconds behind"
    module, anchor = "35", "public static IReadOnlyList<TimelineEntry> Build"
    steps = [
        (".Where(l => correlationId == null", "No id given: every line. With an id: only that order's lines.", "6 lines"),
        (".Select(l => new TimelineEntry(Corrected(l, clockAhead)", "LINE-PC-4 wrote 02:00:09. It is 11 s behind, so ahead by -11 s.", "02:00:09 - (-11 s)"),
        (".Select(l => new TimelineEntry(Corrected(l, clockAhead)", "Corrected: 02:00:20. MES-01 has no correction.", "02:00:20"),
        (".OrderBy(e => e.At)", "Sort by the corrected time. Equal times keep their log order.", "created, locks, requested, alert"),
        (".ToList()", "One timeline, true to the reference clock.", "6 entries"),
    ]
    why = [
        "Subtracting 'how far ahead' works for both directions: a clock 5 s ahead loses 5 s, a clock 11 s behind gains 11 s.",
        "The offsets come from evidence: an NTP log, or one event both servers logged (a request sent and received). Module 31 shows how far apart clocks drift.",
        "`OrderBy` is stable, so two lines from the same server at the same millisecond stay in the order that server wrote them.",
        "`Render` (next in the file) prints each entry relative to the first one: 'T+00:13:47.000' is easier to reason about than three timestamps.",
    ]


class S35E6b(Sol):
    title = "35 · Solution 6b · IncidentTimeline.Render"
    goal = "Traced with the corrected timeline of the 02:14 hang"
    module, anchor = "35", "public static IReadOnlyList<string> Render"
    steps = [
        ("if (timeline.Count == 0)", "An empty timeline renders nothing.", "6 entries"),
        ("const string Elapsed", "Hours, minutes, seconds, milliseconds.", "hh:mm:ss.fff"),
        ("var start = timeline[0].At", "Everything is measured from the first event.", "02:00:14"),
        (".Select(e => \"T+\" + (e.At - start).ToString(Elapsed)", "The alert: 13 minutes 47 seconds after the order was created.", "T+00:13:47.000 [MES-01] queue length alert fired"),
        (".ToList()", "Ready to paste into the review.", "6 lines"),
    ]
    why = [
        "Relative times make the story readable: how long after the trigger did the alert fire, how long until service was restored.",
        "Milliseconds matter when the question is which of two threads went first.",
        "The server name in brackets keeps the source of every line visible, so nobody has to trust the merge blindly.",
    ]

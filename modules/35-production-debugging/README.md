# 35 · Production debugging: when it breaks anyway

**Level:** advanced · **Time:** 4–5 hours · **Prerequisites:** 12, 15, 16, 31 (29 and 33 help)

> **Who this is for:** you run software that a plant depends on, and one night it stops. You cannot
> attach a debugger to the production server, you cannot reproduce it on your PC, and the shift
> supervisor wants it running again in ten minutes. This module is about what experienced people do
> in that moment and afterwards: collect evidence before it disappears, read hangs, leaks and slow
> requests from that evidence, find what changed, and write it up so it does not happen again.

<!-- real-world:start -->
## Real-world example

**The situation.** Every few nights, around 02:00, the MES integration service stops sending orders
to the lines. The operators call, someone restarts the service, and it works again. It has been
restarted 31 times this year. Someone has added a scheduled task that restarts it every night at
01:30 "to be safe".

**What goes wrong.** Every restart throws away the only evidence: the threads that were stuck and
the memory that had grown. The dashboard shows average response times, which look fine. Fixes are
guesses ("more memory for the VM", "newer driver"), and each guess costs another week of waiting
for the next night it happens. The nightly restart hides a deadlock and a leak that will one day
strike in the middle of a shift.

**The solved pattern.** **Capture evidence first, then restore service, then explain it from the
evidence.** Take a memory dump before the restart (it takes seconds); alert on the symptom with
hysteresis so the right person is called once, early; look at percentiles, not averages; read the
dump as a wait graph to find deadlocks and the head blocker; compare heap snapshots over time to
find what only grows; ask "what changed?" and bisect; and write a blameless timeline. This is how
Google's SRE teams, Microsoft's Azure on-call engineers and every serious operations team work,
and none of it needs anything more exotic than the free .NET diagnostic tools.

**Interview version:** "Explain what a deadlock is."
**Job version:** at 02:14, with operators on the phone, collect a dump, restart, and by Friday show
the two locks taken in opposite order, the commit that introduced it, and the timeline.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

On your PC you find a bug with a debugger: you stop the program and look inside. In production you
cannot stop the program, and the problem often happens at 2 a.m. on a server you cannot log in to
during a shift. So production debugging is mostly about **evidence**: things the program leaves
behind that you can study later, calmly, on your own machine.

```mermaid
flowchart LR
    alert["1 · Notice<br/>an alert on the symptom"] --> capture["2 · Capture<br/>dump, counters, logs<br/>BEFORE the restart"]
    capture --> restore["3 · Restore<br/>restart, fail over, roll back"]
    restore --> explain["4 · Explain<br/>read the evidence,<br/>find what changed"]
    explain --> review["5 · Review<br/>timeline, cause, fix,<br/>what we change"]
```

The evidence comes in a few kinds, and each answers one question:

| Evidence | Answers | Tool (.NET / .NET Framework) |
|---|---|---|
| metrics over time | is it getting worse, and since when? | `dotnet-counters`, Performance Monitor |
| request timings | who is slow, and how slow? | your logs, Application Insights, OpenTelemetry |
| a memory dump | what is every thread doing right now? | `dotnet-dump`, ProcDump, Task Manager "Create dump file" |
| heap snapshots | what is using the memory, and what keeps growing? | `dotnet-gcdump`, PerfView, Visual Studio |
| a change log | what was different yesterday? | releases, config history, Windows Update log |
| logs from all servers | what happened, in which order? | your logs, with correlation ids (module 29) |

### Key terms

| Term | Meaning |
|---|---|
| **incident** | a time when the system does not do its job for the people who depend on it |
| **dump** | a file with the whole memory of a running process, threads and all; taking one pauses it for seconds |
| **hang** | the program is running but makes no progress, usually because threads wait for each other |
| **deadlock** | threads waiting for each other in a circle; none can ever continue |
| **head blocker** | the one thread (or query) at the front of a queue of waiting ones |
| **leak** | memory that is kept although nothing needs it any more, so it only grows |
| **percentile (p50, p99)** | the value below which 50 % (or 99 %) of the measurements fall |
| **hysteresis** | different limits to switch on and off, so a value near the limit does not flap |
| **bisect** | finding the first bad version by testing the middle of the range, again and again |
| **postmortem / incident review** | the written account afterwards: timeline, cause, what changes. Blameless: about the system, not a person |
<!-- plain-words:end -->

> **On .NET Framework:** the `dotnet-*` tools only work with .NET Core 3.0 and later. For Framework
> services use **ProcDump** (`procdump -ma <pid>` for a full dump, `procdump -ma -h <pid>` to wait
> for a hang), **PerfView** for heap snapshots and CPU traces, and **WinDbg with SOS** or Visual
> Studio (open the `.dmp` file, "Debug with Managed Only", then the Parallel Stacks window) to read
> dumps. Performance Monitor has the ".NET CLR Memory" and ".NET CLR LocksAndThreads" counters.
> Everything in the exercises works the same on both.

## What you need

- Modules 12 (logging), 15 (performance), 16 (concurrency and locks) and 31 (clocks).
- Helpful: 29 (Windows services, health checks, correlation ids) and 33 (releases you can undo).
- No tools need installing for the exercises: the dump, the snapshots and the logs are small
  samples in `Support/`. The README shows the real commands.

## The short version, for experienced developers

- Evidence before restore, unless people are in danger. `dotnet-dump collect -p <pid>` (or
  `procdump -ma`) takes seconds. Make it the first line of the runbook, and make it possible:
  the on-call person needs the tool and the rights on the server before the night it is needed.
- Alert on symptoms users feel (queue length, p99, error rate), with a duration and hysteresis.
  An alert that flaps is an alert nobody reads.
- Percentiles, broken down by a dimension (line, endpoint, server). Averages hide the slow tail.
- Hangs: in the dump, `clrstack -all`, `syncblk` (or Parallel Stacks in Visual Studio). Build the
  wait graph; a cycle is a deadlock, a chain ends at the head blocker.
- Leaks: two or more heap snapshots, compare by type, look for what grows monotonically, then
  `gcroot` to see who keeps it alive (often an event subscription or a static cache).
- Bisect what changed: releases, config, OS updates, firmware, data volume.
- Write the timeline from logs with corrected clocks; the review is blameless and ends in actions.

| You know (TypeScript / web) | Here |
|---|---|
| Chrome DevTools heap snapshots, "comparison" view | heap snapshots and leak suspects |
| `node --inspect`, `kill -USR1`, `llnode` core dumps | `dotnet-dump`, ProcDump, WinDbg |
| Grafana / Prometheus alert rules with `for: 5m` | the alert rule with a duration and hysteresis |
| p95/p99 panels in Datadog or New Relic | percentiles broken down by line |
| `git bisect` | bisecting versions or changes |
| a Sentry or PagerDuty incident with a timeline | the incident timeline |

## Step 1 · Notice it, once, early

An alert should call a person when something users feel is wrong, and only then. Two settings
make the difference between an alert people trust and one they mute:

- **A duration.** Above the limit for 3 minutes in a row, not one sample. A single spike at a shift
  change is normal.
- **Hysteresis.** Fire above 80, clear below 40. A value hovering around 80 otherwise fires and
  clears every minute. Controls engineers know this as the dead band of a level switch; it is the
  same idea.

Alert on the **symptom** (orders waiting, p99 too slow, errors), not on a cause you guessed
(CPU high). Causes change; the symptom is what matters to the line.

## Step 2 · Look at the slow ones, not the average

```text
average 142 ms                 "fine"
p50      29 ms                 half the requests are faster than this
p99    8354 ms                 one in a hundred waits more than 8 seconds
L4: p99 9705 ms, the others 44 ms
```

The average mixes 2,000 quick requests and 25 very slow ones into a number nobody experiences.
Percentiles show the tail, and breaking them down by line, endpoint or server shows where the tail
lives. Here: only line 4, which was added to the configuration on Wednesday.

## Step 3 · Read the hang from the dump

A dump shows every thread's stack and every lock. Draw an arrow from each waiting thread to the
thread holding the lock it wants:

```mermaid
flowchart LR
    T9["T9 HTTP request"] -->|"waits for OrderQueue"| T1["T1 order poller<br/>holds OrderQueue"]
    T12["T12 HTTP request"] -->|"waits for LineCache"| T5["T5 line sync<br/>holds LineCache"]
    T1 -->|"waits for LineCache"| T5
    T5 -->|"waits for OrderQueue"| T1
```

A **circle** is a deadlock: two locks taken in opposite orders (module 16). It will never resolve
itself, and a restart only waits for the timing to line up again. If the arrows end at a thread
that is **not** waiting for a lock, that thread is the **head blocker**: often it is stuck in a
database call or a network call without a timeout (modules 13 and 24).

```text
dotnet-dump analyze service.dmp
> clrstack -all          every thread's stack
> syncblk                which thread holds which Monitor (lock) and who waits
> dumpasync              async "stacks" for awaited tasks
```

## Step 4 · Find what only grows

One heap snapshot shows what is **big**, which is usually fine (buffers, caches). A **series** shows
what **keeps growing**, which is the leak:

| Type | 08:00 | 09:00 | 10:00 | 11:00 | |
|---|---|---|---|---|---|
| `System.Byte[]` | 9,800 kB | 9,900 kB | 9,700 kB | 9,850 kB | big and steady: fine |
| `LineCacheEntry` | 120 kB | 180 kB | 175 kB | 240 kB | goes up and down: a cache |
| `TagChangedHandler` | 2,100 kB | 4,300 kB | 6,400 kB | 8,600 kB | **only grows** |

Then ask the dump who keeps the suspect alive (`gcroot <address>`). In .NET the classic answer is an
event: `plc.TagChanged += handler` on every reconnect, and never `-=`. The publisher holds every
handler, and every object the handlers reference, forever.

## Step 5 · What changed?

Most incidents start with a change. List everything between the last time it worked and the first
time it failed: releases, configuration, Windows updates, firmware, new lines, more data. If one
release contains many commits, **bisect**: test the middle one on a test rig, then the middle of the
half that is still in doubt. 64 commits take 6 tests; 1,000 take 10.

## Step 6 · Write the timeline, then the review

Logs from several servers only tell a story when their clocks agree. A line PC that lost its time
sync by 11 seconds makes the line ask for an order before the MES created it (module 31). Correct
each server's clock, merge, and the timeline becomes something a review can trust:

```text
T+00:00:00.000 [MES-01] order 8812 created
T+00:00:01.000 [MES-01] T5 line sync takes LineCache, then OrderQueue
T+00:00:01.000 [MES-01] T1 order poller takes OrderQueue, then LineCache
T+00:00:06.000 [LINE-PC-4] order 8812 requested by line 4
T+00:13:47.000 [MES-01] queue length alert fired
T+00:24:46.000 [MES-01] dump collected, service restarted
```

A good review is **blameless**: it describes what the system allowed to happen, not who made a
mistake, because people who are blamed stop telling you what they saw. It ends with actions that
have an owner and a date: one lock order everywhere, a timeout on the database call, the leak fixed,
and "collect a dump first" added to the runbook.

## How large companies handle it

| Practice | What it means | Where it comes from |
|---|---|---|
| Mitigate first, keep the evidence | restore service, but capture state before you do | Google SRE book, Azure incident management |
| Symptom-based alerting | page on what users feel, with durations | Google SRE "My Philosophy on Alerting", Prometheus `for:` |
| Percentiles and SLOs | targets like "p99 under 500 ms for 99.9 % of minutes" | Google SRE, every large cloud |
| Dumps on demand and on crash | automatic dump on hang or crash | Windows Error Reporting, ProcDump, `DOTNET_DbgEnableMiniDump` |
| Change management | "what changed?" is answerable in one query | ITIL change records, deployment markers on dashboards |
| Bisecting | halve the suspects each time | `git bisect`, Chromium's regression finders |
| Blameless postmortems | written timeline, causes, actions, shared widely | Google, Etsy, John Allspaw; aviation's incident reporting |

## Run it

```bash
make examples M=35     # Windows: .\course examples 35    the tour in Examples/IncidentTour.cs
make test M=35         # Windows: .\course test 35        your exercises
make solutions M=35    # Windows: .\course solutions 35   the reference solutions
```

Read `Examples/IncidentTour.cs` first. It follows one incident in six steps: the alert, the
percentiles, the deadlock in the dump, the leak, the change hunt and the timeline.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3, and on Windows every test runs on .NET
Framework 4.8 and on .NET 10.

| # | You build | So that |
|---|---|---|
| 1 | an alert rule with a duration and hysteresis | the right person is called once, early, and not for every spike |
| 2 | percentiles and a breakdown | the slow requests, and where they come from, are visible |
| 3 | a wait graph | a hang in a dump is read as a deadlock or a head blocker |
| 4 | a leak finder | the type that only grows stands out from the ones that are merely big |
| 5 | the change hunt and a bisect | "what changed?" has an answer, found in as few tests as possible |
| 6 | the incident timeline | logs from servers with different clocks tell one true story |

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · Call once, early: `AlertRule`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Decide, sample by sample, when an alert fires and clears. File: `Exercises/AlertRule.cs`. The
constructor is written; you write `Observe`.

**New ideas you will use**

- Two counters that each count "in a row" and reset to 0 otherwise.
- `double.NaN` for a missing sample: every comparison with NaN is false.
- `AlertChange` (in `Support/`): `None`, `Fired`, `Cleared`.

**A plan in plain words**

1. Above `fireAbove`: one more above in a row, else 0. Below `clearBelow`: one more below in a row, else 0.
2. Not firing and enough above in a row: fire, `Fired`.
3. Firing and enough below in a row: clear, `Cleared`.
4. Otherwise `None`.

<details>
<summary>Hint 1</summary>

```csharp
_aboveInARow = value > _fireAbove ? _aboveInARow + 1 : 0;
```

NaN is not greater than anything, so a missing sample resets the count without any extra code.

</details>

**Common mistakes**

- One limit for both directions. A value at 80 then fires and clears every minute.
- Returning `Fired` on every sample while it is firing. A page is sent for each.
- Clearing on missing data. A collector that stopped is not a problem that went away.

**Check it:** `make test M=35 EX=1` &nbsp;·&nbsp; Windows: `.\course test 35 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Look at the slow ones: `LatencyStats`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Compute percentiles and break requests down by a key. File: `Exercises/LatencyStats.cs`. You write
`Percentile` and `By`.

**New ideas you will use**

- The nearest-rank percentile: sort, take the value at position `ceiling(p / 100 × count)`, counting from 1.
- LINQ `GroupBy`, `OrderByDescending` and `ThenBy` (module 03).
- `Func<RequestRecord, string>` to choose what to group by.

**A plan in plain words**

`Percentile`: sort a copy; refuse no values and p outside (0, 100]; rank = ceiling; return
`sorted[rank - 1]`.

`By`: group by the key; for each group, count, p50, p99; sort by p99 descending, then key.

<details>
<summary>Hint 1</summary>

```csharp
var rank = (int)Math.Ceiling(p / 100 * sorted.Count);
return sorted[rank - 1];
```

</details>

**Common mistakes**

- `values.Sort()` on the caller's list. A function that reads statistics should not reorder someone's data.
- Averaging percentiles of different servers. The p99 of the plant is not the mean of the servers' p99s; compute it from all requests.
- Only looking at one number. The breakdown is what points at line 4.

**Check it:** `make test M=35 EX=2` &nbsp;·&nbsp; Windows: `.\course test 35 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · Read a hang: `WaitGraph`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Find a deadlock in a thread dump, and the head blocker of any waiting thread. File:
`Exercises/WaitGraph.cs`. `HolderOf` is written; you write `FindDeadlock` and `HeadBlocker`.

**New ideas you will use**

- A graph without a graph library: each waiting thread has exactly one arrow, to the holder of its lock.
- Following arrows with a `while` loop, and remembering where you have been (`List` or `HashSet`) to detect a circle.
- `ThreadState` (in `Support/`): `Thread`, `Holds`, `WaitsFor`, `Doing`.

**A plan in plain words**

`FindDeadlock`: from each thread, follow the arrows, keeping the path. You reach a thread that is
not waiting: no cycle from here. You reach a thread already on the path: the part of the path from
there is the cycle. Rotate it to start at the smallest name, and describe each thread.

`HeadBlocker`: follow the arrows from the named thread until a thread is not waiting (return it),
a lock has no holder (say so), or you come back to a thread already passed ("deadlock").

<details>
<summary>Hint 1</summary>

```csharp
while (current != null && current.WaitsFor != null && !path.Contains(current))
{
    path.Add(current);
    current = HolderOf(threads, current.WaitsFor);
}
```

</details>

<details>
<summary>Hint 2</summary>

The thread "holds" the lock the previous thread in the cycle waits for. With the cycle in a list,
the previous one is at `(i + count - 1) % count`.

</details>

**Common mistakes**

- Reporting every waiting thread as part of the deadlock. T9 and T12 are victims, not causes.
- A loop without the "already passed" check. On a deadlock it never ends, which is fitting but not useful.
- Fixing a deadlock with a timeout on the lock. It turns a hang into random failures; the fix is one lock order everywhere.

**Check it:** `make test M=35 EX=3` &nbsp;·&nbsp; Windows: `.\course test 35 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · Find what only grows: `LeakFinder`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Find the types that grow in every snapshot of a series. File: `Exercises/LeakFinder.cs`. You write
`Suspects`.

**New ideas you will use**

- `HeapSnapshot` (in `Support/`): `TakenAt` and `BytesByType`.
- LINQ `Zip` to pair each snapshot with the next: `bytes.Zip(bytes.Skip(1), (before, after) => after > before)`.
- `TryGetValue` with a default of 0 for a type missing from a snapshot.

**A plan in plain words**

1. Sort by time; refuse fewer than 2 snapshots or no time between them.
2. For every type in any snapshot: its bytes in each snapshot (0 when missing).
3. Keep it if it grew every time and by at least the minimum in total.
4. Bytes per hour; sort fastest first.

<details>
<summary>Hint 1</summary>

```csharp
var bytes = series.Select(s => BytesOf(s, type)).ToList();
var steps = bytes.Zip(bytes.Skip(1), (before, after) => after > before);
var alwaysGrows = steps.All(grew => grew);
```

</details>

**Common mistakes**

- Looking only at the biggest type. Buffers are big by design.
- Comparing two snapshots only. A cache that happened to be fuller at 11:00 looks like a leak.
- Snapshots minutes apart, or right after start-up. Take them over hours, under normal load.

**Check it:** `make test M=35 EX=4` &nbsp;·&nbsp; Windows: `.\course test 35 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · What changed, and which change: `ChangeHunt`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

List the changes in the window, then find the first bad version by bisecting. File:
`Exercises/ChangeHunt.cs`. You write `Between` and `FirstBad`.

**New ideas you will use**

- A time window with one open and one closed end: `lastGood < At <= firstBad`.
- Binary search: two indexes, one known good and one known bad, moving towards each other.
- A generic method, `FirstBad<T>`: versions can be commit ids, release numbers or config files.

**A plan in plain words**

`Between`: refuse a window the wrong way round; filter; sort oldest first.

`FirstBad`: good = 0, bad = last. While they are more than 1 apart: test the middle; bad there
means bad = middle, else good = middle. Return bad.

<details>
<summary>Hint 1</summary>

```csharp
var middle = good + (bad - good) / 2;
if (isBad(versions[middle])) bad = middle;
else good = middle;
```

</details>

**Common mistakes**

- Testing versions one by one from the start. 371 test runs instead of 10, each a deploy to the test rig.
- Testing the ends again. They are known; each test is expensive.
- Only looking at your own releases. Windows updates, firmware and configuration are changes too.

**Check it:** `make test M=35 EX=5` &nbsp;·&nbsp; Windows: `.\course test 35 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · One true story from many logs: `IncidentTimeline`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Merge logs from servers with different clocks into one timeline, and render it for the review.
File: `Exercises/IncidentTimeline.cs`. You write `Build` and `Render`.

**New ideas you will use**

- Correcting a clock: if a server is 8 seconds behind (`-8 s` ahead), its true time is `ServerTime - (-8 s)`. `Corrected` (written for you) does that for one line.
- `OrderBy` is a stable sort: equal keys keep their order.
- `TimeSpan.ToString(@"hh\:mm\:ss\.fff")`.

**A plan in plain words**

`Build`: filter by correlation id if one is given; make an entry with each line's corrected time;
sort by that time.

`Render`: for each entry, the time since the first entry, the server in brackets, the text.

<details>
<summary>Hint 1</summary>

```csharp
"T+" + (e.At - start).ToString(@"hh\:mm\:ss\.fff") + " [" + e.Server + "] " + e.Text
```

</details>

**Common mistakes**

- Sorting by the servers' own times. The line then "receives" orders before they were sent, and the review chases a bug that does not exist.
- Adding the offset instead of subtracting it. Check with one example by hand.
- Writing the timeline from memory. It is always wrong in the details that matter.

**Check it:** `make test M=35 EX=6` &nbsp;·&nbsp; Windows: `.\course test 35 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

## Things a senior would point out

- **Write the runbook before the incident.** "Collect a dump: run this command, it is safe, it
  takes 10 seconds" is something a night-shift technician can do, if the tool is installed and the
  command is on paper.
- **A scheduled restart is an unfixed bug with a timer.** Remove it once the cause is fixed.
- **Every alert needs an action.** If the answer to an alert is "ignore it", delete the alert.
- **Keep dumps safe.** A dump contains everything in memory: connection strings, tokens, customer
  data. Store it like a secret and delete it after the review.
- **Put deployment markers on your dashboards.** A vertical line at every release answers "what
  changed?" before anyone asks.
- **Measure what users feel.** The plant does not care about CPU. It cares whether line 4 gets its
  next order.
- **Share the review.** The value of a postmortem is in the next team that does not repeat it.

**Where next:** modules 36 to 38 go deep into SQL Server, where many incidents start: query plans,
blocking and deadlocks in the database. And look at module 30's `DeviceOwner` and `Supervisor`
exercises again: the deadlock in this module is exactly what one owner per resource prevents.

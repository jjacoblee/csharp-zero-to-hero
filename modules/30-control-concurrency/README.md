# 30 · Concurrency in control software

**Level:** expert · **Time:** 6–7 hours · **Prerequisites:** 04, 16, 22 (14, 28 and 29 help)

> **Who this is for:** your program talks to machines, and many things happen in it at once: a
> poller reads the PLC every 100 ms, an operator presses "write setpoint", a recipe is downloaded,
> fifty screens show the values, a sender forwards data to the MES. Module 16 gave you the tools
> (locks, atomics, channels). This module is about how experienced teams **arrange** a program so
> that it rarely needs them, and about the parts that are special to control software: timing
> loops, the screen's UI thread, many loops that must stop together, and what Windows can and
> cannot promise about time.

<!-- real-world:start -->
## Real-world example

**The situation.** A collector service talks Modbus TCP to a press. The poller, the HMI's "write
setpoint" button and the recipe download all use the same connection object. Twice a week a
response is read by the wrong caller: the poller gets the recipe's acknowledgement as a pressure,
and a setpoint lands in the wrong register. The log shows nothing unusual.

**What goes wrong.** Three threads call one connection that can only do one thing at a time.
Each call is "send a request, read the answer", and two of them interleave on the wire. Somebody
adds a `lock`, the mix-ups stop, and a month later the HMI freezes for 4 seconds whenever the
press is slow to answer, because the screen's thread now waits in that lock.

**The solved pattern.** **One owner per resource, messages in, snapshots out.** One loop owns the
connection; everybody else sends it a request and awaits the answer. The owner publishes the
values as a frozen snapshot that any number of screens can read without a lock. It is the
actor model (Erlang, Akka.NET, Microsoft Orleans), the "single writer" rule from high-speed
trading systems, and the reason Node.js and Redis run your code on one thread. Exercises 1, 2
and 5 build it; 3, 4, 6 and 7 add the timing, ordering, locking and shutdown around it.

**Interview version:** "Implement a thread-safe bounded blocking queue using condition variables."
**Job version:** use the queue that ships with .NET, give each device exactly one owner, and
decide what happens when the queue is full and when the device does not answer.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

A PLC runs one loop, the **scan**: read all inputs, run the logic, write all outputs, repeat,
every few milliseconds. Nothing else runs in between, so two parts of the program can never
change the same value at the same moment. That single loop is why ladder logic has no race
conditions.

A PC program is different. It has many **threads**, and they really do run at the same time on
different processor cores. Most bugs in plant software that "happen once a week" come from two
threads touching the same thing: the same connection, the same counter, the same list.

The good news: the PLC's discipline can be brought back, on purpose.

```mermaid
flowchart LR
    poll["poller<br/>every 100 ms"] -->|request| q[["queue"]]
    hmi["HMI button<br/>write setpoint"] -->|request| q
    rec["recipe download"] -->|request| q
    q --> own["device owner<br/>ONE loop, one request at a time"]
    own <-->|Modbus TCP| plc[("press PLC")]
    own -->|"publishes a frozen snapshot"| snap["tag snapshot"]
    snap -->|"read any time, no lock"| scr["screens, reports, MES sender"]
```

Four ideas carry this module:

1. **One owner per resource.** A device connection, a serial port, a file: exactly one loop uses
   it. Others **ask** that loop, through a queue, and wait for the answer. Like a PLC scan, the
   owner does one thing at a time, so nothing can interleave.
2. **Snapshots for readers.** The owner does not let fifty screens read the values it is busy
   changing. After each scan it builds a new, frozen copy and swaps it in. A screen holding the old
   copy is unharmed; the next one it asks for is the new one.
3. **Time on a grid.** "Every 100 ms" means at 0, 100, 200, 300 ms, not "100 ms after the last
   scan finished", which drifts. A scan that runs too long is an **overrun**: count it, decide
   whether to skip or catch up, and never hide it.
4. **Everything can be stopped.** Many loops run in one service. One signal stops them all, a
   deadline limits how long that may take, and a loop that crashes is restarted after a pause
   by a **supervisor**.

And one rule above all of them: **the PC is not the safety system and not a hard real-time
controller.** Windows can be late by many milliseconds. Anything with a hard deadline (a motion
loop, an interlock, an emergency stop) stays in the PLC or the safety controller. The PC sets
targets, reads results, and reports.

### Key terms

| Term | Meaning |
|---|---|
| **thread** | one line of execution; a process has many, and they run at the same time on different cores |
| **thread pool** | a shared set of threads that .NET uses for tasks, timers and `await` continuations |
| **owner (actor)** | the one loop that is allowed to use a resource; everybody else sends it messages |
| **mailbox (queue, channel)** | where requests wait for the owner; many writers, one reader |
| **snapshot** | a frozen copy of values that nobody changes after it is built, so anyone can read it without a lock |
| **copy-on-write** | change data by building a changed copy and swapping one reference, never by editing in place |
| **compare-and-swap (CAS)** | "store the new value only if the old one is still there"; one indivisible step (`Interlocked.CompareExchange`) |
| **scan / period** | one round of a timing loop / the time between the starts of two rounds |
| **drift** | a loop that slowly falls behind because each round adds its own run time |
| **overrun** | a round that is still running when the next one is due |
| **jitter** | how much the start of a round varies from its planned time |
| **hard real time** | missing a deadline is a failure (a motion controller); needs a real-time OS or a PLC |
| **soft real time** | missing a deadline now and then is tolerated, if it is noticed (a PC that polls a PLC) |
| **UI thread** | the one thread that may change a WinForms or WPF window |
| **lock ordering** | everybody takes several locks in the same agreed order, so a deadlock circle cannot form |
| **supervisor** | code that starts loops, restarts one that crashes, and stops them all |
<!-- plain-words:end -->

> **On .NET Framework:** everything in this module runs on Framework 4.8. Threads, `Monitor`,
> `Interlocked`, `Volatile`, `SemaphoreSlim`, `ConcurrentQueue`, `TaskCompletionSource` and
> `GCSettings` are the same. Two things are NuGet packages on Framework and built in on modern
> .NET: `System.Threading.Channels` (the async queue of exercise 1; `Support/Mailbox` is a
> twenty-line version of it so that no package is needed) and `Microsoft.Bcl.TimeProvider` (a
> testable clock; `Support/IMonotonicClock` does the same job here). `PeriodicTimer`,
> `Parallel.ForEachAsync` and `System.Threading.Lock` do not exist on Framework; lock on a
> private `object`. In WinForms you reach the UI thread with `Control.BeginInvoke`, in WPF with
> `Dispatcher.BeginInvoke`; both are a `SynchronizationContext` underneath, which is what
> exercise 5 uses.

## What you need

- Modules 04 (async, cancellation), 16 (locks, atomics, channels) and 22 (C# 7.3).
- Helpful: 14 (background services), 28 (devices, store-and-forward) and 29 (the service that
  hosts these loops).
- No PLC and no Windows. Every device, clock and UI thread in the exercises is a fake in
  `Support/`, and every test has a time limit, so an unfinished exercise is red, never stuck.

## The short version, for experienced developers

- Prefer ownership to locking. One loop per device connection, a queue in front of it,
  `TaskCompletionSource` for the reply. A lock around a socket serializes callers too, but it
  also makes every caller, including the UI, wait for the slowest device.
- Readers get immutable snapshots, published with `Volatile.Write`. Several writers use a
  compare-and-swap loop. No reader ever takes a lock.
- Timing loops compute the next due time from a fixed start (`start + n * period`) with a
  monotonic clock (`Stopwatch`), never `DateTime.Now` and never a fixed `Delay(period)` after the
  work. Count overruns and choose skip or catch-up explicitly.
- `System.Threading.Timer` callbacks overlap when one runs long. A loop that awaits its own work
  cannot.
- Keep order per key, not globally: per line, per device, per order. Different keys run in
  parallel.
- Never touch a control from a worker thread. Coalesce updates and post at most one repaint at a
  time to the UI thread.
- Lock several things in a global order, with a timeout. A timeout that fires is an alarm, not a
  retry loop.
- One `CancellationTokenSource` stops every loop; a deadline bounds the stop; a supervisor
  restarts crashed loops with backoff and names the ones that ignore the token.
- Soft real time on Windows: measure jitter, give long-lived loops their own thread, avoid
  allocations in the loop, consider `GCLatencyMode.SustainedLowLatency`. Hard real time belongs
  to the PLC.

| You know (TypeScript / Node) | Here |
|---|---|
| Node runs your JavaScript on one thread; the event loop | the owner loop of exercise 1, on purpose, for one resource |
| `worker_threads`, `SharedArrayBuffer`, `Atomics` | real threads that share memory; `Interlocked`, `Volatile` |
| `Object.freeze`, immutable state in Redux | `TagSnapshot`, copy-on-write, `ImmutableDictionary` |
| a promise you resolve later (`new Promise(r => ...)`) | `TaskCompletionSource<T>` |
| `setInterval` (drifts, can overlap async work) | the scan loop of exercise 3 |
| React batching state updates into one render | the coalescing screen updater of exercise 5 |
| pm2 restarting a crashed process | the supervisor of exercise 7, for loops inside one process |

## One owner per device

A device connection is a resource that can do one thing at a time. There are three ways to
share it, and only one ages well:

| Approach | What happens | Verdict |
|---|---|---|
| Everybody calls it directly | requests interleave on the wire; answers go to the wrong caller | a bug that shows up under load |
| A `lock` around every call | correct, but every caller, including the UI thread, waits while the device is slow; a device that hangs freezes everything that touches it | works, then hurts |
| One owner and a queue | callers post a request and await a reply; only the owner waits for the device; the queue is where you see and limit the backlog | the pattern |

```csharp
// The caller: post, then await. It never touches the device.
var answer = new TaskCompletionSource<ushort>(TaskCreationOptions.RunContinuationsAsynchronously);
mailbox.Post(new Request { Action = (device, cancel) => device.ReadAsync(40001, cancel), Answer = answer });
ushort pressure = await answer.Task;

// The owner: one loop, one request at a time.
while (true)
{
    var request = await mailbox.TakeAsync(stop);
    try   { request.Answer.TrySetResult(await request.Action(device, stop)); }
    catch (Exception error) { request.Answer.TrySetException(error); }   // only THIS caller fails
}
```

`RunContinuationsAsynchronously` matters. Without it, `TrySetResult` runs the caller's code
right there, on the owner's thread, and a slow caller would hold up the device for everyone.

On modern .NET the mailbox is `Channel.CreateBounded<Request>(capacity)`. A **bounded** queue
is the honest version: when the device falls behind, the queue fills up and the callers notice
(they wait, or you drop the oldest telemetry), instead of memory growing until the service dies.

## Snapshots: many readers, no locks

The owner knows the current values. Fifty screens, a report and an MES sender want to read
them. If they read the owner's own dictionary while it is being changed, they can see half a
scan: the pressure from 10:00:00.100 and the temperature from 10:00:00.200. Worse, a
`Dictionary` changed while another thread reads it can throw or loop.

Copy-on-write fixes it without a single lock on the reading side:

```csharp
private TagSnapshot _current = TagSnapshot.Empty;

public TagSnapshot Current => Volatile.Read(ref _current);       // readers: one read, no lock

public void Publish(long scan, IDictionary<string, double> values)
{
    Volatile.Write(ref _current, new TagSnapshot(scan, values)); // writer: build, then swap
}
```

The swap is one reference: a reader gets the old snapshot or the new one, never a mixture.
`Volatile` makes sure that a reader on another core sees the newest reference and not one its
core remembered.

When several threads change single tags (the HMI and a recipe loader), "read, change, write"
is a race again. The fix is **compare-and-swap**: build the changed copy, and store it only if
nobody else stored a snapshot in the meantime; otherwise try again from theirs.

```csharp
while (true)
{
    var before = Volatile.Read(ref _current);
    var after = before.With(tag, value);
    if (Interlocked.CompareExchange(ref _current, after, before) == before) return;   // we won
}
```

`ImmutableDictionary` and `FrozenDictionary` (.NET 8+) are the library versions of a snapshot.

## Timing loops, and what Windows can promise

```mermaid
gantt
    title Period 100 ms. Scan 1 takes 250 ms.
    dateFormat x
    axisFormat %L ms
    section Skip
    scan 0              :s0, 0, 30ms
    scan 1 (overrun)    :crit, s1, 100, 250ms
    scan 4 (on the grid):s4, 400, 30ms
    scan 5              :s5, 500, 30ms
    section Catch up
    scan 0              :c0, 0, 30ms
    scan 1 (overrun)    :crit, c1, 100, 250ms
    scan 2 (late)       :c2, 350, 30ms
    scan 3 (late)       :c3, 380, 30ms
    scan 4 (late)       :c4, 410, 30ms
    scan 5 (on the grid):c5, 500, 30ms
```

Three rules for a loop that runs "every 100 ms":

1. **Plan on a grid.** Scan *n* is due at `start + n × 100 ms`. After a scan, wait until the next
   due time, not 100 ms. Otherwise each scan's own run time is added, and after an hour the loop
   is minutes behind (**drift**).
2. **Use a clock that only goes forward.** `Stopwatch` (and `Environment.TickCount64`) count
   from an arbitrary start and are never adjusted. `DateTime.Now` jumps when the clock is
   synchronized and at daylight-saving changes (module 31).
3. **Overruns are information.** Count them. **Skip** keeps the grid and drops the missed scans,
   like a PLC that reports a cycle-time overrun. **Catch up** runs the missed scans back to back,
   which is right when every scan must happen (a totalizer), and dangerous when the scans are
   slow (it never catches up).

`System.Threading.Timer` breaks rule 1 differently: it fires on time whether or not the last
callback has finished, so two scans can run at once (module 29, exercise 1 shows it).

**Soft real time on Windows, honestly.** Windows is not a real-time operating system. The
default timer tick on many PCs is about 15.6 ms, so `Task.Delay(10)` often waits about 15. A
garbage collection can pause all threads for a moment, and an antivirus scan or a Windows update
can delay your thread for longer. `Examples/ControlThreadsTour.cs` measures your machine. What
you can do:

| Measure | What it buys |
|---|---|
| Measure jitter with `Stopwatch` and log the worst case per hour | you know instead of guessing |
| Plan on a grid, count overruns | a late scan is visible, not hidden |
| Give a long-running loop its own thread (`new Thread`, or `TaskCreationOptions.LongRunning`) | it does not wait behind other work on the thread pool |
| `ThreadPriority.AboveNormal` for that thread | a little ahead of the crowd; `Highest` can starve Windows itself |
| No allocations inside the loop (module 15) | fewer garbage collections |
| `GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency` | fewer long, blocking collections, for more memory |

What you cannot do is guarantee a deadline. Vendors that need hard deadlines on PC hardware
(Beckhoff TwinCAT is the one most controls engineers know) run a separate real-time kernel
beside Windows. In a .NET service, the honest design is **supervisory**: the PLC runs the fast,
hard loop; the PC sets targets, reads results and reports, and its timing loop tolerates being
late now and then.

## The UI thread

WinForms and WPF windows belong to one thread. Changing a label from another thread either
throws ("Cross-thread operation not valid") or, worse, works most of the time. The way onto
the UI thread is `Control.BeginInvoke` (WinForms), `Dispatcher.BeginInvoke` (WPF), or the
`SynchronizationContext` captured on the UI thread, which both of those are.

The second problem is volume. A poller that changes 200 tags ten times a second, posting one
repaint per change, sends 2,000 posts a second to a thread that can draw maybe 60 frames. The
screen freezes. The fix is **coalescing**: remember the latest value of each tag and keep at
most one repaint waiting. Exercise 5 builds it; a real HMI adds a small timer so it repaints at
most every 100 ms or so.

## Many loops: one stop, a deadline, a supervisor

A collector service runs one owner loop per device, a scan loop, a store-and-forward sender
(module 28) and a health reporter. Three rules keep that manageable:

- **One stop signal.** One `CancellationTokenSource` whose token every loop receives. Stopping is
  cancelling it once.
- **A deadline.** Windows will not wait for ever (module 29). Wait for all loops together, with a
  limit, and log by name the ones that did not stop: that log line is how you find the library
  call that ignores its token.
- **A supervisor.** A loop that crashes (a socket closed, a device rebooted) is restarted, after
  1 s, then 2 s, 4 s, up to a maximum (module 24). One crashing loop must not take the others
  down, and must not restart a thousand times a second.

## How large companies handle it

| Pattern | What it means | Where it comes from |
|---|---|---|
| Single owner | one loop owns a resource; others send it messages | the actor model (Erlang, Akka.NET, Orleans); LMAX's single-writer principle; Node.js and Redis |
| Partition by key | work for one key stays in order; different keys run in parallel | Kafka partitions, per-customer queues, one owner per device |
| Immutable snapshots | readers get frozen data; writers swap whole versions | copy-on-write, `ImmutableDictionary`, `FrozenDictionary` |
| Bounded queues with a stated policy | a full queue is a decision: wait, drop oldest, reject | backpressure in every message broker |
| Timeouts on every wait | no lock, queue or reply is waited on for ever | `Monitor.TryEnter`, `WaitAsync(timeout)` |
| Supervisors | crash one part, restart it, keep the rest running | Erlang/OTP, the generic host, Kubernetes for whole processes |
| Hard real time stays in the controller | the PC is supervisory; the PLC closes the fast loops | the ISA-95 levels: PLC at level 1, SCADA and HMI at 2, MES at 3 |

None of these is clever locking. Large systems avoid shared mutable state **by design**, so
that the few remaining locks are small, obvious and reviewed.

## Run it

```bash
make examples M=30     # Windows: .\course examples 30    the tour in Examples/ControlThreadsTour.cs
make test M=30         # Windows: .\course test 30        your exercises
make solutions M=30    # Windows: .\course solutions 30   the reference solutions
```

Read `Examples/ControlThreadsTour.cs` first. It loses parts in a shared counter, has three
threads talk to one device through its owner, shows a screen holding an old snapshot, measures
how precise a 1 ms sleep is on your machine, runs a scan loop on the real clock, starts a
dedicated thread, switches the garbage collector to low latency, and moves stock between bins.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3, and on Windows every test runs on .NET
Framework 4.8 and on .NET 10.

| # | You build | So that |
|---|---|---|
| 1 | the device owner | one connection is never used by two callers at once |
| 2 | the tag table | fifty screens read the values without locks and without half a scan |
| 3 | the scan loop | a loop runs on a fixed grid, without drift, and reports overruns |
| 4 | the per-line sequencer | each line's work stays in order while lines run in parallel |
| 5 | the screen updater | a thousand changes a second reach the UI thread as a few repaints |
| 6 | the bin transfer | two locks are taken without ever deadlocking |
| 7 | the supervisor | many loops restart after a crash and stop together, on time |

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · One device, one owner: `DeviceOwner`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Many callers on many threads want to read and write registers of one device. Only one loop may
use the connection. File: `Exercises/DeviceOwner.cs`. `ReadAsync` and `WriteAsync` are written;
they call `Ask`, which you write, and you write the owner's loop `RunAsync`.

**New ideas you will use**

- `TaskCompletionSource<T>` makes a `Task<T>` that you complete yourself, later, from anywhere: `SetResult`, `SetException`, `SetCanceled`, and the `Try...` versions that do nothing if it is already complete. It is how a caller can `await` an answer that another loop will produce.
- `TaskCreationOptions.RunContinuationsAsynchronously` makes the caller's code continue on another thread, not inside your `TrySetResult` call.
- `Support/Mailbox<T>` is the queue: `Post` from any thread, `await TakeAsync(stop)` in the owner, `Close()` at the end to get the requests nobody served.
- A `Func<IDeviceConnection, CancellationToken, Task<ushort>>` is "something to do with the device". The request carries it to the owner, so only the owner ever calls it.

**A plan in plain words**

`Ask(action)`:

1. Make the `TaskCompletionSource<ushort>` (with `RunContinuationsAsynchronously`).
2. Post a `Request` with the action and the answer.
3. Post returned false: the owner has stopped. Put an `ObjectDisposedException("DeviceOwner")` in the answer.
4. Return the answer's task.

`RunAsync(stop)`:

1. Loop: take the next request; a cancelled take means stop, so leave the loop.
2. Run its action with the device; put the result, or the exception, in its answer. Carry on either way.
3. After the loop: `Close()` the mailbox and cancel every answer it hands back.

<details>
<summary>Hint 1</summary>

```csharp
var answer = new TaskCompletionSource<ushort>(TaskCreationOptions.RunContinuationsAsynchronously);
if (!_mailbox.Post(new Request { Action = action, Answer = answer }))
{
    answer.SetException(new ObjectDisposedException("DeviceOwner"));
}
return answer.Task;
```

</details>

<details>
<summary>Hint 2</summary>

Two separate `try` blocks in the loop, as in module 29: one around `TakeAsync` (cancelled means
stop), one around the action (anything thrown belongs to that request only).

</details>

**Common mistakes**

- Calling the device inside `Ask`. Then the caller's thread uses the connection, and the whole point is lost.
- Letting an exception from one request escape the loop. The owner stops, and every later caller waits for ever.
- Forgetting the requests still in the mailbox at stop. Their callers wait for an answer that never comes.
- Leaving out `RunContinuationsAsynchronously`. Under load, the owner ends up running its callers' code and slows down.

**Check it:** `make test M=30 EX=1` &nbsp;·&nbsp; Windows: `.\course test 30 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Fifty readers, no locks: `TagTable`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

One poller publishes a full scan of tag values every 100 ms; screens read them all the time;
the HMI changes single tags. Nobody may see half a scan, and no change may be lost. File:
`Exercises/TagTable.cs`.

**New ideas you will use**

- `Support/TagSnapshot` is frozen: its constructor copies the values, and `With(tag, value)` returns a changed **copy**.
- `Volatile.Read(ref field)` and `Volatile.Write(ref field, value)` read and write a field so that every core sees the latest value.
- `Interlocked.CompareExchange(ref field, after, before)` stores `after` only if the field still holds `before`, and returns what the field held. One indivisible step.

**A plan in plain words**

1. `Current`: `Volatile.Read` of the field.
2. `Publish`: build a new snapshot, `Volatile.Write` it into the field.
3. `Set`: loop: read `before`, build `after = before.With(...)`, compare-and-swap; if the swap returned `before`, you are done; otherwise go round again.

<details>
<summary>Hint 1</summary>

```csharp
if (Interlocked.CompareExchange(ref _current, after, before) == before) return;
```

</details>

**Common mistakes**

- Keeping one dictionary and changing it in place. Readers see half a scan, and a reader enumerating it while it changes gets an exception.
- `_current = _current.With(tag, value)` in `Set`. Two threads read the same `before`, both write, and one change is lost.
- Taking a lock in `Current`. It works, and fifty screens now queue behind the poller.

**Check it:** `make test M=30 EX=2` &nbsp;·&nbsp; Windows: `.\course test 30 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · On the grid, without drift: `ScanLoop`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Run a scan every `period`, on a fixed grid, like a PLC task. Count scans, overruns and skipped
scans. File: `Exercises/ScanLoop.cs`. The clock is passed in: `StopwatchClock` in production,
`FakeClock` in the tests, where time moves only when the loop waits or a scan pretends to take
a while.

**New ideas you will use**

- `TimeSpan` arithmetic: `next += _period`, `next - now`, comparisons with `>`.
- `TimeSpan.Ticks` is a `long`. Dividing ticks by ticks gives a count of periods. Rounding **up** is `(a + b - 1) / b`.
- The same stop handling as module 29: a cancelled wait means "leave the loop".

**A plan in plain words**

1. `next = _clock.Elapsed`, `n = 0`.
2. While not stopped: `scan(n)`, `Scans++`, `n++`, `next += period`.
3. `now = _clock.Elapsed`. If `now > next`: `Overruns++`. With `Skip`: `missed` = periods to move `next` to at or after `now`, rounded up; add to `Skipped`, to `n`, and to `next`.
4. `wait = next - now`. Zero or less: go straight to the next scan. Otherwise await `_clock.Delay(wait, stop)`; cancelled: leave the loop.

<details>
<summary>Hint 1</summary>

With a period of 10 ms and a scan that started at 10 and ended at 35: `next` is 20, so the scans
due at 20 and 30 are missed. `(35 - 20 + 10 - 1) / 10 = 2` (in ticks). `next` becomes 40.

</details>

<details>
<summary>Hint 2</summary>

`CatchUp` needs no special code: leave `next` where it is. Its wait is negative, so the loop
runs the next scan at once, until `next` is in the future again.

</details>

**Common mistakes**

- `await Delay(period)` after each scan. Each scan's own time is added: drift.
- Using `DateTime.Now`. It jumps when the clock is synchronized, and the loop waits a minute or not at all.
- Asking for a negative wait. `Task.Delay` throws for most negative values.
- Rounding the missed scans down. A scan that ends at 20 with `next = 10` must not skip the scan due at 20.

**Check it:** `make test M=30 EX=3` &nbsp;·&nbsp; Windows: `.\course test 30 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · In order per line, parallel across lines: `PerLineSequencer`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Commands for one line ("start batch", "set speed", "stop") must run in the order they arrived,
one at a time. Line 1 must never wait for line 2. File: `Exercises/PerLineSequencer.cs`.

**New ideas you will use**

- A **chain of tasks**: each new item awaits the item before it, then runs. The dictionary only remembers the last task per line.
- Awaiting a task that failed throws. The next item must run anyway, so it awaits the previous one inside a `try`/`catch` that ignores the failure (its own caller has already been told).
- `task.ContinueWith(...)` runs a piece of code when a task ends, however it ended. Here it tidies up the dictionary.

**A plan in plain words**

`RunAfter(previous, work)`: await `previous` inside `try { } catch { }`, then `await work()`.

`EnqueueAsync(line, work)`:

1. Under the lock: `previous` = the line's last task, or `Task.CompletedTask`. `mine = RunAfter(previous, work)`. Store `mine` as the line's last task.
2. `mine.ContinueWith(...)`: under the lock, remove the line if its last task is still `mine`.
3. Return `mine`.

<details>
<summary>Hint 1</summary>

```csharp
Task previous;
if (!_tails.TryGetValue(line, out previous)) previous = Task.CompletedTask;
mine = RunAfter(previous, work);
_tails[line] = mine;
```

</details>

**Common mistakes**

- One global queue for all lines. Order is kept, and a slow press holds up every other line.
- Letting a failure stop the chain. One bad recipe and the line accepts no more commands.
- Never removing finished lines. With order numbers as keys, the dictionary grows for ever.
- Checking and storing outside the lock. Two items for the same line can then both see the same `previous` and run at once.

**Check it:** `make test M=30 EX=4` &nbsp;·&nbsp; Windows: `.\course test 30 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · A thousand changes, a few repaints: `ScreenUpdater`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Tag changes arrive on many threads. The screen may only be changed on its UI thread, and must
not be asked to repaint a thousand times a second. File: `Exercises/ScreenUpdater.cs`. The tests
use `Support/FakeUiContext`, which keeps posted work until the test runs it, as a busy UI thread
would.

**New ideas you will use**

- `SynchronizationContext.Post(callback, state)` queues `callback` to run on that context's thread and returns at once. A WinForms or WPF window's context is its UI thread.
- A `bool` flag, changed only under the lock, that says "a repaint is already waiting".
- Swapping a dictionary: take the full one, put an empty one in its place, all under the lock.

**A plan in plain words**

`Set(tag, value)`:

1. Under the lock: `_pending[tag] = value`. Remember whether `_posted` was false, and set it to true.
2. Outside the lock: if it was false, `_ui.Post(Flush, null)`.

`Flush`:

1. Under the lock: take `_pending`, replace it with a new dictionary, set `_posted = false`.
2. Outside the lock: if the batch has anything in it, call `_repaint(batch)`.

<details>
<summary>Hint 1</summary>

Clearing `_posted` before the repaint is what makes a value that arrives *during* the repaint
post a new one. Clearing it after would lose that value until the next change.

</details>

**Common mistakes**

- Posting on every `Set`. The UI thread's queue grows faster than it can paint, and the window stops responding.
- Calling `_repaint` from `Set`. It then runs on the poller's thread: a cross-thread exception in WinForms, or random corruption.
- Calling `Post` or `_repaint` while holding the lock. Other threads wait for the UI thread, and the UI thread may wait for them.

**Check it:** `make test M=30 EX=5` &nbsp;·&nbsp; Windows: `.\course test 30 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Two locks, no deadlock: `BinTransfer`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Move stock from one bin to another. Both bins must be locked during the move. A forklift
terminal moves from bin 1 to bin 2 while the WMS moves from bin 2 to bin 1. File:
`Exercises/BinTransfer.cs`.

**New ideas you will use**

- `Monitor.TryEnter(gate, timeout, ref taken)` is `lock` with a time limit: afterwards `taken` says whether you got it. `Monitor.Exit(gate)` releases it. `lock (x) { }` is shorthand for `Monitor.Enter` and `Monitor.Exit` in a `try`/`finally`.
- **Lock ordering**: every caller takes the lower id first. With one global order, nobody can hold the second lock while waiting for the first, so the circle of a deadlock cannot form.

**A plan in plain words**

1. Same bin: `ArgumentException`.
2. `first` = lower id, `second` = the other.
3. `try`: TryEnter `first`; not taken: `TimedOut`. TryEnter `second`; not taken: `TimedOut`. Not enough stock: `NotEnoughStock`. Otherwise move it: `Moved`.
4. `finally`: exit `second` if taken, then `first` if taken.

<details>
<summary>Hint 1</summary>

```csharp
bool tookFirst = false, tookSecond = false;
try
{
    Monitor.TryEnter(first.Gate, timeout, ref tookFirst);
    if (!tookFirst) return TransferResult.TimedOut;
    ...
}
finally
{
    if (tookSecond) Monitor.Exit(second.Gate);
    if (tookFirst) Monitor.Exit(first.Gate);
}
```

</details>

**Common mistakes**

- `lock (from.Gate) lock (to.Gate)`. Correct alone, a deadlock as soon as somebody moves the other way.
- Returning `TimedOut` without releasing the first lock. The bin stays locked until the process ends.
- Calling `Monitor.Exit` for a lock you did not get. It throws `SynchronizationLockException`.
- Treating `TimedOut` as "retry at once, for ever". A timeout means something holds a lock far too long: report it.

**Check it:** `make test M=30 EX=6` &nbsp;·&nbsp; Windows: `.\course test 30 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

### Exercise 7 · Restart what crashes, stop everything on time: `Supervisor`

![Animated explanation of exercise 7](media/ex7.gif)

<sub>Too fast? [Open the same clip as a video](media/ex7.mp4) that you can pause and step through.</sub>

A service runs several named loops. A loop that crashes is restarted after 1 s, 2 s, 4 s ... up
to 30 s. Stopping cancels them all and waits at most a deadline, then names the ones still
running. File: `Exercises/Supervisor.cs`. `Add`, `Start` and `Restarts` are written.

**New ideas you will use**

- The same two kinds of cancelled as module 29: `catch (OperationCanceledException) when (stop.IsCancellationRequested)` is a stop; anything else is a crash.
- Backoff with a ceiling (module 24): `TimeSpan.FromTicks(Math.Min(backoff.Ticks * 2, MaxBackoff.Ticks))`.
- `Task.WhenAll(tasks)` finishes when all of them have; `Task.WhenAny(all, Task.Delay(deadline))` is that wait with a limit. `task.IsCompleted` tells you afterwards which ones finished.

**A plan in plain words**

`SuperviseAsync(name, loop, stop)`:

1. `backoff = 1 s`. While not stopped:
2. `try`: `await loop(stop)`. It returned: if not stopping, log "ended". Return either way.
3. Cancelled because of stop: return. Anything else: log "crashed: message", count a restart.
4. Await `_delay(backoff, stop)` (cancelled: return), then double `backoff`, at most 30 s.

`StopAsync(deadline)`:

1. Cancel `_stop`.
2. Await `Task.WhenAny(Task.WhenAll(_running.Values), Task.Delay(deadline))`.
3. The names whose task is not completed, sorted: log "did not stop" for each and return them.

<details>
<summary>Hint 1</summary>

```csharp
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    return;
}
catch (Exception error)
{
    _log(name + " crashed: " + error.Message);
    lock (_gate) { ... _restarts[name] = count + 1; }
}
```

</details>

**Common mistakes**

- Restarting at once, in a tight loop. A device that is unplugged produces a million log lines an hour.
- Restarting a loop that was stopped. Stop and crash look alike unless you ask the token.
- `await Task.WhenAll(...)` without a deadline. One loop stuck in a call that ignores its token keeps the service in "Stopping" for ever.
- One shared backoff for all loops. A crashing loop must not slow down the restart of a healthy one.

**Check it:** `make test M=30 EX=7` &nbsp;·&nbsp; Windows: `.\course test 30 7`

**Solution explained:** passed, or truly stuck? [Watch exercise 7 solved line by line](Solutions/README.md#exercise-7).

## Things a senior would point out

- **The best lock is the one you designed away.** Ownership, snapshots and per-key queues remove
  most shared state. What remains should fit on one screen and be reviewed by two people.
- **Every resource gets exactly one owner, and the owner is written down.** "Who is allowed to
  talk to the press?" must have one answer, in the code and in the design notes.
- **Bounded queues, always.** An unbounded queue turns a slow device into an out-of-memory crash
  hours later. Decide in advance what full means: wait, drop the oldest reading, or refuse.
- **Time out everything, and alarm on timeouts.** A wait without a limit is a hang waiting to
  happen. A timeout that fires is a symptom to investigate, not something to retry silently.
- **Never block on async code** (`.Result`, `.Wait()`) in a service. It ties up thread-pool
  threads; under load the pool grows about one thread a second, and every timer and continuation
  in the process waits in line. Module 35 shows what that looks like in a dump.
- **Concurrency bugs do not show up in tests on your laptop.** Test with many threads and a start
  gate, as the tests here do, run them in a loop, and think through the interleavings in review.
  Deterministic fakes (clocks, UI threads, devices) make the rest testable at all.
- **Measure the timing you depend on.** Log scan duration, worst lateness and overruns per hour.
  The first time a scan loop is late, you want a graph, not a guess.
- **Keep the hard loops in the PLC.** If a missed deadline can hurt someone or damage something,
  it does not belong in a Windows service. Module 32 is about the software side of that line.
- **Name your threads.** `thread.Name = "Press 4 owner"` shows up in the debugger and in dumps.
  Twenty anonymous worker threads are a puzzle at three in the night.
- **Prefer one process per concern when in doubt.** A crashing driver DLL can take its whole
  process down. Two small services, each with its own supervisor, fail independently.

**Where next:** module 31 is about time itself: clocks that jump, daylight saving, and units.
Module 32 is about what software that touches machines must do when something fails.

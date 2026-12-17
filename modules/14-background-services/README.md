# 14 · Background services and the generic host

**Level:** advanced · **Time:** 2 hours · **Prerequisites:** 04, 07, 12

<!-- real-world:start -->
## Real-world example

**The situation.** The old system drops label files into a folder. Your code must import them every
five seconds, forever, on a server nobody logs into.

**What goes wrong.** A timer fires every five seconds even when an import takes seven, so two
imports run at once and a file is loaded twice. One exception ends the loop, and nobody notices for
three days. A deploy kills the program halfway through a file.

**The solved pattern.** **A hosted loop that waits for itself, survives one failure, and stops when
asked.** `BackgroundService` runs the loop inside the .NET host. `PeriodicTimer` never starts a tick
before the last one ends. Each round has its own `try/catch`. A bounded queue sits between the part
that finds work and the part that does it. The stop signal is passed everywhere. Exercise 1 is the
heartbeat loop, 2 the queue, and 3 the worker. Module 29 runs it as a Windows service.

**Interview version:** "Implement the producer-consumer problem."
**Job version:** a loop that runs for months, never overlaps itself, survives a bad file and stops
cleanly when the server is patched.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Not all work is "answer this request". Some work has no user waiting for it:

- send the confirmation email **after** the order was accepted
- every five minutes, clean up expired sessions
- read messages from a queue, all day long

In .NET such work runs in a **background service**: a class with one long-running method that the
application starts when it boots and stops when it shuts down. The application that runs them is
called the **host**.

```mermaid
sequenceDiagram
    participant H as Host (your app)
    participant B as BackgroundService
    H->>B: StartAsync, which begins ExecuteAsync(stoppingToken)
    loop until the app stops
        B->>B: wait for a tick or a job, then do the work
    end
    H->>B: app is shutting down: stoppingToken is cancelled
    B-->>H: ExecuteAsync returns, shutdown continues
```

Three rules keep background services healthy:

1. **Survive errors.** If an exception escapes the loop, the service is dead until the app
   restarts, and nobody notices. Catch errors per item, log them, continue.
2. **Stop when asked.** Pass the `stoppingToken` to everything you await, so shutdown takes
   milliseconds instead of hanging.
3. **Create a scope per unit of work.** A background service lives for the whole life of the app
   (a singleton). Things like a database context are meant to live briefly (scoped, see module 08).
   So create a fresh DI scope for each job and dispose it afterwards.

### Queues and backpressure

To hand work from a web request to a background worker you need a waiting line in between. In
.NET that is a `Channel<T>`: one side writes, the other side reads, safely across threads.

```mermaid
flowchart LR
    R1["Request"] --> Q
    R2["Request"] --> Q
    R3["Request"] --> Q
    Q[["Channel (bounded queue)<br/>max N items"]] --> W["Worker<br/>one job at a time"]
    W --> S[("new DI scope<br/>per job")]
```

A **bounded** queue has a maximum length. When it is full, the writer has to wait. That is
**backpressure**: the fast side is slowed down to the speed of the slow side, instead of filling
memory until the process crashes.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **host** | the application shell that starts, runs and stops your services |
| **`BackgroundService`** | base class for long-running work; you override `ExecuteAsync` |
| **stopping token** | a `CancellationToken` that is cancelled when the app shuts down |
| **graceful shutdown** | finishing or abandoning work cleanly when asked to stop |
| **`PeriodicTimer`** | "wake me every N seconds" as something you `await` |
| **`Channel<T>`** | an in-memory, thread-safe queue with async reading and writing |
| **bounded** | has a maximum size |
| **backpressure** | making producers wait when consumers cannot keep up |
| **FIFO** | first in, first out: items leave in the order they arrived |
| **scope** | a short-lived DI container for one unit of work |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> `BackgroundService` and the generic host belong to modern .NET. On Framework, long-running work
> lives in a **Windows service** (`ServiceBase`, or Topshelf), a console application started by Task
> Scheduler, or inside the web application with Hangfire or Quartz.NET. Do not start bare threads in
> an IIS application: the worker process is recycled without asking, and
> `HostingEnvironment.QueueBackgroundWorkItem` gives you only about 90 seconds of grace.
> `System.Threading.Channels` is available as a NuGet package.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

Not everything happens inside a request. Scheduled jobs, queue consumers, cache warmers and
outbox dispatchers run for the lifetime of the process. In Node you would reach for `setInterval`,
BullMQ or a separate worker process. .NET has a first-class model for in-process workers: **hosted
services**, managed by the same host that runs your web app.

## Node → .NET

| Node | .NET |
| --- | --- |
| `setInterval(fn, ms)` | `PeriodicTimer` in a `BackgroundService` |
| `process.on('SIGTERM', ...)` | the `stoppingToken` passed to `ExecuteAsync` |
| BullMQ / in-memory job queue | `Channel<T>` + a `BackgroundService` consumer (in-process), or a real broker |
| a separate worker `node worker.js` | a Worker Service project (`dotnet new worker`): the host without HTTP |
| NestJS `OnModuleInit` / `OnApplicationShutdown` | `IHostedService.StartAsync` / `StopAsync`, `IHostedLifecycleService` |
| `node-cron` | `PeriodicTimer`, or Quartz.NET / Hangfire for cron expressions and persistence |

## The model

```csharp
public sealed class Worker(IServiceScopeFactory scopes, TimeProvider clock, ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))        // false/throws when stopping
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();     // singleton -> scoped, the right way
                await scope.ServiceProvider.GetRequiredService<Job>().RunAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Job failed");                     // one bad run must not end the loop
            }
        }
    }
}

builder.Services.AddHostedService<Worker>();
```

Things that are true and easy to forget:

- A hosted service is a **singleton**. Anything scoped (a `DbContext`) comes from a scope you
  create per iteration (module 07).
- An exception escaping `ExecuteAsync` **stops the whole host** (default since .NET 6). That is
  deliberate: crash and get restarted rather than run headless. Catch inside the loop.
- `PeriodicTimer` never overlaps: if a run takes longer than the interval, the next tick waits.
  `setInterval`-style timers pile up.
- Since .NET 10, all of `ExecuteAsync` runs on a background thread, so `StartAsync` returning does
  not mean your loop has started. Tests need a signal, not a guess (see `SignalingClock` in the tests).
- On shutdown the host cancels the token and waits `HostOptions.ShutdownTimeout` (30 s by default;
  Kubernetes gives the pod its own `terminationGracePeriodSeconds`). Finish or checkpoint within that.

## Queues: `Channel<T>`

A channel is an async producer/consumer queue. Bounded channels give you **backpressure**: when
the consumer falls behind, producers wait instead of filling memory.

```csharp
var channel = Channel.CreateBounded<Job>(new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.Wait });
await channel.Writer.WriteAsync(job, ct);                       // request handler
await foreach (var job in channel.Reader.ReadAllAsync(ct)) { }  // background service
```

The honest limitation: it is in memory. A restart or crash loses whatever is queued, and it does
not scale across instances. For work that must not be lost, write it to the database in the same
transaction as the business change (the **outbox pattern**) or use a broker (Azure Service Bus,
RabbitMQ, SQS) with MassTransit or similar.

## Run it

```bash
dotnet test --project modules/14-background-services --filter-namespace "*.Examples"
dotnet test --project modules/14-background-services --filter-namespace "*.Tests"
```

The capstone's `Infrastructure/OverdueScanner.cs` is a production-shaped example of exercise 1.

## Exercises, step by step

Open `Exercises/Workers.cs`. The tests drive time with a fake clock, so a "wait five minutes" passes instantly.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `HeartbeatService`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Every `interval`, report "I am alive" by calling `sink.BeatAsync` with the current time. Keep going if one beat fails. Stop quietly when the application shuts down.

**New ideas you will use**

- `new PeriodicTimer(interval, clock)` ticks on the injected clock. `await timer.WaitForNextTickAsync(stoppingToken)` waits for the next tick and returns `true`; when the token is cancelled it throws `OperationCanceledException`.
- Two `try` blocks with different jobs: an **inner** one around a single beat (so one failure does not end the loop), and an **outer** one around the whole loop (so cancellation ends the method quietly).

**A plan in plain words**

1. `using var timer = new PeriodicTimer(interval, clock);`
2. `while (await timer.WaitForNextTickAsync(stoppingToken)) { ... }`
3. Inside: `try { await sink.BeatAsync(clock.GetUtcNow(), stoppingToken); }` and catch every exception **except** `OperationCanceledException`, logging it with `logger.LogError(ex, "...")`.
4. Around the loop: `catch (OperationCanceledException) { }`.

<details>
<summary>Hint 1</summary>

`catch (Exception ex) when (ex is not OperationCanceledException)` is an exception filter: the catch only applies when the condition is true.

</details>

**Common mistakes**

- `await Task.Delay(interval)` in a loop: it ignores the injected clock (so the tests would wait in real time), and the interval drifts by the duration of the work.
- Catching cancellation inside the loop. The loop then spins instead of stopping.

**Check it:** `make test M=14 EX=1` &nbsp;·&nbsp; Windows: `.\course test 14 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `BackgroundQueue`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Build the waiting line: a queue of work items with a maximum size. Adding to a full queue waits until there is room. Reading gives the items back in the order they were added.

**New ideas you will use**

- `Channel.CreateBounded<WorkItem>(new BoundedChannelOptions(capacity) { FullMode = BoundedChannelFullMode.Wait })` is that queue.
- A channel has two ends: `channel.Writer` and `channel.Reader`.

**A plan in plain words**

1. Create the channel in the constructor and keep it in a field.
2. `EnqueueAsync`: `return _channel.Writer.WriteAsync(work, ct);`
3. `DequeueAllAsync`: `return _channel.Reader.ReadAllAsync(ct);`

<details>
<summary>Hint 1</summary>

`ReadAllAsync` returns an `IAsyncEnumerable<T>`, the thing `await foreach` loops over (module 04).

</details>

**Common mistakes**

- `Channel.CreateUnbounded`: it never makes anyone wait, so a burst of requests grows memory until the process dies.
- `Writer.TryWrite`: it returns `false` when full instead of waiting, silently dropping the job unless you check.

**Check it:** `make test M=14 EX=2` &nbsp;·&nbsp; Windows: `.\course test 14 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `QueueWorker`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

The worker that empties the queue. It takes one work item at a time, gives it a fresh set of scoped services, runs it, and survives items that fail.

**New ideas you will use**

- The worker is a singleton, so it injects `IServiceScopeFactory` and creates a scope per item. The work item receives `scope.ServiceProvider`.
- Same double `try` as exercise 1: inner around one item, outer around the loop.

**A plan in plain words**

1. `await foreach (var work in queue.DequeueAllAsync(stoppingToken))`
2. Inside a `try`: `await using var scope = scopes.CreateAsyncScope();` then `await work(scope.ServiceProvider, stoppingToken);`
3. Catch and log every exception except `OperationCanceledException`.
4. Around the loop: catch `OperationCanceledException` and do nothing.

<details>
<summary>Hint 1</summary>

`await using` disposes the scope at the end of the `try` block, on success and on failure.

</details>

**Common mistakes**

- Creating one scope before the loop. All jobs then share one `DbContext` for days: memory grows and stale data piles up.
- Injecting a scoped service directly into the worker's constructor. The container refuses, or worse, silently keeps it alive forever (the "captive dependency" from module 08).

**Check it:** `make test M=14 EX=3` &nbsp;·&nbsp; Windows: `.\course test 14 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- With several instances of your app, every instance runs every hosted service. A "once a day"
  job then runs N times unless you add leader election or a distributed lock, or move it to a
  scheduler (Kubernetes CronJob, Azure Functions timer, Hangfire).
- Fire-and-forget from a controller (`_ = DoWorkAsync()`) is a background service written badly:
  no scope, no error handling, no shutdown. Enqueue instead.
- Make jobs idempotent. They will be retried, restarted halfway and occasionally run twice.
- Expose the worker's health (last successful run time) as a metric and a readiness signal.

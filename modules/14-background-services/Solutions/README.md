# Solutions explained · 14 · Background services and the generic host

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### HeartbeatService

*Traced with interval = 5 s: one good beat, one failing beat, then shutdown*

![Line-by-line walkthrough of HeartbeatService](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
public sealed class HeartbeatService(IHeartbeatSink sink, TimeProvider clock, TimeSpan interval,
    ILogger<HeartbeatService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(interval, clock);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await sink.BeatAsync(clock.GetUtcNow(), stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Heartbeat failed");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A BackgroundService is started with the application. ExecuteAsync is its whole life. | `application started` |
| 7 | A timer that can be awaited. It takes the clock, so tests can move time. | `interval = 5 s` |
| 11 | Wait for the next tick. No thread is blocked while waiting. | `waiting ...  tick 1` |
| 15 | Do the work. | `beat at 12:00:05` |
| 11 | Loop: wait again. | `waiting ...  tick 2` |
| 17 | Tick 2: the sink throws. Catch it INSIDE the loop, log, and keep going. | `ERROR Heartbeat failed`<br>`loop continues` |
| 11 | The application shuts down: the stopping token is cancelled and the wait throws OperationCanceledException. | `stoppingToken cancelled` |
| 23 | That is the normal way to stop, so it is caught and ExecuteAsync simply ends. | `worker stopped cleanly` |

**Why it is written this way**

- An exception that escapes `ExecuteAsync` stops the worker for good (and by default the whole application). One bad beat must not end all future beats, hence the inner `try`.
- The filter `when (ex is not OperationCanceledException)` lets cancellation pass through the inner catch, so shutdown is not logged as an error.
- `PeriodicTimer` never overlaps ticks: if a beat takes longer than the interval, the next one waits.

## Exercise 2

### BackgroundQueue

*Traced with capacity = 2 and three items written quickly*

![Line-by-line walkthrough of BackgroundQueue](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public sealed class BackgroundQueue : IBackgroundQueue
{
    private readonly Channel<WorkItem> _channel;

    public BackgroundQueue(int capacity)
    {
        _channel = Channel.CreateBounded<WorkItem>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
        });
    }

    public ValueTask EnqueueAsync(WorkItem work, CancellationToken ct = default)
    {
        return _channel.Writer.WriteAsync(work, ct);
    }

    public IAsyncEnumerable<WorkItem> DequeueAllAsync(CancellationToken ct)
    {
        return _channel.Reader.ReadAllAsync(ct);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A channel is a thread-safe queue with an async writer end and an async reader end. |  |
| 7 | Bounded: it holds at most 'capacity' items. | `capacity = 2`<br>`queue = [ ]` |
| 9 | When full, writers WAIT. Nothing is dropped and nothing throws. | `full mode = Wait` |
| 10 | A promise that only one consumer reads, which lets the channel use a faster path. |  |
| 16 | Two writes complete at once. | `queue = [A, B]` |
| 16 | The third write does not complete: the producer is held back until there is room. | `queue = [A, B]   C is waiting` |
| 21 | The reader takes A. Now C fits and its writer continues. | `queue = [B, C]` |

**Why it is written this way**

- An unbounded queue hides overload until memory runs out. A bounded one pushes back on producers: **backpressure**.
- `EnqueueAsync` returns `ValueTask` because it usually completes immediately and then allocates nothing.
- `ReadAllAsync` gives an `IAsyncEnumerable`, so the consumer is a plain `await foreach` (module 04).

## Exercise 3

### QueueWorker

*Traced with two work items; the second one throws*

![Line-by-line walkthrough of QueueWorker](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public sealed class QueueWorker(IBackgroundQueue queue, IServiceScopeFactory scopes,
    ILogger<QueueWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var work in queue.DequeueAllAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    await work(scope.ServiceProvider, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Background work item failed");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The worker is a singleton. It gets the scope factory, not scoped services (module 07, exercise 5). |  |
| 9 | Wait for the next item. The loop sleeps, without a thread, while the queue is empty. | `item 1 arrives` |
| 13 | A fresh DI scope per item: each item gets its own DbContext and friends. | `scope #1 opened` |
| 14 | Run the item with the scope's services. | `item 1 done` |
| 13 | End of the block: the scope and everything it created are disposed. | `scope #1 disposed` |
| 16 | Item 2 throws. Log it and carry on with the next item. | `ERROR Background work item failed`<br>`loop continues` |
| 22 | On shutdown the foreach is cancelled, and the worker ends quietly. | `worker stopped cleanly` |

**Why it is written this way**

- One scope per item mirrors one scope per web request. Sharing a single `DbContext` across all items would leak memory and mix up unrelated changes.
- A failing item must not take the worker down, or everything queued after it would never run.
- `CreateAsyncScope` with `await using` disposes services that only support asynchronous disposal.

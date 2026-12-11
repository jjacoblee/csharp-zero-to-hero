from lib import *


class S14E1(Sol):
    title = "14 · Solution 1 · HeartbeatService"
    goal = "Traced with interval = 5 s: one good beat, one failing beat, then shutdown"
    module, anchor = "14", "class HeartbeatService("
    steps = [
        ("BackgroundService", "A BackgroundService is started with the application. ExecuteAsync is its whole life.", "application started"),
        ("new PeriodicTimer", "A timer that can be awaited. It takes the clock, so tests can move time.", "interval = 5 s"),
        ("WaitForNextTickAsync", "Wait for the next tick. No thread is blocked while waiting.", "waiting ...  tick 1"),
        ("await sink.BeatAsync", "Do the work.", "beat at 12:00:05"),
        ("WaitForNextTickAsync", "Loop: wait again.", "waiting ...  tick 2"),
        ("catch (Exception ex) when", "Tick 2: the sink throws. Catch it INSIDE the loop, log, and keep going.", "ERROR Heartbeat failed\nloop continues"),
        ("WaitForNextTickAsync", "The application shuts down: the stopping token is cancelled and the wait throws OperationCanceledException.", "stoppingToken cancelled"),
        ("catch (OperationCanceledException)", "That is the normal way to stop, so it is caught and ExecuteAsync simply ends.", "worker stopped cleanly"),
    ]
    why = [
        "An exception that escapes `ExecuteAsync` stops the worker for good (and by default the whole application). One bad beat must not end all future beats, hence the inner `try`.",
        "The filter `when (ex is not OperationCanceledException)` lets cancellation pass through the inner catch, so shutdown is not logged as an error.",
        "`PeriodicTimer` never overlaps ticks: if a beat takes longer than the interval, the next one waits.",
    ]


class S14E2(Sol):
    title = "14 · Solution 2 · BackgroundQueue"
    goal = "Traced with capacity = 2 and three items written quickly"
    module, anchor = "14", "class BackgroundQueue"
    steps = [
        ("Channel<WorkItem>", "A channel is a thread-safe queue with an async writer end and an async reader end.", ""),
        ("CreateBounded", "Bounded: it holds at most 'capacity' items.", "capacity = 2\nqueue = [ ]"),
        ("FullMode", "When full, writers WAIT. Nothing is dropped and nothing throws.", "full mode = Wait"),
        ("SingleReader", "A promise that only one consumer reads, which lets the channel use a faster path.", ""),
        ("WriteAsync", "Two writes complete at once.", "queue = [A, B]"),
        ("WriteAsync", "The third write does not complete: the producer is held back until there is room.", "queue = [A, B]   C is waiting"),
        ("ReadAllAsync", "The reader takes A. Now C fits and its writer continues.", "queue = [B, C]"),
    ]
    why = [
        "An unbounded queue hides overload until memory runs out. A bounded one pushes back on producers: **backpressure**.",
        "`EnqueueAsync` returns `ValueTask` because it usually completes immediately and then allocates nothing.",
        "`ReadAllAsync` gives an `IAsyncEnumerable`, so the consumer is a plain `await foreach` (module 04).",
    ]


class S14E3(Sol):
    title = "14 · Solution 3 · QueueWorker"
    goal = "Traced with two work items; the second one throws"
    module, anchor = "14", "class QueueWorker("
    steps = [
        ("IServiceScopeFactory scopes", "The worker is a singleton. It gets the scope factory, not scoped services (module 07, exercise 5).", ""),
        ("await foreach", "Wait for the next item. The loop sleeps, without a thread, while the queue is empty.", "item 1 arrives"),
        ("CreateAsyncScope", "A fresh DI scope per item: each item gets its own DbContext and friends.", "scope #1 opened"),
        ("await work(", "Run the item with the scope's services.", "item 1 done"),
        ("await using var scope", "End of the block: the scope and everything it created are disposed.", "scope #1 disposed"),
        ("catch (Exception ex) when", "Item 2 throws. Log it and carry on with the next item.", "ERROR Background work item failed\nloop continues"),
        ("catch (OperationCanceledException)", "On shutdown the foreach is cancelled, and the worker ends quietly.", "worker stopped cleanly"),
    ]
    why = [
        "One scope per item mirrors one scope per web request. Sharing a single `DbContext` across all items would leak memory and mix up unrelated changes.",
        "A failing item must not take the worker down, or everything queued after it would never run.",
        "`CreateAsyncScope` with `await using` disposes services that only support asynchronous disposal.",
    ]

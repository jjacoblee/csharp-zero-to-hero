using System.Runtime.CompilerServices;

namespace M04.Async.Examples;

public class AsyncTour
{
    [Fact]
    public async Task Tasks_are_hot_like_promises()
    {
        var started = false;

        async Task Work()
        {
            started = true;        // runs synchronously, on the caller's thread, up to the first await
            await Task.Yield();
        }

        var task = Work();         // not awaited yet...
        Assert.True(started);      // ...but it already started, exactly like calling an async function in JS

        await task;
    }

    [Fact]
    public async Task WhenAll_is_Promise_all()
    {
        static async Task<int> Square(int n) { await Task.Yield(); return n * n; }

        // Sequential: each await finishes before the next call starts.
        var a = await Square(2);
        var b = await Square(3);

        // Concurrent: start both, then await both.
        int[] both = await Task.WhenAll(Square(2), Square(3));

        Assert.Equal([a, b], both);
    }

    [Fact]
    public async Task Await_rethrows_the_first_exception_but_the_task_keeps_them_all()
    {
        // The second task waits until the first has failed, so the order is the same on every run.
        // (Two tasks failing at the same moment can be reported in either order.)
        static async Task Fail(string message, Task? after = null)
        {
            await Task.Yield();
            if (after is not null) await Task.WhenAny(after);   // WhenAny waits without rethrowing
            throw new InvalidOperationException(message);
        }

        var first = Fail("first");
        var all = Task.WhenAll(first, Fail("second", after: first));

        Exception? caught = null;
        try { await all; }
        catch (Exception ex) { caught = ex; }

        Assert.IsType<InvalidOperationException>(caught);       // await unwraps ONE of them: the first
        Assert.Equal("first", caught.Message);
        Assert.Equal(2, all.Exception!.InnerExceptions.Count);  // the task's AggregateException has both
    }

    [Fact]
    public async Task Cancellation_is_cooperative_and_explicit()
    {
        // There is no AbortController hidden somewhere: you create a source, pass its TOKEN down
        // through every async call, and the callee decides when to observe it.
        using var cts = new CancellationTokenSource();
        var work = Task.Delay(Timeout.Infinite, cts.Token);

        cts.Cancel();

        var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => work);
        Assert.Equal(cts.Token, ex.CancellationToken);
        Assert.True(work.IsCanceled);   // a third final state next to RanToCompletion and Faulted
    }

    [Fact]
    public async Task Timeouts_are_one_call()
    {
        var never = new TaskCompletionSource<int>().Task;

        await Assert.ThrowsAsync<TimeoutException>(() => never.WaitAsync(TimeSpan.FromMilliseconds(20)));
    }

    [Fact]
    public async Task TaskCompletionSource_is_new_Promise()
    {
        // new Promise((resolve, reject) => ...)  ==  a TaskCompletionSource you complete by hand.
        var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        var consumer = tcs.Task;
        Assert.False(consumer.IsCompleted);

        tcs.SetResult("resolved");   // or SetException / SetCanceled

        Assert.Equal("resolved", await consumer);
    }

    [Fact]
    public async Task Task_Run_moves_CPU_work_to_the_thread_pool()
    {
        // Node has one thread, so CPU work blocks everything. .NET has a thread pool: Task.Run hands
        // CPU-bound work to it. Do NOT wrap I/O in Task.Run; real async I/O uses no thread at all.
        static long Fib(int n) => n < 2 ? n : Fib(n - 1) + Fib(n - 2);

        var (result, onPoolThread) = await Task.Run(() => (Fib(20), Thread.CurrentThread.IsThreadPoolThread));

        Assert.Equal(6765, result);
        Assert.True(onPoolThread);   // which pool thread is up to the scheduler: never depend on thread identity
    }

    [Fact]
    public async Task Code_after_await_may_resume_on_a_different_thread()
    {
        // In Node everything is one thread. Here the continuation runs on whichever pool thread is free
        // (ASP.NET Core has no SynchronizationContext). So: no thread-affine state across awaits,
        // and shared mutable state needs real synchronization (module 16).
        var threads = new HashSet<int>();
        for (var i = 0; i < 50; i++)
        {
            await Task.Delay(1);
            threads.Add(Environment.CurrentManagedThreadId);
        }

        Assert.NotEmpty(threads); // usually > 1, but that is up to the scheduler
    }

    private readonly Dictionary<int, string> _cache = new() { [1] = "cached" };

    private ValueTask<string> GetAsync(int id) =>
        _cache.TryGetValue(id, out var hit)
            ? ValueTask.FromResult(hit)        // synchronous path: no Task allocated
            : new ValueTask<string>(LoadAsync(id));

    private static async Task<string> LoadAsync(int id) { await Task.Yield(); return $"loaded-{id}"; }

    [Fact]
    public async Task ValueTask_avoids_allocating_when_the_result_is_usually_ready()
    {
        var hit = GetAsync(1);
        Assert.True(hit.IsCompletedSuccessfully);
        Assert.Equal("cached", await hit);
        Assert.Equal("loaded-2", await GetAsync(2));
        // Rule: await a ValueTask exactly once, never store it. When in doubt, return Task.
    }

    private static async IAsyncEnumerable<int> TicksAsync(int count, [EnumeratorCancellation] CancellationToken ct = default)
    {
        for (var i = 0; i < count; i++)
        {
            await Task.Delay(1, ct);
            yield return i;       // async function* ticks()
        }
    }

    [Fact]
    public async Task Async_streams_are_async_generators()
    {
        var seen = new List<int>();
        await foreach (var tick in TicksAsync(5))   // for await (const tick of ticks())
        {
            if (tick == 3) break;
            seen.Add(tick);
        }

        Assert.Equal([0, 1, 2], seen);

        // .NET 10 ships LINQ for IAsyncEnumerable in the box.
        var evens = await TicksAsync(5).Where(t => t % 2 == 0).ToListAsync();
        Assert.Equal([0, 2, 4], evens);
    }
}

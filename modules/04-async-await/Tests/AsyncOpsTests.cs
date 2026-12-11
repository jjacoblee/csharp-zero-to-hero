namespace M04.Async.Tests;

public class AsyncOpsTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task Ex1_RunAllAsync_starts_everything_before_anything_finishes()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new CountdownEvent(3);

        Func<Task<int>> Job(int n) => async () =>
        {
            started.Signal();
            await gate.Task;
            return n;
        };

        var all = AsyncOps.RunAllAsync([Job(1), Job(2), Job(3)]);

        // If the jobs ran one after another, only the first would ever start: gate is still closed.
        Assert.True(started.Wait(Patience), "All three jobs should be running at the same time.");
        gate.SetResult();

        var results = await all.WaitAsync(Patience);
        Assert.Equal([1, 2, 3], results);
    }

    [Fact]
    public async Task Ex2_WithTimeoutAsync_returns_fast_results()
    {
        var result = await AsyncOps.WithTimeoutAsync(async _ => { await Task.Yield(); return 42; }, Patience);

        Assert.Equal(42, result);
    }

    [Fact]
    public async Task Ex2_WithTimeoutAsync_throws_and_cancels_slow_work()
    {
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        await Assert.ThrowsAsync<TimeoutException>(() => AsyncOps.WithTimeoutAsync<int>(async ct =>
        {
            ct.Register(() => cancelled.TrySetResult());
            await Task.Delay(Timeout.Infinite, ct);
            return 0;
        }, TimeSpan.FromMilliseconds(30)));

        await cancelled.Task.WaitAsync(Patience); // times out if the token was never cancelled
    }

    [Fact]
    public async Task Ex3_RetryAsync_returns_the_first_success()
    {
        var attempts = new List<int>();

        var result = await AsyncOps.RetryAsync(async attempt =>
        {
            attempts.Add(attempt);
            await Task.Yield();
            return attempt < 3 ? throw new IOException("flaky") : "ok";
        }, maxAttempts: 5);

        Assert.Equal("ok", result);
        Assert.Equal([1, 2, 3], attempts);
    }

    [Fact]
    public async Task Ex3_RetryAsync_gives_up_with_the_last_exception()
    {
        var ex = await Assert.ThrowsAsync<IOException>(() =>
            AsyncOps.RetryAsync<int>(attempt => throw new IOException($"attempt {attempt}"), maxAttempts: 3));

        Assert.Equal("attempt 3", ex.Message);
    }

    [Fact]
    public async Task Ex3_RetryAsync_does_not_retry_cancellation()
    {
        var calls = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            AsyncOps.RetryAsync<int>(_ => { calls++; throw new OperationCanceledException(); }, maxAttempts: 3));

        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Ex3_RetryAsync_validates_arguments() =>
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => AsyncOps.RetryAsync(_ => Task.FromResult(1), 0));

    [Fact]
    public async Task Ex4_MapConcurrentAsync_respects_the_limit_and_the_order()
    {
        int running = 0, peak = 0;

        var results = await AsyncOps.MapConcurrentAsync(Enumerable.Range(1, 12).ToList(), 3, async n =>
        {
            var now = Interlocked.Increment(ref running);
            InterlockedMax(ref peak, now);
            await Task.Delay(15);
            Interlocked.Decrement(ref running);
            return n * 10;
        }).WaitAsync(Patience);

        Assert.Equal(Enumerable.Range(1, 12).Select(n => n * 10), results);
        Assert.InRange(peak, 1, 3);
    }

    [Fact]
    public async Task Ex4_MapConcurrentAsync_really_runs_in_parallel_up_to_the_limit()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new CountdownEvent(2);

        var all = AsyncOps.MapConcurrentAsync([1, 2], 2, async n =>
        {
            started.Signal();
            await gate.Task;
            return n;
        });

        Assert.True(started.Wait(Patience), "With a limit of 2, both items should be in flight together.");
        gate.SetResult();
        var results = await all.WaitAsync(Patience);
        Assert.Equal([1, 2], results);
    }

    [Fact]
    public async Task Ex5_ReadAllPagesAsync_yields_every_item_until_an_empty_page()
    {
        string[][] pages = [["a", "b"], ["c", "d"], ["e"]];
        Task<IReadOnlyList<string>> Fetch(int page) =>
            Task.FromResult<IReadOnlyList<string>>(page <= pages.Length ? pages[page - 1] : []);

        var items = new List<string>();
        await foreach (var item in AsyncOps.ReadAllPagesAsync(Fetch)) items.Add(item);

        Assert.Equal(["a", "b", "c", "d", "e"], items);
    }

    [Fact]
    public async Task Ex5_ReadAllPagesAsync_fetches_lazily()
    {
        var fetched = new List<int>();
        Task<IReadOnlyList<int>> Fetch(int page)
        {
            fetched.Add(page);
            return Task.FromResult<IReadOnlyList<int>>([page * 10, page * 10 + 1]);  // endless
        }

        var items = new List<int>();
        await foreach (var item in AsyncOps.ReadAllPagesAsync(Fetch))
        {
            items.Add(item);
            if (items.Count == 3) break;
        }

        Assert.Equal([10, 11, 20], items);
        Assert.Equal([1, 2], fetched);
    }

    [Fact]
    public async Task Ex6_FirstSuccessfulAsync_skips_failures()
    {
        var slowWinner = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var never = new TaskCompletionSource<string>();

        var first = AsyncOps.FirstSuccessfulAsync(
            [Task.FromException<string>(new IOException("down")), slowWinner.Task, never.Task]);

        Assert.False(first.IsCompleted);
        slowWinner.SetResult("mirror-2");

        Assert.Equal("mirror-2", await first.WaitAsync(Patience));
    }

    [Fact]
    public async Task Ex6_FirstSuccessfulAsync_reports_every_error_when_all_fail()
    {
        var ex = await Assert.ThrowsAsync<AggregateException>(() => AsyncOps.FirstSuccessfulAsync(
        [
            Task.FromException<int>(new IOException("a")),
            Task.FromException<int>(new TimeoutException("b")),
        ]));

        Assert.Equal(2, ex.InnerExceptions.Count);
        Assert.Contains(ex.InnerExceptions, e => e is IOException);
        Assert.Contains(ex.InnerExceptions, e => e is TimeoutException);
    }

    [Fact]
    public async Task Ex6_FirstSuccessfulAsync_rejects_empty_input() =>
        await Assert.ThrowsAsync<ArgumentException>(() => AsyncOps.FirstSuccessfulAsync(Array.Empty<Task<int>>()));

    private static void InterlockedMax(ref int target, int value)
    {
        int seen;
        while (value > (seen = Volatile.Read(ref target)) &&
               Interlocked.CompareExchange(ref target, value, seen) != seen) { }
    }
}

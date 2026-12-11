using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace M16.Concurrency.Tests;

public class ConcurrencyTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    [Fact]
    public void Ex1_HitCounter_loses_nothing()
    {
        var counter = new HitCounter();

        Parallel.For(0, 200_000, i =>
        {
            if (i % 2 == 0) counter.Increment();
            else counter.Add(2);
        });

        Assert.Equal(100_000 + 200_000, counter.Value);
    }

    [Fact]
    public void Ex2_Balance_never_goes_negative()
    {
        var account = new BankAccount(1, 500m);
        var succeeded = 0;

        Parallel.For(0, 2_000, _ =>
        {
            if (account.TryWithdraw(1m)) Interlocked.Increment(ref succeeded);
        });

        Assert.Equal(500, succeeded);
        Assert.Equal(0m, account.Balance);
    }

    [Fact]
    public void Ex2_Deposits_are_not_lost()
    {
        var account = new BankAccount(1, 0m);

        Parallel.For(0, 10_000, _ => account.Deposit(1m));

        Assert.Equal(10_000m, account.Balance);
    }

    [Fact]
    public async Task Ex2_Opposing_transfers_conserve_money_and_do_not_deadlock()
    {
        var a = new BankAccount(1, 1_000m);
        var b = new BankAccount(2, 1_000m);

        var work = Task.Run(() => Parallel.For(0, 20_000, i =>
        {
            if (i % 2 == 0) BankAccount.Transfer(a, b, 1m);
            else BankAccount.Transfer(b, a, 1m);
        }));

        await work.WaitAsync(Patience);   // a deadlock shows up here as a TimeoutException

        Assert.Equal(2_000m, a.Balance + b.Balance);
    }

    [Fact]
    public void Ex2_Transfer_refuses_overdrafts()
    {
        var a = new BankAccount(1, 10m);
        var b = new BankAccount(2, 0m);

        Assert.False(BankAccount.Transfer(a, b, 11m));
        Assert.True(BankAccount.Transfer(a, b, 10m));
        Assert.Equal((0m, 10m), (a.Balance, b.Balance));
    }

    [Fact]
    public async Task Ex3_Concurrent_callers_share_one_load()
    {
        var cache = new AsyncCache<string, Guid>();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var loads = 0;

        async Task<Guid> Load(string _)
        {
            Interlocked.Increment(ref loads);
            await gate.Task;
            return Guid.NewGuid();
        }

        var callers = Enumerable.Range(0, 50).Select(_ => Task.Run(() => cache.GetOrAddAsync("user:1", Load))).ToArray();
        await Task.Delay(100);   // give every caller time to arrive while the load is still running
        gate.SetResult();
        var results = await Task.WhenAll(callers).WaitAsync(Patience);

        Assert.Equal(1, loads);
        Assert.Single(results.Distinct());
    }

    [Fact]
    public async Task Ex3_Different_keys_load_separately_and_hits_are_served_from_cache()
    {
        var cache = new AsyncCache<int, string>();
        var loads = new ConcurrentBag<int>();
        Task<string> Load(int key) { loads.Add(key); return Task.FromResult($"value-{key}"); }

        Assert.Equal("value-1", await cache.GetOrAddAsync(1, Load));
        Assert.Equal("value-2", await cache.GetOrAddAsync(2, Load));
        Assert.Equal("value-1", await cache.GetOrAddAsync(1, Load));

        Assert.Equal([1, 2], loads.Order());
    }

    [Fact]
    public async Task Ex3_Failures_are_not_cached()
    {
        var cache = new AsyncCache<string, int>();
        var attempts = 0;
        Task<int> Flaky(string _) => ++attempts == 1 ? Task.FromException<int>(new IOException("db down")) : Task.FromResult(42);

        await Assert.ThrowsAsync<IOException>(() => cache.GetOrAddAsync("k", Flaky));

        Assert.Equal(42, await cache.GetOrAddAsync("k", Flaky));
        Assert.Equal(2, attempts);
    }

    [Fact]
    public async Task Ex4_AsyncLock_allows_one_holder_across_awaits()
    {
        var asyncLock = new AsyncLock();
        int inside = 0, peak = 0, total = 0;

        await Task.WhenAll(Enumerable.Range(0, 30).Select(_ => Task.Run(async () =>
        {
            using (await asyncLock.AcquireAsync())
            {
                peak = Math.Max(peak, Interlocked.Increment(ref inside));
                await Task.Delay(1);
                total++;                         // unsynchronized on purpose: the lock must protect it
                Interlocked.Decrement(ref inside);
            }
        }))).WaitAsync(Patience);

        Assert.Equal(1, peak);
        Assert.Equal(30, total);
    }

    [Fact]
    public async Task Ex4_AsyncLock_double_dispose_releases_once()
    {
        var asyncLock = new AsyncLock();

        var first = await asyncLock.AcquireAsync();
        first.Dispose();
        first.Dispose();   // must be a no-op, or the next two acquires would both get in

        using var second = await asyncLock.AcquireAsync().WaitAsync(Patience);
        var third = asyncLock.AcquireAsync();
        await Task.Delay(50);

        Assert.False(third.IsCompleted);
    }

    [Fact]
    public async Task Ex4_AsyncLock_wait_can_be_cancelled()
    {
        var asyncLock = new AsyncLock();
        using var held = await asyncLock.AcquireAsync();
        using var cts = new CancellationTokenSource();

        var waiting = asyncLock.AcquireAsync(cts.Token);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting.WaitAsync(Patience));
    }

    private static async IAsyncEnumerable<int> Numbers(int count, [EnumeratorCancellation] CancellationToken ct = default)
    {
        for (var i = 1; i <= count; i++)
        {
            await Task.Yield();
            ct.ThrowIfCancellationRequested();
            yield return i;
        }
    }

    private static async Task<List<T>> Collect<T>(IAsyncEnumerable<T> stream)
    {
        var items = new List<T>();
        await foreach (var item in stream) items.Add(item);
        return items;
    }

    [Fact]
    public async Task Ex5_Every_item_is_processed_exactly_once()
    {
        var results = await Collect(Pipeline.ProcessAsync(Numbers(200), 4, async (n, ct) =>
        {
            await Task.Yield();
            return n * 2;
        })).WaitAsync(Patience);

        Assert.Equal(Enumerable.Range(1, 200).Select(n => n * 2), results.Order());
    }

    [Fact]
    public async Task Ex5_Uses_the_workers_but_no_more()
    {
        var allBusy = new CountdownEvent(3);
        int running = 0, peak = 0;

        var results = await Collect(Pipeline.ProcessAsync(Numbers(30), 3, async (n, ct) =>
        {
            var now = Interlocked.Increment(ref running);
            lock (allBusy) peak = Math.Max(peak, now);
            if (n <= 3) { allBusy.Signal(); await Task.Run(() => allBusy.Wait(Patience), ct); }   // first three must overlap
            await Task.Delay(2, ct);
            Interlocked.Decrement(ref running);
            return n;
        })).WaitAsync(Patience);

        Assert.Equal(30, results.Count);
        Assert.Equal(3, peak);
    }

    [Fact]
    public async Task Ex5_Results_stream_out_while_the_source_is_still_producing()
    {
        var firstResultSeen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async IAsyncEnumerable<int> SlowSource()
        {
            yield return 1;
            await firstResultSeen.Task;   // the source refuses to continue until a result came out
            yield return 2;
        }

        var consume = Task.Run(async () =>
        {
            var seen = new List<int>();
            await foreach (var result in Pipeline.ProcessAsync(SlowSource(), 2, (n, _) => Task.FromResult(n)))
            {
                seen.Add(result);
                firstResultSeen.TrySetResult();
            }
            return seen;
        });

        var all = await consume.WaitAsync(Patience);   // times out if you buffered the whole input first
        Assert.Equal([1, 2], all.Order());
    }

    [Fact]
    public async Task Ex5_A_failing_transform_reaches_the_consumer()
    {
        var stream = Pipeline.ProcessAsync<int, int>(Numbers(50), 4, (n, _) =>
            n == 7 ? throw new InvalidOperationException("seven") : Task.FromResult(n));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Collect(stream).WaitAsync(Patience));
        Assert.Equal("seven", ex.Message);
    }

    [Fact]
    public async Task Ex5_Stopping_early_stops_the_work()
    {
        var started = 0;

        await foreach (var _ in Pipeline.ProcessAsync(Numbers(100_000), 2, async (n, ct) =>
        {
            Interlocked.Increment(ref started);
            await Task.Delay(1, ct);
            return n;
        }))
        {
            break;   // consumer walks away after the first result
        }

        var afterBreak = Volatile.Read(ref started);
        await Task.Delay(100);

        Assert.InRange(Volatile.Read(ref started), afterBreak, afterBreak + 2);   // nothing keeps chewing through the source
    }
}

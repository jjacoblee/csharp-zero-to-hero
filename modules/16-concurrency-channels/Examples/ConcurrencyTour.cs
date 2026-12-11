using System.Collections.Concurrent;
using System.Threading.Channels;

namespace M16.Concurrency.Examples;

public class ConcurrencyTour
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    [Fact]
    public void Plus_plus_is_not_atomic()
    {
        // JavaScript never shows you this bug: one thread, so `count++` cannot be interrupted.
        // Here it is read-add-write on several cores at once, and updates get lost.
        int unsafeCount = 0, safeCount = 0;

        Parallel.For(0, 200_000, _ =>
        {
            unsafeCount++;                          // data race
            Interlocked.Increment(ref safeCount);   // atomic CPU instruction
        });

        Assert.Equal(200_000, safeCount);
        Assert.True(unsafeCount <= 200_000);        // usually noticeably less; never more
    }

    [Fact]
    public void Lock_protects_an_invariant_that_spans_several_fields()
    {
        var gate = new Lock();                      // C# 13 / .NET 9: a dedicated lock type (was: lock on an object)
        int balance = 100, withdrawals = 0;

        Parallel.For(0, 1_000, _ =>
        {
            lock (gate)                             // one thread at a time; check-then-act is safe inside
            {
                if (balance >= 1)
                {
                    balance -= 1;
                    withdrawals++;
                }
            }
        });

        Assert.Equal((0, 100), (balance, withdrawals));
    }

    [Fact]
    public void ConcurrentDictionary_operations_are_atomic_one_at_a_time()
    {
        var hits = new ConcurrentDictionary<string, int>();

        Parallel.For(0, 10_000, i => hits.AddOrUpdate(i % 2 == 0 ? "even" : "odd", 1, (_, current) => current + 1));

        Assert.Equal(5_000, hits["even"]);
        Assert.Equal(5_000, hits["odd"]);
    }

    [Fact]
    public void GetOrAdd_may_run_your_factory_more_than_once()
    {
        // The dictionary is thread-safe; your factory is called OUTSIDE its lock. Two threads that
        // miss at the same moment both run it, and one result is thrown away.
        var cache = new ConcurrentDictionary<string, Guid>();
        var bothInside = new Barrier(2);
        var factoryRuns = 0;

        Guid Load(string _)
        {
            Interlocked.Increment(ref factoryRuns);
            bothInside.SignalAndWait(Patience);     // hold both threads inside the factory
            return Guid.NewGuid();
        }

        Guid a = default, b = default;
        Parallel.Invoke(() => a = cache.GetOrAdd("key", Load), () => b = cache.GetOrAdd("key", Load));

        Assert.Equal(2, factoryRuns);               // expensive work done twice (exercise 3 fixes this)
        Assert.Equal(a, b);                         // ...but both callers see the single stored value
    }

    [Fact]
    public async Task SemaphoreSlim_is_the_lock_you_can_await_inside()
    {
        // `lock` cannot contain `await` (compile error): the continuation may resume on another thread.
        var gate = new SemaphoreSlim(1, 1);
        int inside = 0, peak = 0;

        await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ =>
        {
            await gate.WaitAsync();
            try
            {
                peak = Math.Max(peak, ++inside);
                await Task.Delay(1);
                inside--;
            }
            finally
            {
                gate.Release();
            }
        }));

        Assert.Equal(1, peak);
    }

    [Fact]
    public async Task Parallel_ForEachAsync_is_a_throttled_async_loop()
    {
        var results = new ConcurrentBag<int>();
        int running = 0, peak = 0;

        await Parallel.ForEachAsync(Enumerable.Range(1, 40), new ParallelOptions { MaxDegreeOfParallelism = 4 }, async (n, ct) =>
        {
            var now = Interlocked.Increment(ref running);
            InterlockedMax(ref peak, now);
            await Task.Delay(2, ct);
            results.Add(n * n);
            Interlocked.Decrement(ref running);
        });

        Assert.Equal(40, results.Count);
        Assert.InRange(peak, 1, 4);
    }

    [Fact]
    public async Task Channels_connect_producers_and_consumers()
    {
        var channel = Channel.CreateBounded<int>(capacity: 2);   // bounded = backpressure

        var producer = Task.Run(async () =>
        {
            for (var i = 1; i <= 10; i++) await channel.Writer.WriteAsync(i);   // waits when the buffer is full
            channel.Writer.Complete();                                         // "no more items"
        });

        var sum = 0;
        await foreach (var item in channel.Reader.ReadAllAsync()) sum += item; // ends when completed and drained

        await producer;
        Assert.Equal(55, sum);
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int seen;
        while (value > (seen = Volatile.Read(ref target)) && Interlocked.CompareExchange(ref target, value, seen) != seen) { }
    }
}

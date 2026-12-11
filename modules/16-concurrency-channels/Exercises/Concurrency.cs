using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace M16.Concurrency.Exercises;

// EXERCISE 1: A lock-free counter. Any number of threads may call Increment/Add at once and no
//   update may be lost. Use Interlocked, not lock.
public sealed class HitCounter
{
    private long _value;

    public long Value
    {
        get
        {
            throw new NotImplementedException("TODO");
        }
    }

    public void Increment()
    {
        throw new NotImplementedException("TODO");
    }

    public void Add(long amount)
    {
        throw new NotImplementedException("TODO");
    }
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 2: Invariants under concurrency.
//   a) Deposit / TryWithdraw are thread-safe. TryWithdraw returns false, changing nothing, if the
//      balance is too low: the balance must NEVER go negative, however many threads hammer it.
//   b) Transfer moves money atomically (no observer can see it in neither or both accounts... and
//      the total is always conserved), returns false if `from` cannot cover it, and must not
//      DEADLOCK when A->B and B->A transfers run at the same time.
//      Hint: always take the two locks in the same global order (for example by Id).
// ---------------------------------------------------------------------------------------------
public sealed class BankAccount(int id, decimal openingBalance)
{
    private readonly Lock _gate = new();
    private decimal _balance = openingBalance;

    public int Id { get; } = id;

    public decimal Balance
    {
        get { lock (_gate) return _balance; }
    }

    public void Deposit(decimal amount)
    {
        throw new NotImplementedException("TODO");
    }

    public bool TryWithdraw(decimal amount)
    {
        throw new NotImplementedException("TODO");
    }

    public static bool Transfer(BankAccount from, BankAccount to, decimal amount)
    {
        throw new NotImplementedException("TODO");
    }
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 3: A cache that loads each key ONCE, even when 50 callers ask at the same moment
//   (the "cache stampede" problem; see GetOrAdd_may_run_your_factory_more_than_once).
//   - concurrent callers for the same key share one factory invocation and one result
//   - a FAILED load is not cached: the exception reaches the callers waiting on it, and the next
//     call runs the factory again
//   Hint: ConcurrentDictionary<TKey, Lazy<Task<TValue>>>.
// ---------------------------------------------------------------------------------------------
public sealed class AsyncCache<TKey, TValue> where TKey : notnull
{
    // TODO: field

    public async Task<TValue> GetOrAddAsync(TKey key, Func<TKey, Task<TValue>> factory)
    {
        await Task.CompletedTask;
        throw new NotImplementedException("TODO");
    }
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 4: An async-compatible mutex.
//     using (await asyncLock.AcquireAsync(ct)) { ...code that awaits... }
//   - only one holder at a time; others wait asynchronously (no blocked threads)
//   - disposing the returned handle releases the lock; disposing it twice must not release twice
//   - a cancelled wait throws OperationCanceledException and does not take the lock
//   Hint: SemaphoreSlim(1, 1) and a small IDisposable.
// ---------------------------------------------------------------------------------------------
public sealed class AsyncLock
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public async Task<IDisposable> AcquireAsync(CancellationToken ct = default)
    {
        await Task.CompletedTask;
        throw new NotImplementedException("TODO");
    }

    // TODO: a private IDisposable that releases _semaphore exactly once
}

public static class Pipeline
{
    // EXERCISE 5: A streaming worker pool. Read items from `source`, run `transform` on up to
    //   `workers` of them concurrently, and yield results AS THEY COMPLETE (order does not matter).
    //   - streaming: results must flow out while the source is still producing; do not buffer
    //     the whole input or the whole output
    //   - never more than `workers` transforms in flight
    //   - an exception from `transform` (or from the source) reaches the consumer
    //   - if the consumer stops early, or `ct` is cancelled, the background work stops
    //   Hints: a bounded Channel<TOut> for results, Parallel.ForEachAsync (it accepts an
    //   IAsyncEnumerable) or N worker tasks reading from an input channel, and
    //   Writer.Complete(exception) to pass a failure to the reader.
    public static async IAsyncEnumerable<TOut> ProcessAsync<TIn, TOut>(
        IAsyncEnumerable<TIn> source,
        int workers,
        Func<TIn, CancellationToken, Task<TOut>> transform,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await Task.CompletedTask;
        throw new NotImplementedException("TODO");
#pragma warning disable CS0162 // keeps this an iterator method until you write the real one
        yield break;
#pragma warning restore CS0162
    }
}

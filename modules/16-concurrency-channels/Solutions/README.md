# Solutions explained · 16 · Concurrency: locks, atomics and channels

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### HitCounter

*Two threads call Increment() at the same moment*

![Line-by-line walkthrough of HitCounter](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
public sealed class HitCounter
{
    private long _value;

    public long Value
    {
        get
        {
            return Interlocked.Read(ref _value);
        }
    }

    public void Increment()
    {
        Interlocked.Increment(ref _value);
    }

    public void Add(long amount)
    {
        Interlocked.Add(ref _value, amount);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | One shared number, touched by many threads. | `_value = 5` |
| 15 | A plain _value++ is THREE steps: read, add, write. Two threads can both read 5 and both write 6. | `_value++ :  5 -> 6   (one hit lost)` |
| 15 | Interlocked.Increment does all three as ONE indivisible processor instruction. | `thread A: 5 -> 6`<br>`thread B: 6 -> 7` |
| 20 | Add is the same idea for any amount. | `Add(10): 7 -> 17` |
| 9 | Even READING a 64-bit number is not atomic on a 32-bit processor. Interlocked.Read makes it safe everywhere. | `Value = 17` |

**Why it is written this way**

- For a single number, `Interlocked` is the lightest correct tool: no lock object, no waiting, no chance of deadlock.
- It only protects **one** operation on **one** variable. As soon as two values must change together (exercise 2), you need a lock.
- `volatile` is not enough here: it makes reads fresh but does not make `++` atomic.

## Exercise 2

### BankAccount: one account

*Traced with balance = 100 and two threads withdrawing 80*

![Line-by-line walkthrough of BankAccount: one account](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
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
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        lock (_gate) _balance += amount;
    }

    public bool TryWithdraw(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        lock (_gate)
        {
            if (_balance < amount) return false;
            _balance -= amount;
            return true;
        }
    }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | One private lock object per account. Only one thread at a time can be inside lock (_gate). | `balance = 100` |
| 10 | Even reading takes the lock: decimal is 16 bytes and could be read half-written. |  |
| 16 | Deposit: validate outside, change inside. |  |
| 22 | TryWithdraw: thread A enters. Thread B arrives and must wait at the door. | `A: inside`<br>`B: waiting` |
| 24 | A checks and withdraws. The check and the change form ONE unit. | `A: 100 >= 80, balance = 20` |
| 24 | Now B gets in, and sees the new balance. | `B: 20 < 80  -> false`<br>`balance = 20` |

**Why it is written this way**

- The bug a lock prevents is *check-then-act*: both threads see 100, both decide "enough", both subtract, and the balance is −60. The rule "never negative" holds only if check and change cannot be interleaved.
- The lock object is private. Locking on `this` or on a public object lets outside code take the same lock and cause deadlocks.
- `System.Threading.Lock` (.NET 9+) is the dedicated lock type; older code locks on a plain `object`.

### BankAccount.Transfer: two locks

*Traced with Transfer(A→B) and Transfer(B→A) running at the same time*

![Line-by-line walkthrough of BankAccount.Transfer: two locks](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
public static bool Transfer(BankAccount from, BankAccount to, decimal amount)
{
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
    if (ReferenceEquals(from, to)) return from.Balance >= amount;

    var (first, second) = from.Id < to.Id ? (from, to) : (to, from);

    lock (first._gate)
    {
        lock (second._gate)
        {
            if (from._balance < amount) return false;
            from._balance -= amount;
            to._balance += amount;
            return true;
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Same account on both sides: nothing to move, and locking it twice is pointless. | `from != to` |
| 6 | The key line. Decide the lock ORDER by account id, not by direction of the transfer. | `A.Id = 1, B.Id = 2`<br>`first = A, second = B  (for BOTH transfers)` |
| 8 | Both threads try A first. One gets it, the other waits. Nobody holds B while waiting for A. | `thread 1: holds A`<br>`thread 2: waits for A` |
| 10 | The winner takes B as well. | `thread 1: holds A and B` |
| 12 | Inside both locks the two balances can be checked and changed as one unit. | `A: 100 -> 70`<br>`B: 50 -> 80` |
| 15 | Leaving the blocks releases B, then A. Now thread 2 proceeds. | `thread 2: holds A ...` |

**Why it is written this way**

- If each transfer locked `from` then `to`, thread 1 would hold A and want B while thread 2 holds B and wants A. Both wait forever: a **deadlock**. A single global order makes that cycle impossible.
- The total of both balances is the same before and after, and no other thread can ever observe the money "in flight".
- Never do slow work, and never `await`, while holding a lock.

## Exercise 3

### AsyncCache

*Traced with 50 callers asking for key "user:7" at the same moment*

![Line-by-line walkthrough of AsyncCache](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public sealed class AsyncCache<TKey, TValue> where TKey : notnull
{
    private readonly ConcurrentDictionary<TKey, Lazy<Task<TValue>>> _entries = new();

    public async Task<TValue> GetOrAddAsync(TKey key, Func<TKey, Task<TValue>> factory)
    {
        var entry = _entries.GetOrAdd(key, k => new Lazy<Task<TValue>>(() => factory(k)));

        try
        {
            return await entry.Value;
        }
        catch
        {
            _entries.TryRemove(new KeyValuePair<TKey, Lazy<Task<TValue>>>(key,
                entry)); // only if still this entry
            throw;
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The dictionary does not store values. It stores a LAZY TASK: a promise that is started at most once. | `_entries = { }` |
| 7 | All 50 callers call GetOrAdd. Several Lazy objects may be created, but only ONE is stored and all get that one. | `_entries = { "user:7": Lazy }` |
| 11 | The first .Value starts the factory. The other 49 get the SAME task. | `factory calls: 1`<br>`50 callers awaiting one task` |
| 11 | The load finishes; everyone receives the same result. Later callers get it instantly. | `factory calls: 1`<br>`value = Ada` |
| 15 | If the load FAILED, remove the entry so that the next caller tries again... | `(on failure) entry removed` |
| 17 | ...and let the waiting callers see the exception. | `(on failure) exception to callers` |

**Why it is written this way**

- `ConcurrentDictionary.GetOrAdd` may run its value factory more than once under contention. Wrapping in `Lazy` makes those extra objects harmless: creating a `Lazy` does nothing, and only the stored one is ever started.
- Caching the **task** rather than the value is what lets concurrent callers share one load in flight. This prevents a *cache stampede* when a popular key expires.
- Removing only if the entry is still the same one avoids deleting a newer, healthy entry created by a retry.

## Exercise 4

### AsyncLock

*Traced with two async callers*

![Line-by-line walkthrough of AsyncLock](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public sealed class AsyncLock
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public async Task<IDisposable> AcquireAsync(CancellationToken ct = default)
    {
        await _semaphore.WaitAsync(ct);
        return new Releaser(_semaphore);
    }

    private sealed class Releaser(SemaphoreSlim semaphore) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0) semaphore.Release();
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A semaphore with ONE permit behaves like a lock, and unlike 'lock' it can be awaited. | `permits = 1` |
| 7 | Caller A takes the permit. | `permits = 0`<br>`A: inside` |
| 8 | A receives a small disposable object. Disposing it gives the permit back. | `A holds a Releaser` |
| 7 | Caller B waits, WITHOUT blocking a thread: its method is simply paused. | `B: awaiting (no thread used)` |
| 17 | A's 'using' block ends: Dispose runs. Exchange sets the flag to 1 and tells whether it was 0 before. | `_released: 0 -> 1`<br>`Release()  permits = 1` |
| 7 | B continues. | `permits = 0`<br>`B: inside` |
| 17 | A second Dispose finds the flag already 1 and does nothing. | `double Dispose: ignored` |

**Why it is written this way**

- The `lock` statement cannot contain `await`: a lock belongs to a thread, and after an await the method may continue on a different one.
- Returning an `IDisposable` lets callers write `using (await asyncLock.AcquireAsync())`, so the permit is released even when an exception is thrown.
- Guarding `Dispose` against a second call matters: releasing twice would create a second permit and let two callers in at once.

## Exercise 5

### ProcessAsync: the producing half

*Traced with workers = 3*

![Line-by-line walkthrough of ProcessAsync: the producing half](../media/sol5a.gif)

<sub>[Open as a video](../media/sol5a.mp4) to pause on any step.</sub>

```csharp
public static async IAsyncEnumerable<TOut> ProcessAsync<TIn, TOut>(
    IAsyncEnumerable<TIn> source,
    int workers,
    Func<TIn, CancellationToken, Task<TOut>> transform,
    [EnumeratorCancellation] CancellationToken ct = default)
{
    ArgumentOutOfRangeException.ThrowIfLessThan(workers, 1);

    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    var results = Channel.CreateBounded<TOut>(workers);

    var pump = Task.Run(async () =>
    {
        try
        {
            var options = new ParallelOptions { MaxDegreeOfParallelism = workers,
                CancellationToken = cts.Token };
            await Parallel.ForEachAsync(source, options, async (item, token) =>
            {
                var result = await transform(item, token);
                await results.Writer.WriteAsync(result, token);
            });
            results.Writer.Complete();
        }
        catch (Exception ex)
        {
            results.Writer.Complete(ex);   // the reader's next read throws this
        }
    });
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | Input is a stream, output is a stream: results are handed out as they become ready. |  |
| 9 | A cancellation source of our own, linked to the caller's token. It lets US stop the workers too. | `cts: linked to ct` |
| 10 | A small bounded channel between the workers and the consumer. | `results: capacity 3` |
| 12 | The 'pump' runs in the background while this method goes on to read results. | `pump started` |
| 18 | ForEachAsync pulls items from the source and runs up to 3 transforms at once. | `in flight: 3 of 3` |
| 20 | Each worker transforms an item... |  |
| 21 | ...and writes the result. If the consumer is slow the channel is full and the worker WAITS: backpressure. | `results = [r2, r1, r3]  (full)` |
| 23 | Source exhausted: complete the channel, so the reader's loop ends. | `channel completed` |
| 27 | A failure is passed THROUGH the channel: the reader's next read throws it. | `(on failure) completed with error` |

**Why it is written this way**

- `Parallel.ForEachAsync` gives bounded concurrency for async work in one call: no manual task list, no semaphore.
- The bounded channel stops fast workers from piling up results in memory when the consumer is slow.
- Results arrive in completion order, not input order. That is the price of streaming; keeping order would mean holding finished results back.

### ProcessAsync: the consuming half

*What the caller's  await foreach  sees*

![Line-by-line walkthrough of ProcessAsync: the consuming half](../media/sol5b.gif)

<sub>[Open as a video](../media/sol5b.mp4) to pause on any step.</sub>

```csharp
    try
    {
        await foreach (var result in results.Reader.ReadAllAsync(ct))
        {
            yield return result;
        }
    }
    finally
    {
        cts.Cancel();   // consumer left early or we are done: stop the pump either way
        await pump;     // never throws: it reports through the channel
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Read results from the channel as they arrive... | `r2` |
| 5 | ...and hand each one to the caller immediately. The method pauses here until the caller asks for more. | `caller received r2, r1` |
| 8 | The finally block runs when all results are done, when a transform failed, AND when the caller stops early. | `caller did 'break'` |
| 10 | Cancel our own token: workers still running are told to stop. | `workers cancelled` |
| 11 | Wait for the pump to finish, so no work is left running in the background. | `pump finished`<br>`nothing left behind` |

**Why it is written this way**

- An async iterator's `finally` is the one place guaranteed to run however the consumer leaves the loop. Without it, an early `break` would leave three workers running with nobody listening.
- `await pump` cannot throw, because the pump reports every failure through the channel. That keeps the error path single and predictable.
- `[EnumeratorCancellation]` connects a token passed via `WithCancellation(...)` to the `ct` parameter.

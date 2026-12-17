# 16 · Concurrency: locks, atomics and channels

**Level:** expert · **Time:** 3 hours · **Prerequisites:** 04, 14

<!-- real-world:start -->
## Real-world example

**The situation.** The part counter on the dashboard is two to five parts short of the PLC at the
end of every shift. Nobody can reproduce it at a desk.

**What goes wrong.** Two threads run `count += 1` on the same field. That is a read, an add and a
write, and when two of them interleave, one increment is lost. Someone adds `lock` everywhere, and a
month later two locks taken in opposite order freeze the service.

**The solved pattern.** **Don't share if you can avoid it; if you must, use the right tool.** Pass
work through a `Channel` so one thread owns the data. For a single counter, `Interlocked` makes the
add one step. For several fields that change together, a short `lock`. For async code, a
`SemaphoreSlim`. Exercise 1 is the counter, 2 a lock around a balance, 3 and 4 the async versions,
and 5 a pipeline of channels. Module 30 applies this to machines and screens.

**Interview version:** "What is a deadlock? Name the four conditions for one."
**Job version:** a part counter that matches the PLC at the end of every shift.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

A modern server runs many things **at the same time**: several CPU cores, hundreds of requests in
flight. Usually each request works on its own data and nothing special is needed. The trouble
starts when two of them touch the **same** data at the same moment.

### The problem: a race condition

`count++` looks like one step. For the CPU it is three: read the value, add one, write it back.
Two threads can interleave:

```mermaid
sequenceDiagram
    participant A as Thread A
    participant V as count (starts at 5)
    participant B as Thread B
    A->>V: read: 5
    B->>V: read: 5
    A->>V: write: 6
    B->>V: write: 6
    Note over V: should be 7, is 6. One update was lost.
```

This is a **race condition**: the result depends on timing. It is the worst kind of bug, because
it passes every test on your machine and fails once a week in production.

### The tools, from lightest to heaviest

| Tool | What it does | Use it for |
| --- | --- | --- |
| `Interlocked` | makes one small operation (add, swap) indivisible | counters, flags |
| `lock` | only one thread at a time may run a block of code | protecting several fields that must change together |
| `SemaphoreSlim` | like a lock, but you can `await` while waiting and while holding | protecting code that contains `await` |
| `ConcurrentDictionary` | a dictionary that is safe to share | caches, lookups |
| `Channel<T>` | a queue between threads | handing work from producers to consumers |

The best tool is not on the list: **do not share**. Data that only one thread touches, or that
never changes after it is created, needs no protection at all.

### The second problem: deadlock

Locks solve races and introduce a new failure. If thread A holds lock 1 and waits for lock 2,
while thread B holds lock 2 and waits for lock 1, both wait forever.

```mermaid
flowchart LR
    A["Thread A"] -- holds --> L1["Lock 1"]
    B["Thread B"] -- holds --> L2["Lock 2"]
    A -. waits for .-> L2
    B -. waits for .-> L1
```

The classic cure is **lock ordering**: everyone takes locks in the same agreed order (for example
lowest id first). Then the circle cannot form.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **thread** | one independent line of execution; a process has many |
| **shared state** | data that more than one thread can reach |
| **race condition** | a bug whose appearance depends on timing |
| **atomic** | indivisible: nobody can observe it half done |
| **critical section** | code that only one thread may run at a time |
| **invariant** | a rule that must always hold, e.g. "the balance is never negative" |
| **deadlock** | two parties each waiting for what the other holds |
| **thread-safe** | correct even when called from many threads at once |
| **mutex** | "mutual exclusion": a lock |
| **semaphore** | a lock with N permits instead of one |
| **backpressure** | slowing producers down when consumers cannot keep up |
| **cache stampede** | many callers recomputing the same missing cache entry at once |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> `lock`, `Interlocked`, `SemaphoreSlim`, `ConcurrentDictionary`, `Lazy<T>` and `Task` are
> identical. `System.Threading.Channels` is a NuGet package on Framework; older code uses
> `BlockingCollection<T>` or TPL Dataflow for the same job. The `System.Threading.Lock` type and
> `Parallel.ForEachAsync` do not exist.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

This is the module with no TypeScript column. Node gives you concurrency (many things in
progress) without parallelism (many things executing at the same instant), so shared state is
safe by construction. An ASP.NET Core app handles requests **in parallel on many threads**. Any
state reachable from two requests, a singleton's field, a static, a cache, is shared memory, and
shared mutable memory needs a strategy.

## The strategies, best first

1. **Don't share.** Scoped services, local variables, per-request state. Most code needs nothing else.
2. **Share immutable data.** Records, `ImmutableArray<T>`, `FrozenDictionary<K, V>`. Replace the
   whole reference atomically when it changes.
3. **Use a concurrent collection.** `ConcurrentDictionary`, `ConcurrentQueue`, `Channel<T>`.
4. **Atomic operations.** `Interlocked.Increment / Add / CompareExchange` for single values.
5. **Locks.** `lock` for synchronous critical sections, `SemaphoreSlim` when you must `await` inside.

## What goes wrong

| Bug | What it looks like | Cure |
| --- | --- | --- |
| **Race condition** | `count++`, check-then-act (`if (!dict.ContainsKey(k)) dict.Add(k, v)`) | atomics, a lock, or the collection's atomic method (`TryAdd`, `GetOrAdd`) |
| **Deadlock** | two threads each hold one lock and wait for the other | one global lock order; hold locks briefly; never call unknown code under a lock |
| **Async deadlock / starvation** | `.Result` / `.Wait()` on a task | async all the way (module 04) |
| **Cache stampede** | 50 requests miss the cache and all run the expensive load | share one in-flight `Task` per key (exercise 3) |
| **Torn invariant** | two fields updated separately, a reader sees one new and one old | one lock around both, or one immutable object swapped atomically |

None of these fail reliably. They pass every test on your laptop and corrupt data on a 64-core
server under load. You find them by reasoning, in code review, which is why this is senior territory.

## Locks

```csharp
private readonly Lock _gate = new();      // System.Threading.Lock, C# 13 / .NET 9+

lock (_gate) { _balance -= amount; }      // synchronous only: `await` inside a lock is a compile error

private readonly SemaphoreSlim _mutex = new(1, 1);

await _mutex.WaitAsync(ct);               // the async-compatible mutex
try { await SaveAsync(ct); }
finally { _mutex.Release(); }
```

Rules: lock on a private object you own (never `this`, a `Type` or a string), keep the critical
section tiny, do no I/O inside, and always release in `finally`.

## `ConcurrentDictionary` is not magic

Each method is atomic; sequences of methods are not, and delegates passed to `GetOrAdd` /
`AddOrUpdate` run **outside** the internal lock and may run more than once. For expensive
factories store `Lazy<T>` or `Lazy<Task<T>>` as the value. (For real caching, `HybridCache` in
.NET 9+ has stampede protection built in.)

## Channels

`Channel<T>` is a thread-safe async queue: the standard way to hand work between threads without
sharing anything else. Bounded channels add backpressure. They replace most hand-written
`lock` + `Queue<T>` + signalling code.

```csharp
var channel = Channel.CreateBounded<Job>(100);
await channel.Writer.WriteAsync(job, ct);                      // producers
await foreach (var job in channel.Reader.ReadAllAsync(ct)) { } // consumers (one or many)
channel.Writer.Complete();                                     // ends the consumers' loops
```

## Parallel loops

```csharp
await Parallel.ForEachAsync(urls, new ParallelOptions { MaxDegreeOfParallelism = 8 }, async (url, ct) => { ... }); // async I/O, throttled
Parallel.For(0, n, i => { ... });   // CPU-bound work across cores
```

## Run it

```bash
dotnet test --project modules/16-concurrency-channels --filter-namespace "*.Examples"
dotnet test --project modules/16-concurrency-channels --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Concurrency.cs`. The tests hammer your code from many threads at once, thousands of times, to make timing bugs show up. A test that passes once can still be hiding a race: the reasoning in each exercise matters more than the green tick.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `HitCounter`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

A counter that many threads increase at the same time. However many threads call it at once, no update may be lost: 300,000 additions must give exactly 300,000.

**New ideas you will use**

- `Interlocked.Increment(ref field)` does read-add-write as one indivisible CPU operation.
- Reading a 64-bit number also needs care on some machines: use `Interlocked.Read(ref field)`.

**A plan in plain words**

1. A private `long _value` field.
2. `Increment`: `Interlocked.Increment(ref _value);`
3. `Add(amount)`: `Interlocked.Add(ref _value, amount);`
4. `Value`: `Interlocked.Read(ref _value)`.

<details>
<summary>Hint 1</summary>

`ref` passes the field itself, not a copy of its value. That is what lets `Interlocked` change it in place.

</details>

**Common mistakes**

- `_value++`. Run the test a few times: it loses updates, and by a different amount each run.

**Check it:** `make test M=16 EX=1` &nbsp;·&nbsp; Windows: `.\course test 16 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `BankAccount`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

A bank account that stays correct under heavy concurrent use. Part a: deposits and withdrawals, where the balance may never drop below zero. Part b: transfers between two accounts that never lose or invent money and never deadlock.

**New ideas you will use**

- "Check the balance, then subtract" must happen as one unit. Put both inside the same `lock`.
- `private readonly Lock _gate = new();` is the lock object. `lock (_gate) { ... }` lets one thread in at a time.
- A transfer needs **both** accounts' locks. To avoid a deadlock, always take the lock of the account with the lower `Id` first, whichever direction the money flows.

**A plan in plain words**

1. `Balance`, `Deposit`, `TryWithdraw`: each takes the lock. `TryWithdraw` returns `false` without changing anything if the balance is too low.
2. `Transfer`: work out `first` and `second` by comparing ids.
3. `lock (first._gate) { lock (second._gate) { check, subtract from `from`, add to `to` } }`.

<details>
<summary>Hint 1</summary>

`var (first, second) = from.Id < to.Id ? (from, to) : (to, from);`

</details>

<details>
<summary>Hint 2</summary>

A method of `BankAccount` can read the private fields of **another** `BankAccount` object. That is why `Transfer` is a static method of the class.

</details>

**Common mistakes**

- Implementing `Transfer` as `from.TryWithdraw(x)` followed by `to.Deposit(x)`. Between the two calls the money is in neither account, and an observer summing all balances sees it missing.
- Locking `from` first, then `to`. Two opposite transfers deadlock. The test for it simply never finishes.

**Check it:** `make test M=16 EX=2` &nbsp;·&nbsp; Windows: `.\course test 16 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `AsyncCache`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

A cache for values that are slow to load. When many callers ask for the same missing key at the same moment, the loader must run only once and everyone gets that one result. If loading fails, the failure must not stay in the cache.

**New ideas you will use**

- `ConcurrentDictionary.GetOrAdd(key, factory)` is thread-safe, but it may call your factory more than once when callers race. Only one result is kept.
- So do not store the value. Store a `Lazy<Task<TValue>>`: creating a `Lazy` is cheap and harmless, and a `Lazy` runs its own factory at most once.

**A plan in plain words**

1. Field: `ConcurrentDictionary<TKey, Lazy<Task<TValue>>>`.
2. `var entry = _entries.GetOrAdd(key, k => new Lazy<Task<TValue>>(() => factory(k)));`
3. `try { return await entry.Value; }`
4. `catch`: remove the entry from the dictionary, then `throw;`.

<details>
<summary>Hint 1</summary>

`_entries.TryRemove(new KeyValuePair<TKey, Lazy<Task<TValue>>>(key, entry))` removes the key only if it still holds **this** entry, so you cannot delete a newer, healthy one.

</details>

**Common mistakes**

- "Check if the key exists, otherwise load and add". Fifty callers all see "not there" and all load.
- Leaving a failed task in the cache. Every later caller gets the same old exception until the process restarts.

**Check it:** `make test M=16 EX=3` &nbsp;·&nbsp; Windows: `.\course test 16 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `AsyncLock`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

`lock` cannot contain `await`. Build a lock that can: `using (await asyncLock.AcquireAsync()) { ... await ... }`. One holder at a time; the others wait without blocking a thread.

**New ideas you will use**

- `new SemaphoreSlim(1, 1)` has one permit. `await WaitAsync(ct)` takes it, waiting asynchronously if needed. `Release()` gives it back.
- Return a small `IDisposable` whose `Dispose` releases the semaphore. The `using` statement then releases the lock automatically.

**A plan in plain words**

1. `await _semaphore.WaitAsync(ct);` then `return new Releaser(_semaphore);`
2. `Releaser.Dispose`: release, but only the first time it is called.

<details>
<summary>Hint 1</summary>

`if (Interlocked.Exchange(ref _released, 1) == 0) semaphore.Release();` sets the flag to 1 and tells you what it was before, in one indivisible step.

</details>

**Common mistakes**

- A plain `bool released` check. Two threads disposing at once can both see `false` and release twice, which lets two holders in.
- Creating the releaser before `WaitAsync` and returning it in a `finally`. If the wait is cancelled you would hand out a lock that was never taken.

**Check it:** `make test M=16 EX=4` &nbsp;·&nbsp; Windows: `.\course test 16 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `Pipeline.ProcessAsync`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

The capstone of this module. Take a stream of items, transform up to `workers` of them at the same time, and yield each result as soon as it is ready. Errors reach the consumer; if the consumer stops, the work stops.

**New ideas you will use**

- Two parts connected by a bounded channel. A background "pump" reads the source and runs the transforms, writing results into the channel. The method itself reads the channel and yields.
- `Parallel.ForEachAsync(source, options, body)` runs the body for each item with at most `MaxDegreeOfParallelism` at once, and accepts an async stream as input.
- `results.Writer.Complete()` tells the reader "no more items". `Complete(exception)` makes the reader's next read throw that exception.

**A plan in plain words**

1. Create a linked `CancellationTokenSource` from `ct`, and `Channel.CreateBounded<TOut>(workers)`.
2. Start the pump with `Task.Run`: `Parallel.ForEachAsync` over the source; in the body, transform and `WriteAsync` to the channel. Afterwards `Complete()`. In a `catch`, `Complete(ex)`.
3. `await foreach (var result in results.Reader.ReadAllAsync(ct)) yield return result;`
4. Wrap that loop in `try`/`finally`. In `finally`: cancel the linked source and `await pump`.

<details>
<summary>Hint 1</summary>

The `finally` of an iterator method runs when the consumer stops early (a `break` in their `await foreach`), which is exactly when you need to stop the pump.

</details>

<details>
<summary>Hint 2</summary>

This is the hardest exercise in the course. Reading the solution in `Solutions/Concurrency.cs` after a real attempt is a perfectly good way to learn it.

</details>

**Common mistakes**

- `await Task.WhenAll(source.Select(transform))`: no limit on concurrency, and nothing comes out until everything is finished.
- An unbounded channel: if the consumer is slow, all results pile up in memory.

**Check it:** `make test M=16 EX=5` &nbsp;·&nbsp; Windows: `.\course test 16 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- `List<T>`, `Dictionary<K, V>`, `HttpContext`, `DbContext` and most BCL types are **not**
  thread-safe. Concurrent writes to a `Dictionary` can loop forever.
- `static` mutable state in a web app is shared by every request. Treat every `static` field in a
  review as a question.
- `volatile` and `Volatile.Read/Write` are for visibility of a single field, not for compound operations.
- Prefer message passing (channels, actors, queues) to shared state when the design allows it.
- Reproduce suspected races with stress loops and many iterations; fix them by design, not by
  adding `Thread.Sleep`.
- In-process locks do nothing across multiple instances of your service. That needs the database
  (optimistic concurrency, module 10) or a distributed lock.

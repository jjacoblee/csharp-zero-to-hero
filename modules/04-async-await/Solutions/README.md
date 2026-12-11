# Solutions explained · 04 · async/await: `Task` vs `Promise`

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### RunAllAsync

*Traced with three jobs that each take one second*

![Line-by-line walkthrough of RunAllAsync](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
public static async Task<T[]> RunAllAsync<T>(IEnumerable<Func<Task<T>>> jobs)
{
    var tasks = jobs.Select(job => job()).ToArray(); // ToArray starts them all NOW
    return await Task.WhenAll(tasks);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | Each job is a Func<Task<T>>: a function that STARTS some work when it is called and returns its task. | `jobs = [jobA, jobB, jobC]`<br>`nothing is running yet` |
| 3 | Select(job => job()) calls each function. But Select is lazy: on its own it would call nothing. | `tasks = (a recipe, not yet run)` |
| 3 | ToArray forces the loop to happen now. All three jobs are started, one right after the other. | `tasks = [A running,`<br>`         B running,`<br>`         C running]` |
| 4 | WhenAll gives ONE task that completes when all of them have. await frees the thread meanwhile. | `waiting about 1 second`<br>`(not 3)` |
| 4 | The result is an array in the same order as the jobs, whichever finished first. | `result = [a, b, c]` |

**Why it is written this way**

- Starting and awaiting are two separate moments. Start everything first, await afterwards: that is what makes the work overlap.
- `foreach (var job in jobs) results.Add(await job());` would run them one after another: three seconds instead of one.
- Without `ToArray`, the tasks would be created lazily inside `WhenAll`. It works, but the explicit array makes the moment of starting visible and avoids starting twice if the sequence is enumerated again.

## Exercise 2

### WithTimeoutAsync

*Traced with an operation that takes 10 seconds and a timeout of 2 seconds*

![Line-by-line walkthrough of WithTimeoutAsync](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public static async Task<T> WithTimeoutAsync<T>(Func<CancellationToken, Task<T>> operation,
    TimeSpan timeout)
{
    using var cts = new CancellationTokenSource();
    var task = operation(cts.Token);
    try
    {
        return await task.WaitAsync(timeout);
    }
    catch (TimeoutException)
    {
        cts.Cancel(); // tell the abandoned work to stop,
            otherwise it keeps running in the background
        throw;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A CancellationTokenSource is the 'stop button'. Its Token is the wire that leads to the work. | `cts created`<br>`cancelled = false` |
| 4 | Start the operation and hand it the token, so it CAN be told to stop later. | `task = running (needs 10 s)` |
| 7 | WaitAsync waits for the task, but gives up with a TimeoutException after the timeout. | `waiting, limit 2 s` |
| 9 | Two seconds pass. We stopped WAITING, but the operation itself is still running in the background. | `TimeoutException`<br>`task = still running!` |
| 11 | So press the stop button. A well-behaved operation notices the token and ends. | `cancelled = true`<br>`task = stopping` |
| 12 | 'throw;' passes the same TimeoutException on to the caller, stack trace intact. | `caller sees TimeoutException` |
| 3 | 'using' disposes the source when the method ends, on every path. | `cts disposed` |

**Why it is written this way**

- A timeout without cancellation only hides the problem: the slow work keeps consuming a connection, memory or CPU after you stopped caring.
- `throw;` rethrows the original exception. `throw ex;` would reset its stack trace.
- If the operation finishes in time, line 7 returns its result and the `catch` never runs.

## Exercise 3

### RetryAsync

*Traced with maxAttempts = 3 and an operation that fails twice, then succeeds*

![Line-by-line walkthrough of RetryAsync](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public static async Task<T> RetryAsync<T>(Func<int, Task<T>> operation, int maxAttempts)
{
    ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);

    for (var attempt = 1; ; attempt++)
    {
        try
        {
            return await operation(attempt);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && attempt < maxAttempts)
        {
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Guard first: fewer than one attempt makes no sense. | `maxAttempts = 3` |
| 5 | A loop with no end condition. It can only be left by 'return' or by an exception. | `attempt = 1` |
| 9 | Attempt 1 throws. | `attempt = 1`<br>`operation throws` |
| 11 | The 'when' filter decides whether to catch: not a cancellation, and attempts are left? Yes. | `1 < 3: caught`<br>`loop again` |
| 9 | Attempt 2 throws as well, is caught the same way. | `attempt = 2`<br>`2 < 3: caught` |
| 9 | Attempt 3 succeeds: return leaves the loop and the method. | `attempt = 3`<br>`returns the result` |
| 11 | Had attempt 3 failed too: 3 < 3 is false, the filter says no, and the exception reaches the caller. | `attempt = 3`<br>`3 < 3: NOT caught` |

**Why it is written this way**

- An exception **filter** (`when`) runs before the catch. When it says no, the exception continues as if there were no `catch`, with its original stack trace.
- `OperationCanceledException` is excluded: if someone cancelled the work, retrying it is the opposite of what they asked for.
- The empty catch block is intentional here: all the logic is in the filter. In real code you would log the attempt and wait a little before retrying.

## Exercise 4

### MapConcurrentAsync

*Traced with 5 items and maxConcurrency = 2*

![Line-by-line walkthrough of MapConcurrentAsync](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public static async Task<TResult[]> MapConcurrentAsync<T, TResult>(
    IReadOnlyList<T> items, int maxConcurrency, Func<T, Task<TResult>> selector)
{
    ArgumentOutOfRangeException.ThrowIfLessThan(maxConcurrency, 1);
    using var gate = new SemaphoreSlim(maxConcurrency);

    var tasks = items.Select(async item =>
    {
        await gate.WaitAsync();
        try
        {
            return await selector(item);
        }
        finally
        {
            gate.Release();
        }
    }).ToArray();

    return await Task.WhenAll(tasks);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | A semaphore is a counter of free slots. Here: two. | `free slots = 2` |
| 7–18 | One async function per item is created, and ToArray starts all five at once... | `5 tasks started` |
| 9 | ...but each must take a slot first. Two get one immediately, three wait here without blocking a thread. | `free slots = 0`<br>`running: 1, 2`<br>`waiting: 3, 4, 5` |
| 12 | Only the two holders are doing the real work. | `in flight = 2` |
| 14–17 | When one finishes, 'finally' gives the slot back, even if the work threw. | `item 1 done`<br>`free slots = 1` |
| 9 | A waiting task takes the freed slot at once. | `free slots = 0`<br>`running: 2, 3` |
| 20 | WhenAll collects the results, in the order of the items. | `result = [r1, r2, r3, r4, r5]` |

**Why it is written this way**

- Starting everything and letting a semaphore hold most of it back is simpler than managing a queue of workers by hand.
- `try`/`finally` guarantees the slot is returned. If one failure leaked a slot, the method would get slower with every error and finally hang.
- `await gate.WaitAsync()` waits without occupying a thread. `gate.Wait()` would block one thread per waiting item.

## Exercise 5

### ReadAllPagesAsync

*Traced with page 1 = [a, b], page 2 = [c], page 3 = empty*

![Line-by-line walkthrough of ReadAllPagesAsync](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static async IAsyncEnumerable<T> ReadAllPagesAsync<T>(Func<int, Task<IReadOnlyList<T>>> fetchPage)
{
    for (var page = 1; ; page++)
    {
        var items = await fetchPage(page);
        if (items.Count == 0) yield break;

        foreach (var item in items)
        {
            yield return item;
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | IAsyncEnumerable<T>: a sequence whose items arrive over time. The caller reads it with 'await foreach'. | `nothing fetched yet` |
| 5 | The first page is fetched only when the caller asks for the first item. | `page = 1`<br>`items = [a, b]` |
| 10 | yield return hands one item to the caller and PAUSES here until the next one is requested. | `caller receives a`<br>`then b` |
| 5 | Page 1 is used up, so the loop fetches page 2. | `page = 2`<br>`items = [c]` |
| 10 | And hands out its item. | `caller receives c` |
| 5–6 | Page 3 is empty: yield break ends the sequence. The caller's loop finishes. | `page = 3`<br>`items = [ ]`<br>`done` |

**Why it is written this way**

- The caller sees a simple stream of items and never has to know that paging exists.
- It is lazy: if the caller stops after the first item (`break`), pages 2 and 3 are never requested.
- Collecting everything into a list first would hold all pages in memory and make the caller wait for the last page before seeing the first item.

## Exercise 6

### FirstSuccessfulAsync

*Traced with three tasks: A fails after 1 s, B succeeds after 2 s, C succeeds after 5 s*

![Line-by-line walkthrough of FirstSuccessfulAsync](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public static async Task<T> FirstSuccessfulAsync<T>(IEnumerable<Task<T>> tasks)
{
    var pending = tasks.ToList();
    if (pending.Count == 0) throw new ArgumentException("At least one task is required.",
        nameof(tasks));

    var errors = new List<Exception>();
    while (pending.Count > 0)
    {
        var finished = await Task.WhenAny(pending);
        pending.Remove(finished);

        if (finished.IsCompletedSuccessfully)
        {
            return finished.Result; // safe: already completed
        }

        errors.Add(finished.Exception?.InnerException ?? new TaskCanceledException(finished));
    }

    throw new AggregateException(errors);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–4 | Copy the tasks into a list we can remove from. No tasks at all is the caller's mistake. | `pending = [A, B, C]` |
| 6 | Failures are collected in case nobody succeeds. | `errors = [ ]` |
| 9 | WhenAny completes as soon as ONE task is finished, whether it succeeded or failed. | `finished = A (failed)` |
| 10 | Take it out of the list so the next WhenAny looks only at the others. | `pending = [B, C]` |
| 17 | A failed: remember its exception and go round again. | `errors = [A's error]` |
| 9 | Next to finish is B. | `finished = B (success)`<br>`pending = [C]` |
| 12–14 | B succeeded: its Result is ready, so reading it does not block. We have a winner. | `returns B's value`<br>`(C is not awaited)` |
| 20 | Only if EVERY task failed do we arrive here, and report all the errors together. | `AggregateException(errors)` |

**Why it is written this way**

- `Task.WhenAny` alone returns the first task to *finish*, which may be a failure. The loop is what turns that into the first to *succeed*.
- `.Result` is normally dangerous because it blocks. Here it is safe: `IsCompletedSuccessfully` proved the task is already done.
- Removing the finished task matters. Otherwise `WhenAny` would return the same finished task forever.

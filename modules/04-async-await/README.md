# 04 · async/await: `Task` vs `Promise`

**Level:** intermediate · **Time:** 2–3 hours · **Prerequisites:** 01–03

<!-- real-world:start -->
## Real-world example

**The situation.** The HMI screen reads 40 tags from the gateway every refresh. Each read takes 50
ms. The screen freezes for two seconds each time, and operators click buttons twice.

**What goes wrong.** The reads block the screen's thread. Someone "fixes" it with `.Result` inside
an async method, and now it deadlocks about once a day. Someone else starts all 40 reads at once
with no limit, and the gateway starts dropping connections. One read never answers, and the screen
waits for it forever.

**The solved pattern.** **Async all the way down, with limits.** Start independent reads together
and wait for all of them, but never more than a fixed number at a time. Give every call a timeout
and a way to cancel. Never block on a task. This is how every responsive screen and every web server
in .NET is written. Exercise 1 waits for many tasks, 2 adds a timeout, 3 retries, 4 limits how many
run at once, 5 reads page after page, and 6 takes the first answer that works.

**Interview version:** "Explain how the event loop works."
**Job version:** read 40 tags, at most 8 at a time, each with a two-second timeout, without freezing
the screen.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Some work is mostly **waiting**: for a database, a web service, a file. `async`/`await` lets a
program do something else while it waits, without you managing threads by hand.

Picture a cook with one pair of hands. Putting bread in the toaster and then staring at it until
it pops is wasteful. A good cook starts the toast, starts the eggs while the toast is toasting,
and comes back when the toaster pops. Nothing got faster. The **waiting overlapped**.

- A **`Task`** is a receipt for work that is under way. `Task<int>` is a receipt that will be
  worth an `int` when the work is done.
- **`await`** means "pause this method here until the receipt is ready, and let the thread go do
  other things meanwhile". When the result arrives, the method continues on the next line.
- A method that uses `await` must be marked **`async`** and returns a `Task`.

```mermaid
sequenceDiagram
    participant M as your method
    participant T as thread
    participant DB as database
    M->>DB: var task = QueryAsync()
    Note over M: await task (method pauses here)
    M-->>T: thread is free for other requests
    DB-->>M: result arrives
    Note over M: method continues after the await
```

**Cancellation** is how you tell running work to stop. You create a `CancellationTokenSource`
(the remote control), hand its `Token` (the receiver) to the work, and press `Cancel()` when you
no longer need the result. Work that is cancelled throws `OperationCanceledException`.

```mermaid
flowchart LR
    CTS["CancellationTokenSource<br/>(the remote control)"] -- ".Token" --> W["the work checks the token<br/>while it runs"]
    CTS -- ".Cancel()" --> X["work stops by throwing<br/>OperationCanceledException"]
```

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **synchronous** | do one thing, wait until it is finished, then do the next |
| **asynchronous** | start something, and be free to do other things until it finishes |
| **`Task` / `Task<T>`** | a receipt for work in progress; `Task<T>` will carry a result of type `T` |
| **`await`** | pause here until the task finishes, without blocking the thread |
| **concurrent** | several things in progress during the same period |
| **`Task.WhenAll`** | a task that finishes when **all** the given tasks have finished |
| **`Task.WhenAny`** | a task that finishes when **the first** of the given tasks finishes |
| **cancellation token** | a "please stop" signal that you pass into async methods |
| **timeout** | a limit on how long you are willing to wait |
| **semaphore** | a counter that lets only N things through at once |
| **async stream (`IAsyncEnumerable<T>`)** | a sequence whose items arrive over time; read it with `await foreach` |
| **thread** | a worker inside the process that executes code. Threads are limited, so do not make them wait idly |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> `async`/`await`, `Task`, `Task.WhenAll` and `CancellationToken` work the same. Three differences
> matter. First, classic ASP.NET, WinForms and WPF have a synchronization context, so blocking with
> `.Result` or `.Wait()` **deadlocks**; see [module 22](../22-dotnet-framework/README.md), exercise
> 4. Second, library code should use `ConfigureAwait(false)` on every `await`. Third,
> `IAsyncEnumerable` / `await foreach`, `ValueTask`, `Parallel.ForEachAsync`, `Task.WaitAsync` and
> `PeriodicTimer` are missing or need a NuGet package.

## The short version, for experienced developers

The keywords are the same and JavaScript borrowed them from C#, so 80% transfers directly. The
other 20% is where senior .NET developers earn their keep: **threads exist**, **cancellation is
explicit**, and **blocking on async code is a real way to take down a server**.

## TypeScript → C#

| TypeScript | C# |
| --- | --- |
| `Promise<T>` | `Task<T>` |
| `Promise<void>` | `Task` |
| `async function f(): Promise<T>` | `async Task<T> FAsync()` (the `Async` suffix is convention) |
| `Promise.all` | `Task.WhenAll` |
| `Promise.race` | `Task.WhenAny` (returns the winning *task*) |
| `Promise.any` | no built-in: exercise 6 |
| `Promise.allSettled` | `await Task.WhenAll(...)` in a `try`, then inspect each task's `Status` |
| `Promise.resolve(x)` | `Task.FromResult(x)` |
| `new Promise((res, rej) => ...)` | `TaskCompletionSource<T>` |
| `AbortController` / `AbortSignal` | `CancellationTokenSource` / `CancellationToken` |
| `setTimeout` promise | `Task.Delay(ms, ct)` |
| `async function*` / `for await` | `IAsyncEnumerable<T>` / `await foreach` |
| unhandled rejection | unobserved task exception (silently lost unless you `await`) |
| worker threads | `Task.Run`, `Parallel.ForEachAsync` (module 16) |

## What is actually different

**1. There is a thread pool.** Node runs your code on one thread. In .NET the code after an `await`
resumes on *any* free pool thread. Two requests really do run at the same instant on different
cores. Shared mutable state (a `static` dictionary, a singleton's field) needs synchronization.

**2. Never block on a task.** `.Result`, `.Wait()` and `.GetAwaiter().GetResult()` park a pool
thread until the task finishes. Under load every thread ends up parked waiting for work that needs
a thread to complete: *thread-pool starvation*. The app does not crash, it just stops answering.
It is the most common production async bug. The rule is **async all the way**: if you call
something async, you are async.

**3. `async void` is for event handlers only.** It cannot be awaited and an exception inside it
crashes the process. Always return `Task`.

**4. Cancellation is a parameter.** By convention every async method takes a `CancellationToken`
as its last parameter and passes it down. ASP.NET Core gives you one per request (it fires when
the client disconnects). Accepting a token and then ignoring it is a review comment.

```csharp
app.MapGet("/report", async (ReportService svc, CancellationToken ct) => await svc.BuildAsync(ct));
```

**5. `ConfigureAwait(false)`.** Relevant for *library* code that may run under a UI or legacy
ASP.NET synchronization context. ASP.NET Core has none, so in application code you can leave it out.

**6. `ValueTask<T>`.** An allocation-free alternative for methods that usually complete
synchronously (cache hits, buffered reads). Await it exactly once. Default to `Task`.

## Fire-and-forget

```csharp
_ = SendEmailAsync(order); // exception is lost, work dies on shutdown, scoped services are disposed under it
```

If work must outlive the request, queue it to a background service (module 14).

## Run it

```bash
dotnet test --project modules/04-async-await --filter-namespace "*.Examples"
dotnet test --project modules/04-async-await --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/AsyncOps.cs`. The tests use short delays and fake clocks, so they run in milliseconds.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `RunAllAsync`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

You get a list of jobs. Each job is a function that, when called, starts some async work and returns a `Task<T>`. Start all of them at once and return all the results, in the same order as the jobs.

**New ideas you will use**

- Calling `job()` **starts** the work and gives you the task. `await` only **waits** for it. Starting and waiting are separate steps.
- `Task.WhenAll(tasks)` waits for all tasks and gives back an array of their results, in input order.

**A plan in plain words**

1. Call every job and collect the tasks in an array. Now they are all running.
2. `await Task.WhenAll(...)` and return the result.

<details>
<summary>Hint 1</summary>

`var tasks = jobs.Select(job => job()).ToArray();`. The `ToArray()` matters: without it LINQ is lazy and nothing has started yet (module 03).

</details>

<details>
<summary>Hint 2</summary>

`return await Task.WhenAll(tasks);`

</details>

**Common mistakes**

- `foreach (var job in jobs) results.Add(await job());` runs them one after another. Correct results, three times slower. The tests check the timing.

**Check it:** `make test M=04 EX=1` &nbsp;·&nbsp; Windows: `.\course test 04 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `WithTimeoutAsync`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Run an operation, but wait no longer than `timeout`. If it finishes in time, return its result. If not, tell the operation to stop and throw `TimeoutException`.

**New ideas you will use**

- `task.WaitAsync(timeout)` gives up waiting after the timeout by throwing `TimeoutException`. It does **not** stop the work.
- `CancellationTokenSource` creates a token you pass to the operation; calling `Cancel()` signals it to stop.
- `using var x = ...;` disposes `x` automatically at the end of the method (module 06).

**A plan in plain words**

1. Create a `CancellationTokenSource` and start the operation with its token.
2. `await` the task with `WaitAsync(timeout)` inside a `try`.
3. In `catch (TimeoutException)`, cancel the source, then rethrow with `throw;`.

<details>
<summary>Hint 1</summary>

`var task = operation(cts.Token); try { return await task.WaitAsync(timeout); } catch (TimeoutException) { cts.Cancel(); throw; }`

</details>

**Common mistakes**

- Only throwing, without cancelling. The slow operation keeps running in the background, using a connection and memory for a result nobody will read.
- `throw ex;` resets the stack trace. A bare `throw;` keeps it.

**Check it:** `make test M=04 EX=2` &nbsp;·&nbsp; Windows: `.\course test 04 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `RetryAsync`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Call `operation(attempt)` with attempt 1, 2, 3 and so on until it succeeds. After `maxAttempts` failures, let the last error reach the caller. If the operation was cancelled, stop immediately and do not retry.

**New ideas you will use**

- An **exception filter**: `catch (Exception ex) when (condition)` only catches when the condition is true. Otherwise the exception continues upward as if the catch were not there.
- `for (var attempt = 1; ; attempt++)` is a loop with no end condition. It ends when you `return` or an exception escapes.

**A plan in plain words**

1. Reject `maxAttempts` below 1.
2. Loop from attempt 1 upward. Inside a `try`, return the awaited result.
3. Catch only when the exception is not a cancellation **and** there are attempts left. Do nothing in the catch; the loop tries again.

<details>
<summary>Hint 1</summary>

`catch (Exception ex) when (ex is not OperationCanceledException && attempt < maxAttempts) { }`

</details>

**Common mistakes**

- Catching everything and retrying on cancellation. The caller said stop; retrying ignores them.
- Wrapping the final error in a new exception. The tests expect the original last exception.

**Check it:** `make test M=04 EX=3` &nbsp;·&nbsp; Windows: `.\course test 04 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `MapConcurrentAsync`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Like exercise 1, but polite: process a list of items concurrently with at most `maxConcurrency` in flight at any moment. Think "download 100 files, 5 at a time". Results keep the input order.

**New ideas you will use**

- `SemaphoreSlim(n)` holds `n` permits. `await gate.WaitAsync()` takes one (waiting if none are free) and `gate.Release()` gives it back.
- `try { ... } finally { ... }`: the `finally` block always runs, even if the `try` block throws.

**A plan in plain words**

1. Create the semaphore with `maxConcurrency` permits.
2. For each item, start an async lambda that takes a permit, runs the selector, and releases the permit in `finally`.
3. Collect those tasks in an array and `await Task.WhenAll`.

<details>
<summary>Hint 1</summary>

`items.Select(async item => { await gate.WaitAsync(); try { return await selector(item); } finally { gate.Release(); } }).ToArray()`

</details>

**Common mistakes**

- Releasing outside `finally`. One failing item then leaks a permit, and eventually everything waits forever.
- For real workloads `Parallel.ForEachAsync` does this for you. Writing it once shows what it does.

**Check it:** `make test M=04 EX=4` &nbsp;·&nbsp; Windows: `.\course test 04 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `ReadAllPagesAsync`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

An API returns data one page at a time: `fetchPage(1)`, `fetchPage(2)` and so on, until a page comes back empty. Expose it as one continuous stream of items. Fetch lazily: if the reader stops after three items, later pages must never be requested.

**New ideas you will use**

- `IAsyncEnumerable<T>` is a sequence you read with `await foreach`. Each item may need waiting.
- In an `async` method that returns `IAsyncEnumerable<T>`, `yield return item;` hands out one item and pauses; `yield break;` ends the stream.

**A plan in plain words**

1. Loop over page numbers starting at 1.
2. Await the page. If it is empty, end the stream.
3. Otherwise yield each item on the page, then continue with the next page.

<details>
<summary>Hint 1</summary>

`for (var page = 1; ; page++) { var items = await fetchPage(page); if (items.Count == 0) yield break; foreach (var item in items) yield return item; }`

</details>

**Common mistakes**

- Loading all pages into a list and returning it. That works for 3 pages and falls over at 3,000, and it fetches pages nobody reads.

**Check it:** `make test M=04 EX=5` &nbsp;·&nbsp; Windows: `.\course test 04 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · `FirstSuccessfulAsync`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

You asked several mirrors for the same thing. Return the answer from the first one that **succeeds**. Ones that fail are ignored, unless they all fail, in which case throw one `AggregateException` containing every error. An empty list is an `ArgumentException`.

**New ideas you will use**

- `Task.WhenAny(tasks)` finishes when the first task finishes, **whether it succeeded or failed**, and returns that task.
- `task.IsCompletedSuccessfully` tells you which it was. On a finished task, `task.Result` is safe to read.
- `AggregateException` is one exception that carries a list of others.

**A plan in plain words**

1. Copy the tasks into a list of "pending". Throw if it is empty.
2. While any are pending: await `WhenAny`, remove the finished task from the list.
3. If it succeeded, return its result. Otherwise remember its error and loop.
4. If the loop ends, everything failed: throw the `AggregateException`.

<details>
<summary>Hint 1</summary>

`var finished = await Task.WhenAny(pending); pending.Remove(finished);`

</details>

<details>
<summary>Hint 2</summary>

A failed task stores its error in `finished.Exception?.InnerException`. A cancelled task has no exception, so fall back to `new TaskCanceledException(finished)`.

</details>

**Common mistakes**

- Returning `await Task.WhenAny(...)` directly. That gives the first to finish, which may be the first to fail.
- Reading `.Result` on a task that has not finished blocks the thread. Here it is only read after `WhenAny` reports it done.

**Check it:** `make test M=04 EX=6` &nbsp;·&nbsp; Windows: `.\course test 04 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- `Task.WhenAll(items.Select(async x => ...))` with 10,000 items is 10,000 concurrent calls. Throttle.
- `async` lambdas passed to `List.ForEach` or `Parallel.ForEach` become `async void`. Use
  `Parallel.ForEachAsync` or `Task.WhenAll`.
- `Task.Run` in ASP.NET request code rarely helps: you are already on a pool thread.
- A `using`/`await using` block that ends before an un-awaited task finishes disposes resources
  the task is still using.
- Diagnose starvation with `dotnet-counters monitor` (thread pool queue length, thread count).

# 24 · Resilience and idempotency

**Level:** advanced · **Time:** 4–5 hours · **Prerequisites:** 04, 06, 22, 23 (13 helps)

> **Who this is for:** your code talks to things that fail: networks, other people's servers,
> machines on a plant floor. This module is about the two halves of surviving that. **Resilience**
> is how the caller behaves when something fails: wait, try again, give up in time.
> **Idempotency** is how the receiver is built so that "try again" is safe. Either half alone is
> dangerous. Retries without idempotency create duplicates; idempotency without retries loses work.

<!-- real-world:start -->
## Real-world example

**The situation.** The MES asks the ERP to book 5 valves. The ERP books them, but the network drops
before the answer arrives. The MES retries. Now 10 valves are booked, and purchasing orders 5 more.

**What goes wrong.** Two problems at once. Every client retries at the same moment, so the
recovering server is flattened again (a retry storm). And a retry of a request that did succeed does
the work twice.

**The solved pattern.** **Retry with growing, random waits, and make the work safe to repeat.** Wait
longer after each failure, with random jitter so clients spread out. Retry only what can succeed on
a second try, and give each attempt its own time limit. Send an idempotency key with each request,
so the server recognises the retry and returns the first answer instead of booking again. Stripe's
API takes idempotency keys, and AWS's SDKs retry with backoff and jitter. Exercises 1 to 4 build the
retry, 5 the idempotent endpoint, and 6 counters that survive duplicate messages.

**Interview version:** "Explain exponential backoff."
**Job version:** the network drops at the worst moment, and the ERP still books exactly 5 valves.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Every call to another system can end in three ways, and only two of them are clear:

```mermaid
flowchart LR
    C["your code<br/>'book 5 valves out of stock'"] --> Q{"what came back?"}
    Q -- "success" --> OK["It happened."]
    Q -- "an error answer" --> NO["It did not happen.<br/>(usually)"]
    Q -- "nothing: timeout,<br/>connection lost" --> M["You do not know.<br/>Maybe it happened, maybe not."]
    M --> R["The only way forward:<br/>send it again"]
    R --> D{"Is it safe<br/>to do twice?"}
    D -- "yes: idempotent" --> FINE["No harm.<br/>Retry until it works."]
    D -- "no" --> BAD["10 valves booked out.<br/>Stock is wrong for weeks."]
```

That middle-right box is the reason this module exists. On a network, **"I got no answer" does
not mean "it did not happen"**. So you will send things again, and so will everybody who sends
things to you. A system is correct only if doing something twice has the same effect as doing it
once. That property is called **idempotency** (say: eye-dem-POH-ten-see).

**Resilience** is the calling side. Four small tools, each answering one question:

| Tool | Question it answers |
|---|---|
| **Timeout** | How long do I wait for one answer before I call it a failure? |
| **Retry** | Is this failure worth another try, and how many tries in total? |
| **Backoff** | How long do I wait between tries? (Longer each time.) |
| **Jitter** | How do I avoid retrying at the same instant as everybody else? (Add randomness.) |

**Backoff** in a picture. Each wait is twice the previous one, up to a ceiling:

```mermaid
gantt
    title Five attempts with exponential backoff (base 1 s, ceiling 8 s)
    dateFormat  s
    axisFormat  %S s
    section attempts
    attempt 1 fails     :crit, a1, 0, 1s
    wait 1 s            :w1, after a1, 1s
    attempt 2 fails     :crit, a2, after w1, 1s
    wait 2 s            :w2, after a2, 2s
    attempt 3 fails     :crit, a3, after w2, 1s
    wait 4 s            :w3, after a3, 4s
    attempt 4 fails     :crit, a4, after w3, 1s
    wait 8 s (ceiling)  :w4, after a4, 8s
    attempt 5 works     :done, a5, after w4, 1s
```

Why longer each time? A short problem (a dropped packet) is over in a second, so the first retry
should come quickly. A long problem (a server restarting) needs minutes, and hammering it every
second only makes its recovery harder.

Why **jitter**? Picture 200 terminals on a shop floor that all lose their connection at the same
moment because the server restarted. Without jitter they all retry after exactly 1 second, then
all after exactly 2 more, then 4: the server is hit by a wave of 200 requests each time and may
fall over again. With jitter each terminal waits a **random** part of its delay, and the wave
becomes a trickle.

**Idempotency** is the receiving side. There are only a handful of ways to get it, and you will
use all of them:

| Technique | Idea | Example |
|---|---|---|
| **Say facts, not changes** | "the counter shows 1250" can arrive twice; "+5" cannot | machine counters, stock levels, statuses |
| **Set, do not add** | `SET Quantity = 15` twice is 15; `Quantity + 5` twice is wrong | updates |
| **Natural key** | the thing has an id from the real world; a second insert hits a unique key | ERP order number + line |
| **Idempotency key** | the client invents an id for the operation; the server remembers the answer | creating orders over an API |
| **Remember what you processed** | store each message id; skip ids you have seen | webhooks, queue messages |
| **Sequence numbers** | ignore anything not newer than what you already applied | telemetry, state updates |
| **Conditional change** | "release the order **if it is still Planned**" | status transitions |

### Key terms

| Term | Meaning |
|---|---|
| **Transient failure** | A failure that may go away by itself: a timeout, a dropped connection, "server busy". |
| **Permanent failure** | A failure that will be the same next time: invalid data, not allowed, not found. |
| **Timeout** | A limit on how long to wait. Reaching it counts as a failure of unknown outcome. |
| **Retry** | Doing the same call again after a failure. |
| **Backoff** | Waiting between retries. *Exponential*: each wait is double the previous one. |
| **Jitter** | Randomness added to the wait, so that many clients do not retry in step. |
| **Retry storm** | Many clients (or many layers) retrying at once and keeping a struggling system down. |
| **Idempotent** | Doing it twice has the same effect as doing it once. |
| **Idempotency key** | An id the client attaches to one logical operation, the same on every attempt. |
| **At-least-once delivery** | Every message arrives, some more than once. What nearly all real systems give you. |
| **Exactly-once** | What everybody wants. In practice: at-least-once delivery **plus** an idempotent receiver. |
| **Deduplication** | Recognising and dropping a repeat. |
| **Sequence number** | A counter the sender attaches to its messages, so the receiver can tell new from old. |
<!-- plain-words:end -->

> **On .NET Framework:** everything in this module is plain C# 7.3 and runs there unchanged.
> What Framework lacks is the convenience layer: no `Microsoft.Extensions.Http.Resilience`
> pipeline, no `Random.Shared`, no `TimeProvider`, no `Task.WaitAsync(timeout)`. You either write
> the 20 lines yourself, as in these exercises, or add **Polly** (its current version 8 targets
> .NET Framework 4.6.2 and later). Read code that uses Polly after this module and every
> option in it will be something you have built by hand.

## What you need

Nothing to install and no network. Waiting is injected (tests hand in a fake "sleep"), so the
whole test suite runs in about a second.

## The short version, for experienced developers

- Classify first: retry **transient** failures (no response, 408, 429, 5xx), never permanent
  ones (other 4xx) and never bugs.
- Exponential backoff with a cap, and **full jitter**: `random(0, min(cap, base * 2^(n-1)))`.
- Honour `Retry-After` when the server sends it.
- Bound everything: attempts, per-attempt timeout, and an overall deadline. Never retry forever
  in a request path.
- A caller's cancellation is not a failure to retry. A timeout is. Both arrive as
  `OperationCanceledException`; ask the token which it was.
- Retry in **one** layer. Three layers with three attempts each is 27 calls.
- Retried writes need an idempotent receiver: a natural key or an **idempotency key** with a
  stored response, claimed **atomically** (unique constraint), with a fingerprint of the request.
- For message consumers: prefer absolute values plus a sequence number over deltas, and keep a
  processed-ids table in the **same transaction** as the effect.

## Which failures to retry

| What happened | Retry? | Why |
|---|---|---|
| `HttpRequestException` (no connection, DNS, reset) | yes | the request probably never arrived |
| timeout | yes, **if the operation is idempotent** | it may have arrived and been done |
| 408 Request Timeout, 429 Too Many Requests | yes, after waiting (`Retry-After`) | the server says so itself |
| 500, 502, 503, 504 | yes | the server or something in front of it had a problem |
| 400, 404, 409, 422 | no | the same request gets the same answer |
| 401, 403 | no (refresh the token once, if you use tokens) | credentials do not fix themselves |
| `ArgumentException`, `NullReferenceException`, ... | **never** | that is a bug in your process; retrying hides it |

On SQL Server the same split exists: deadlock victim (error 1205), timeouts (-2) and
connection failures are transient; a constraint violation (547, 2627) is permanent.
`Microsoft.Data.SqlClient` has configurable retry logic built in, and EF Core has
`EnableRetryOnFailure()`; EF6 on Framework has `SqlAzureExecutionStrategy`.

## Backoff strategies compared

With base 1 s and a ceiling of 30 s:

| Attempt | Fixed | Exponential | Exponential + full jitter |
|---|---|---|---|
| 1 | 1 s | 1 s | random 0 to 1 s |
| 2 | 1 s | 2 s | random 0 to 2 s |
| 3 | 1 s | 4 s | random 0 to 4 s |
| 4 | 1 s | 8 s | random 0 to 8 s |
| 5 | 1 s | 16 s | random 0 to 16 s |
| 6 | 1 s | 30 s | random 0 to 30 s |

Full jitter looks wasteful ("why would I ever wait 0?") but it gives the lowest load on the
server for the same number of attempts, because it spreads clients over the whole interval. A
common variant, *equal jitter*, keeps half the delay fixed and randomises the other half. Use it
when a minimum wait matters to you.

## Timeouts: three different clocks

```mermaid
flowchart LR
    subgraph overall["Overall deadline: 'the operator must have an answer within 10 s'"]
        direction LR
        subgraph a1["attempt 1"]
            T1["per-attempt timeout 2 s"]
        end
        W1["backoff"]
        subgraph a2["attempt 2"]
            T2["per-attempt timeout 2 s"]
        end
        W2["backoff"]
        subgraph a3["attempt 3"]
            T3["per-attempt timeout 2 s"]
        end
        a1 --> W1 --> a2 --> W2 --> a3
    end
```

- **Per-attempt timeout**: how long one try may take. Without it, one hanging call uses up the
  whole budget and the retries never happen. Exercise 4 builds this.
- **Overall deadline**: how long the whole operation may take including retries. This is the
  caller's `CancellationToken`, often created with `new CancellationTokenSource(TimeSpan)`.
- **`HttpClient.Timeout`**: a third clock on the client object (100 seconds by default, which is
  far too long for most integrations). Set it above your per-attempt timeout, or to
  `Timeout.InfiniteTimeSpan` when your own code is in charge.

## Where the circuit breaker fits

A retry helps **one call**. A **circuit breaker** protects **the system**: after several failures
in a row it stops calling for a while and fails immediately, which gives the other side room to
recover and gives your users a fast answer. You built one in
[module 13, exercise 4](../13-http-resilience/README.md). The usual order, from outside to
inside, is:

```mermaid
flowchart LR
    A["overall deadline"] --> B["retry<br/>(backoff + jitter)"] --> C["circuit breaker"] --> D["per-attempt<br/>timeout"] --> E["the call"]
```

Module 13's breaker uses `TimeProvider`, which .NET Framework does not have. There, inject a
`Func<DateTimeOffset>` clock as this module and module 23 do, or add the
`Microsoft.Bcl.TimeProvider` package.

## Idempotency in SQL Server

The exercises keep state in memory so that they run anywhere. At work the state is a table, and
the database's **unique constraint** is what makes the check safe when two requests arrive at the
same moment. Four patterns you will write again and again:

**1. Remember processed messages** (the "inbox"; module 25 builds on this)

```sql
CREATE TABLE ProcessedMessages (
    MessageId   nvarchar(100) NOT NULL PRIMARY KEY,
    ProcessedAt datetime2     NOT NULL DEFAULT SYSUTCDATETIME()
);
```

```csharp
using (var tx = connection.BeginTransaction())
{
    try
    {
        // Dapper, module 21. The INSERT is the duplicate check: the primary key refuses a second row.
        connection.Execute("INSERT INTO ProcessedMessages (MessageId) VALUES (@id)", new { id = message.Id }, tx);
    }
    catch (SqlException error) when (error.Number == 2627 || error.Number == 2601)
    {
        tx.Rollback();
        return;                       // seen before: nothing to do, and that is a success
    }

    ApplyTheMessage(connection, tx, message);   // the real effect, in the SAME transaction
    tx.Commit();
}
```

The insert and the effect commit together or not at all. If they were two separate steps, a crash
between them would either lose the message or apply it twice.

**2. Conditional update** (a status can only move forward once)

```sql
UPDATE ProductionOrders SET Status = 'Released', ReleasedAt = SYSUTCDATETIME()
WHERE  OrderId = @id AND Status = 'Planned';
-- rows affected = 1: we released it.   0: somebody (maybe our own first attempt) already did.
```

**3. Upsert by natural key** (insert it, or update it if it is already there)

```sql
UPDATE StockLevels WITH (UPDLOCK, HOLDLOCK) SET Quantity = @quantity WHERE Material = @material AND Bin = @bin;
IF @@ROWCOUNT = 0
    INSERT INTO StockLevels (Material, Bin, Quantity) VALUES (@material, @bin, @quantity);
```

Run it inside a transaction. The lock hints stop two sessions from both finding "no row" and
both inserting.

**4. Idempotency keys** (exercise 5, as a table)

```sql
CREATE TABLE IdempotencyKeys (
    [Key]        nvarchar(100) NOT NULL PRIMARY KEY,
    Fingerprint  char(64)      NOT NULL,
    StatusCode   int           NULL,        -- NULL while the first request is still running
    Body         nvarchar(max) NULL,
    CreatedAt    datetime2     NOT NULL DEFAULT SYSUTCDATETIME()
);
```

`TryBegin` is an `INSERT` that either succeeds (the key is yours) or fails with error 2627 (read
the existing row). Delete rows older than the longest time a client could still be retrying,
commonly 24 hours.

## Run it

```bash
make examples M=24     # Windows: .\course examples 24    the tour in Examples/ResilienceTour.cs
make test M=24         # Windows: .\course test 24        your exercises
make solutions M=24    # Windows: .\course solutions 24   the reference solutions
```

Read `Examples/ResilienceTour.cs` first. It lets you **see** a retry wave with and without
jitter (1000 requests in the busiest tenth of a second against about 150), shows how retries
multiply through layers, and shows the difference between sending changes and sending facts.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3, and on Windows every test runs on .NET
Framework 4.8 and on .NET 10.

Exercises 1 to 4 are the **calling** side: how long to wait, what to retry, the retry loop, the
timeout. Exercises 5 and 6 are the **receiving** side: an endpoint and a message consumer that
are safe to hit twice.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · How long to wait: `Exponential` and `FullJitter`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Two small pure functions that every retry in this module will use. Pure means: same inputs, same
output, no clock, no hidden random generator. That is why the random number is a parameter.
File: `Exercises/Backoff.cs`.

**New ideas you will use**

- `TimeSpan` holds a length of time. `TimeSpan.FromSeconds(2)`, `TimeSpan.FromMilliseconds(200)`.
- `timeSpan.Ticks` is the same length as a whole number (`long`) of 100-nanosecond steps, and `TimeSpan.FromTicks(n)` goes back. Whole-number arithmetic avoids rounding surprises.
- `TimeSpan` values compare with `<` and `>`.
- **Overflow**: a `long` has a largest value. Doubling 1000 times goes far beyond it. On .NET Framework `TimeSpan * 2` does not even exist as an operator, so you work with ticks and must stop doubling in time.
- `throw new ArgumentOutOfRangeException(nameof(attempt), "message")` for a value outside the allowed range.

**A plan in plain words**

1. `Exponential`: refuse an attempt below 1.
2. Start with the base delay. For each attempt after the first, double it, but **stop doubling as soon as the delay has reached the maximum**.
3. Return the smaller of the delay and the maximum.
4. `FullJitter`: refuse a random number below 0, or 1 and above.
5. Take `Exponential(...)` as the ceiling and return ceiling × random, calculated in ticks.

<details>
<summary>Hint 1</summary>

The loop condition does the overflow protection:

```csharp
for (var i = 1; i < attempt && delay < maxDelay; i++)
```

</details>

<details>
<summary>Hint 2</summary>

`delay = TimeSpan.FromTicks(delay.Ticks * 2);`

</details>

<details>
<summary>Hint 3</summary>

`return TimeSpan.FromTicks((long)(ceiling.Ticks * random));`

</details>

**Common mistakes**

- `Math.Pow(2, attempt - 1)` and then converting to a `TimeSpan` without capping first. For attempt 1000 the result is infinity and the conversion throws `OverflowException`, in production, at the worst moment: during a long outage.
- Forgetting the ceiling. Attempt 20 with a 1-second base is 6 days.
- Calling `new Random()` inside the method. On .NET Framework, several `Random` objects created in the same millisecond produce the **same** numbers, which is exactly the synchronisation jitter is meant to remove. Create one generator for the process and pass its values in.
- Adding jitter on top (`delay + random`) with a tiny random part. That barely spreads anything. Full jitter randomises the whole delay.

**Check it:** `make test M=24 EX=1` &nbsp;·&nbsp; Windows: `.\course test 24 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · What is worth retrying: `IsTransient` and `DelayFor`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

A retry of something that can never work wastes time and hides the real error. This exercise is
the decision "may this get better by itself?". File: `Exercises/Transient.cs`. `ApiException` is
in `Support/Errors.cs`.

**New ideas you will use**

- A `switch` on the **type** of an object (module 22, exercise 2): `case HttpRequestException _:`.
- Several `case` labels can share one body.
- `TaskCanceledException` derives from `OperationCanceledException`, so one case catches both.
- `case ApiException api:` gives you the typed variable; `(int)api.StatusCode` is the number.
- `TimeSpan?` is a nullable value (module 02): `.HasValue` and `.Value`.
- `error is ApiException api && ...` tests the type and declares the variable in one expression.

**A plan in plain words**

1. `IsTransient`: switch on the error.
2. Network error, timeout, cancellation: true.
3. An `ApiException`: true exactly for 408, 429, 500, 502, 503 and 504.
4. Everything else, including `null`: false.
5. `DelayFor`: if the error is an `ApiException` that has a `RetryAfter` longer than the planned delay, return that. Otherwise return the planned delay.

<details>
<summary>Hint 1</summary>

```csharp
case HttpRequestException _:
case TimeoutException _:
case OperationCanceledException _:
    return true;
```

</details>

<details>
<summary>Hint 2</summary>

A `switch` on `null` goes to `default`, so `default: return false;` covers it without a separate
null check.

</details>

**Common mistakes**

- Retrying **all** exceptions. A `NullReferenceException` retried five times with backoff is a bug that now takes a minute to fail and fills the log.
- Treating every 5xx alike. 501 Not Implemented will not implement itself.
- Ignoring `Retry-After`. A server that says "come back in 30 seconds" and is retried after 1 second will often answer with a longer ban.
- Waiting *less* than planned because the server said so. Take the longer of the two.
- Deciding here whether the caller cancelled. This method cannot know; it has no token. The retry loop checks that (exercise 3).

**Check it:** `make test M=24 EX=2` &nbsp;·&nbsp; Windows: `.\course test 24 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · The retry loop: `RetryPolicy.ExecuteAsync`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Eight lines that are easy to get subtly wrong. The policy is given everything that varies: how
many attempts, which errors to retry, how long to wait, and how to wait. Your method is only the
loop. File: `Exercises/RetryPolicy.cs`.

**New ideas you will use**

- `Func<int, CancellationToken, Task<T>> action`: a method you can call, here with the attempt number and the token.
- `for (var attempt = 1; ; attempt++)`: a loop with no end condition. It ends by `return` or by an exception.
- An **exception filter**: `catch (Exception error) when (condition)`. If the condition is false the exception is **not caught at all** and continues upwards with its original stack trace.
- `await` is allowed inside a `catch` block (since C# 6).
- `_sleep(delay, ct)` is the injected waiting. In production it is `Task.Delay`; in tests it records the delay and returns at once.

**A plan in plain words**

1. Loop over attempts, starting at 1.
2. In a `try`: call the action and `return` its result.
3. Catch an exception **only when all three are true**: this was not the last attempt, the caller's token is not cancelled, and `_shouldRetry(error)` says yes.
4. In the catch: work out the delay with `Transient.DelayFor(error, _delayAfterAttempt(attempt))`, and wait with `_sleep(delay, ct)`.
5. The loop then starts the next attempt. Nothing else is needed.

<details>
<summary>Hint 1</summary>

```csharp
catch (Exception error) when (attempt < _maxAttempts && !ct.IsCancellationRequested && _shouldRetry(error))
```

</details>

<details>
<summary>Hint 2</summary>

You do not need a `throw` anywhere. Every case in which the error should come out is a case in
which the filter is false.

</details>

**Common mistakes**

- `catch (Exception ex) { ... throw ex; }`. `throw ex;` replaces the stack trace with the line of the `throw`, and you lose where the error really happened. Use a filter, or a bare `throw;`.
- Waiting after the **last** failed attempt. The caller waits for nothing.
- Retrying after the caller cancelled. A service that is shutting down then keeps working for another 30 seconds of backoff.
- Wrapping the final error in a new "RetryFailedException". Callers that catch `ApiException` no longer match. Let the original through.
- Hard-coding `Task.Delay`. The tests for it would take minutes, so nobody would write them.
- Using this for an operation that is not idempotent. The loop cannot know; **you** have to.

**Check it:** `make test M=24 EX=3` &nbsp;·&nbsp; Windows: `.\course test 24 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · A time limit for one attempt: `WithTimeoutAsync`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

A call that never answers must not block forever. You give the action a token that is cancelled
by **either** the caller **or** a timer, and you tell the two apart afterwards, because they mean
opposite things: a timeout should be retried, a caller's cancellation should stop everything.
File: `Exercises/Deadline.cs`.

**New ideas you will use**

- `CancellationTokenSource.CreateLinkedTokenSource(ct)`: a new source whose token is cancelled when `ct` is.
- `source.CancelAfter(timeout)`: additionally cancel it after that time. This starts a timer.
- `using (var linked = ...)`: disposing the source releases that timer.
- `catch (OperationCanceledException error) when (...)`: the filter decides whether this cancellation was the timeout.
- `new TimeoutException(message, innerException)`: keep the original exception as the cause.

**A plan in plain words**

1. Create a linked source from the caller's token, in a `using`.
2. Tell it to cancel after the timeout.
3. `try`: call the action with the **linked** token and return its result.
4. Catch `OperationCanceledException` only when the caller's token is **not** cancelled and the linked one **is**: that is the timeout. Throw a `TimeoutException` with the caught exception inside.
5. Everything else passes through by itself.

<details>
<summary>Hint 1</summary>

```csharp
using (var linked = CancellationTokenSource.CreateLinkedTokenSource(ct))
{
    linked.CancelAfter(timeout);
    ...
}
```

</details>

<details>
<summary>Hint 2</summary>

```csharp
catch (OperationCanceledException error) when (!ct.IsCancellationRequested && linked.IsCancellationRequested)
```

</details>

**Common mistakes**

- Passing `ct` to the action where `linked.Token` belongs. The timer then cancels nothing.
- `await Task.WhenAny(work, Task.Delay(timeout))` and returning when the delay wins. The caller moves on, but **the work keeps running** in the background, holding its connection. Cancelling through the token actually stops it.
- Not disposing the linked source. Each one holds a timer and a registration on the caller's token; in a busy service that is a slow memory leak.
- Reporting a caller's cancellation as a timeout. The retry loop would then retry during shutdown.
- An action that ignores its token. Cancellation is cooperative (module 04): the timeout can only stop code that passes the token on to `HttpClient`, `SqlCommand` or `Task.Delay`.

**Check it:** `make test M=24 EX=4` &nbsp;·&nbsp; Windows: `.\course test 24 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · An endpoint that is safe to call twice: `IdempotentEndpoint.HandleAsync`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

In module 23 you *sent* an `Idempotency-Key` header. Now you are the server that receives it.
The work (creating an order) must run once per key, and every repeat must get the same answer
the first one got. File: `Exercises/IdempotentEndpoint.cs`. The store and its record type are in
`Support/Idempotency.cs`; read the comments on `TryBegin`.

**New ideas you will use**

- `_store.TryBegin(key, fingerprint)` does two things **in one atomic step**: it checks whether the key is known, and if not, claims it. It returns `null` when you got the claim, and the existing record otherwise.
- `Fingerprint.Of(body)`: a hash of the request body. Same body, same fingerprint.
- A record with `Response == null` means: the first request with this key is still running.
- `_store.Complete(key, response)` stores the answer; `_store.Abandon(key)` releases the claim.
- `catch { ...; throw; }`: do something on any exception, then let the same exception continue.

**A plan in plain words**

1. No key: answer 400. Do not touch the store.
2. Compute the fingerprint and call `TryBegin`.
3. A record came back (the key is known):
   different fingerprint: 422. No response yet: 409. Otherwise return the stored response.
4. `null` came back (the key is yours): run the action inside a `try`.
5. If it throws: `Abandon` the key and rethrow.
6. If its status is 500 or above: `Abandon` and return it. Otherwise `Complete` and return it.

<details>
<summary>Hint 1</summary>

```csharp
var existing = _store.TryBegin(key, fingerprint);
if (existing != null)
{
    ...three returns...
}
```

</details>

<details>
<summary>Hint 2</summary>

Declare `StoredResponse response;` before the `try`, assign it inside, and decide about
`Abandon` or `Complete` after the `try`/`catch`.

</details>

<details>
<summary>Hint 3</summary>

```csharp
catch
{
    _store.Abandon(key);
    throw;
}
```

</details>

**Common mistakes**

- "Check, then insert" as two steps: `if (!store.Contains(key)) { store.Add(key); run(); }`. Two requests with the same key that arrive together both see "not there" and both run. The check and the claim must be one atomic operation, which in a database is an `INSERT` against a unique key.
- Storing only "this key was used" without the response. The repeat must get the **same answer**, including the id of the order that was created. The client is retrying precisely because it never saw that answer.
- Remembering a failure of your own (a 500, a crash). The client retries with the same key, as it should, and would be handed the stored error forever.
- Ignoring the body. The same key with a different body is a client bug (a key generator that repeats). Returning the old answer would silently drop the second order.
- Running the action for a repeat "to be safe". That is the one thing this class exists to prevent.

**Check it:** `make test M=24 EX=5` &nbsp;·&nbsp; Windows: `.\course test 24 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Messages that can arrive twice, late, or never: `ProductionTally`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

A press reports its part counter over a shaky plant network. Messages are duplicated, arrive out
of order, and sometimes do not arrive at all. The count for the shift still has to be right. The
trick is in how the messages are designed: each one says what the counter **shows** (a fact) and
carries a **sequence number**. File: `Exercises/ProductionTally.cs`. `CounterReading` is in
`Support/Readings.cs`.

**New ideas you will use**

- A private nested class (`MachineState`, given) holds what you remember per machine: last sequence, last total, produced so far.
- `Dictionary<string, MachineState>` with `TryGetValue(key, out var state)`.
- Because `MachineState` is a class, `state.Produced += ...` changes the object that is in the dictionary. No need to put it back.
- The conditional operator `condition ? a : b`.

**A plan in plain words**

1. Look up the machine. Not there: store a new state with this reading's sequence and total, and return true. Produced stays 0.
2. Sequence is not higher than the last one applied: return false. This one rule handles duplicates **and** late arrivals.
3. Work out how many parts were made: this total minus the last total. If this total is **lower** (the controller restarted and its counter began again at zero), the parts made are this total itself.
4. Add that to Produced, remember this reading's sequence and total, return true.
5. `ProducedBy`: the machine's Produced, or 0 if it is unknown.

<details>
<summary>Hint 1</summary>

```csharp
if (!_machines.TryGetValue(reading.MachineId, out var state))
{
    _machines[reading.MachineId] = new MachineState { LastSequence = reading.Sequence, LastTotal = reading.TotalCount };
    return true;
}
```

</details>

<details>
<summary>Hint 2</summary>

`if (reading.Sequence <= state.LastSequence) return false;`

</details>

<details>
<summary>Hint 3</summary>

```csharp
var made = reading.TotalCount >= state.LastTotal
    ? reading.TotalCount - state.LastTotal
    : reading.TotalCount;
```

</details>

**Common mistakes**

- Asking the machine to send "+5" messages and then trying to deduplicate them. It can be done (exercise 5 style, with message ids), but a **lost** "+5" is gone for good. With absolute values the next message repairs the gap by itself: one of the tests deletes a message and the count is still right.
- Deduplicating by comparing totals ("same total as last time, so ignore"). A machine that stands still sends the same total with a new sequence number, and that is a legitimate message.
- Using the arrival time, or the receiver's clock, to decide what is newer. Only the sender knows the order in which it produced things. That is what the sequence number is for.
- A negative difference after a counter reset. One restart of a controller and the shift report shows minus 1006 parts.
- Keeping this state only in memory in production. After a restart the first reading would be taken as a new starting point. The state belongs in a table, updated in the same transaction as whatever uses the count.

**Check it:** `make test M=24 EX=6` &nbsp;·&nbsp; Windows: `.\course test 24 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

---

## Things a senior would point out

- **Idempotency is a design decision, not a library.** You get it by choosing what a message
  *means*. "Order 4711 line 2 is released" is idempotent by nature; "release the next order" is
  not. Push for facts with identities in every interface specification you review. It is far
  cheaper than deduplicating afterwards.
- **"Exactly once" is a result, not a delivery guarantee.** No network gives it to you. What you
  build is at-least-once delivery (retries, on the sender) plus idempotent processing (on the
  receiver), and the *effect* happens exactly once. When a vendor claims exactly-once, ask where
  the deduplication is and how long it remembers.
- **The duplicate check and the effect belong in one transaction.** Otherwise there is always a
  crash point between them that loses or doubles the work. If the effect is in another system
  (you cannot put a PLC write and a SQL insert in one transaction), make *that* call idempotent
  too, and accept that you may repeat it.
- **Retry only where it makes sense.** Retrying inside a web request holds a thread, a
  connection and a waiting user. Three quick attempts are fine there. Anything that needs minutes
  belongs in a background job with the next attempt time stored in a table (modules 14 and 26).
- **Budget your retries.** Besides "max attempts per call", large systems cap retries as a share
  of all traffic (for example 10%). When everything is failing, retries are the last thing the
  struggling system needs.
- **A machine is not an HTTP server.** Writing a setpoint or a recipe to a PLC twice may be
  harmless; sending "start" or "index one step" twice may not be. Before adding a retry to
  anything that moves, find out from the controls engineer what a repeated command does, and
  prefer commands that state the target ("go to position 3") over commands that state a change
  ("advance one").
- **Timeouts must shrink as you go down.** If the browser gives up after 30 seconds, the API
  call behind it must give up sooner, and the database call behind that sooner still. Otherwise
  the lower layers keep working for a caller that has already left.
- **Log every retry, once, at warning level, with the attempt number and the delay.** Silent
  retries turn "the ERP has been slow since Tuesday" into a mystery. Count them as a metric too
  (module 12).
- **Keep idempotency keys long enough, and not forever.** Long enough to cover the slowest
  client's last retry (often 24 hours), then delete. Say so in your API documentation.
- **Test with duplicates and disorder on purpose.** The last test of exercise 6 shuffles and
  triples the messages 50 times. A test like that, run against your real consumer, finds more
  integration bugs than any amount of happy-path testing.

**Where next:** module 25 takes these ideas across process boundaries: queues, the outbox and
inbox patterns, and living with data that is correct "soon" and not "now".

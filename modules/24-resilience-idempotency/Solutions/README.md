# Solutions explained · 24 · Resilience and idempotency

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### Exponential

*Traced with attempt 4, base 200 ms, ceiling 10 s. Then with attempt 1000*

![Line-by-line walkthrough of Exponential](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public static TimeSpan Exponential(int attempt, TimeSpan baseDelay, TimeSpan maxDelay)
{
    if (attempt < 1) throw new ArgumentOutOfRangeException(nameof(attempt),
        "Attempts are counted from 1.");

    var delay = baseDelay;
    for (var i = 1; i < attempt && delay < maxDelay; i++)
    {
        delay = TimeSpan.FromTicks(delay.Ticks * 2);
    }

    return delay < maxDelay ? delay : maxDelay;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Attempts are counted from 1. Anything lower is a programming mistake by the caller. | `attempt = 4: fine` |
| 6 | Attempt 1 waits exactly the base delay. | `delay = 200 ms` |
| 7 | One doubling for every attempt after the first. The loop also stops once the ceiling is reached. | `i = 1, 2, 3` |
| 9 | Double it, in whole ticks. | `400 ms, 800 ms, 1600 ms` |
| 12 | Below the ceiling: return the delay. | `returns 1600 ms` |
| 7 | Second call, attempt 1000: after six doublings the delay passes 10 s and the loop ends. | `12.8 s >= 10 s: stop` |
| 12 | At or above the ceiling: return the ceiling. | `returns 10 s` |

**Why it is written this way**

- The loop condition `delay < maxDelay` is the overflow protection. The delay can never be doubled more than once beyond the ceiling, so `Ticks * 2` stays far from the limit of `long`, whatever the attempt number.
- The shorter `baseDelay.Ticks * Math.Pow(2, attempt - 1)` works for small numbers and throws `OverflowException` for large ones. Large attempt numbers happen exactly during long outages, when a crash in the retry code is least welcome.
- `TimeSpan * 2` is an operator on modern .NET only. Arithmetic on `Ticks` compiles everywhere and has no rounding.
- No clock, no randomness, no state: a pure function. The test table in the README is the full specification.

### FullJitter

*Traced with attempt 3, base 200 ms, ceiling 10 s and the random number 0.25*

![Line-by-line walkthrough of FullJitter](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public static TimeSpan FullJitter(int attempt, TimeSpan baseDelay, TimeSpan maxDelay, double random)
{
    if (random < 0 || random >= 1) throw new ArgumentOutOfRangeException(nameof(random),
        "Expected 0 <= random < 1.");

    var ceiling = Exponential(attempt, baseDelay, maxDelay);
    return TimeSpan.FromTicks((long)(ceiling.Ticks * random));
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The contract of the random number: from 0 up to, but not including, 1. That is what Random.NextDouble() returns. | `0.25: fine` |
| 6 | The exponential delay is the upper limit of the wait. | `ceiling = 800 ms` |
| 7 | A random share of it. The cast to long drops the fraction of a tick. | `800 ms x 0.25 = 200 ms` |

**Why it is written this way**

- The random number is a parameter, not `new Random()` inside. The function stays pure, a test can say 'with 0.25 the answer is exactly 200 ms', and the caller decides where randomness comes from.
- On .NET Framework, `Random` objects created in the same millisecond start with the same seed and produce the same sequence. A hundred threads each doing `new Random().NextDouble()` would all get the same 'random' delay. One shared generator behind a lock avoids that; modern .NET has `Random.Shared`.
- A wait of zero is possible and intended. Across many clients the waits are spread evenly over the whole interval, which is what protects the server.
- If you need a minimum wait, use 'equal jitter': `ceiling / 2 + random * ceiling / 2`.

## Exercise 2

### IsTransient

*Traced with a dropped connection, a 503, a 400, and a NullReferenceException*

![Line-by-line walkthrough of IsTransient](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
public static bool IsTransient(Exception error)
{
    switch (error)
    {
        case HttpRequestException _:
        case TimeoutException _:
        case OperationCanceledException _:
            return true;

        case ApiException api:
            var status = (int)api.StatusCode;
            return status == 408 || status == 429 || status == 500 || status == 502 || status == 503 || status == 504;

        default:
            return false;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Decide by the type of the exception. | `error = HttpRequestException` |
| 5–8 | Three cases share one answer: the network failed, or no answer came in time. | `returns true` |
| 10 | Second call: the server answered with an error status. The variable 'api' is typed. | `api.StatusCode = 503` |
| 12 | Only these six statuses may be different next time. | `503: returns true`<br>`400: returns false` |
| 14 | Everything else, and null, is not transient. That includes every bug. | `NullReferenceException:`<br>`returns false` |

**Why it is written this way**

- The list is a whitelist. An error is retried only if it is known to be worth retrying. The opposite ('retry everything except ...') retries bugs.
- `TaskCanceledException` inherits from `OperationCanceledException`, so one case covers both. HttpClient reports its timeout this way.
- This method cannot tell a timeout from a cancellation the caller asked for; it has no token. That check belongs to the retry loop, which has one.
- 501 Not Implemented and 505 are 5xx statuses that will never heal, which is why the code lists statuses and does not test `status >= 500`.
- Whether a timeout may be retried also depends on the operation being idempotent. This classifier answers 'might it work next time?'. 'Is it safe to do twice?' is a separate question that only the caller can answer.

### DelayFor

*Traced with a 429 that says 'Retry-After: 30' while the planned delay is 2 s*

![Line-by-line walkthrough of DelayFor](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
public static TimeSpan DelayFor(Exception error, TimeSpan planned)
{
    if (error is ApiException api && api.RetryAfter.HasValue && api.RetryAfter.Value > planned)
    {
        return api.RetryAfter.Value;
    }

    return planned;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Is it an API error? If so, 'api' is available in the rest of the condition. | `yes` |
| 3 | Did the server send a Retry-After? | `RetryAfter = 30 s` |
| 3 | And is it longer than what we planned ourselves? | `30 s > 2 s: true` |
| 5 | Then the server's wish wins. | `returns 30 s` |
| 8 | In every other case: our own plan. | `no Retry-After: 2 s` |

**Why it is written this way**

- The longer of the two, never the shorter. If the server says 1 second and our backoff has already reached 8, coming back early would undo the backoff.
- Servers that send `Retry-After` often enforce it. Ignoring it tends to turn a 429 into a longer ban.
- `&&` evaluates left to right and stops at the first false, so `.Value` is only read after `.HasValue` was true.

## Exercise 3

### RetryPolicy.ExecuteAsync

*Traced with maxAttempts 3: attempt 1 fails with a 503, attempt 2 succeeds. Then with a 400*

![Line-by-line walkthrough of RetryPolicy.ExecuteAsync](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public async Task<T> ExecuteAsync<T>(Func<int, CancellationToken, Task<T>> action,
    CancellationToken ct = default(CancellationToken))
{
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            return await action(attempt, ct).ConfigureAwait(false);
        }
        catch (Exception error) when (attempt < _maxAttempts && !ct.IsCancellationRequested && _shouldRetry(error))
        {
            var delay = Transient.DelayFor(error, _delayAfterAttempt(attempt));
            await _sleep(delay, ct).ConfigureAwait(false);
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | A loop without an end condition. It ends by 'return' or by an exception. | `attempt = 1` |
| 8 | Run the action. If it succeeds, its result is returned and the loop is over. | `throws ApiException(503)` |
| 10 | The filter. Not the last attempt? Caller not cancelled? Error worth retrying? All three: catch it. | `1 < 3: true`<br>`not cancelled: true`<br>`transient: true` |
| 12 | How long to wait: the plan for this attempt, or the server's Retry-After if longer. | `delay = 1 s` |
| 13 | Wait. The token is passed on, so a shutdown interrupts the wait. |  |
| 8 | Round two. | `attempt = 2: returns 42` |
| 10 | Other run: a 400. The filter is false, so the exception is not caught at all. | `transient: false`<br>`ApiException(400) leaves` |

**Why it is written this way**

- An exception filter (`when`) is checked before the exception is caught. When it is false, the exception continues as if there were no `catch`, with its original stack trace. There is no `throw` anywhere in this method.
- All three 'stop' conditions are in one place. The last attempt, a cancelled caller and a non-retryable error behave identically: the original error comes out, immediately.
- Because the filter is false on the last attempt, there is no wait after the final failure.
- `_sleep` is injected. In production it is `Task.Delay`; in the tests it records the requested delays and returns at once, which is how eleven retry tests run in milliseconds.
- The attempt number is passed to the action. That is handy for logging, and for a fresh timestamp or signature per attempt.
- `ConfigureAwait(false)` on both awaits: this is library code (module 22, exercise 4).

## Exercise 4

### WithTimeoutAsync

*Traced with a call that never answers and a timeout of 50 ms. Then with a caller that cancels*

![Line-by-line walkthrough of WithTimeoutAsync](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public static async Task<T> WithTimeoutAsync<T>(Func<CancellationToken, Task<T>> action,
    TimeSpan timeout, CancellationToken ct = default(CancellationToken))
{
    using (var linked = CancellationTokenSource.CreateLinkedTokenSource(ct))
    {
        linked.CancelAfter(timeout);

        try
        {
            return await action(linked.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException error) when (!ct.IsCancellationRequested && linked.IsCancellationRequested)
        {
            throw new TimeoutException("No answer within " + timeout.TotalMilliseconds + " ms.",
                error);
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | A new token source that is cancelled whenever the caller's token is. | `linked: not cancelled` |
| 6 | And additionally when the time is up. This starts a timer. | `timer: 50 ms` |
| 10 | The action gets the LINKED token, so either event stops it. | `waiting ...` |
| 12 | 50 ms later the timer fires, and the action stops with a cancellation. | `OperationCanceledException` |
| 12 | Who cancelled? The caller did not, the linked source did: it was the timer. | `caller: no`<br>`linked: yes` |
| 14 | Report it as what it is, and keep the original exception inside. | `TimeoutException` |
| 12 | Other run: the caller cancels. The filter is false; the cancellation passes through untouched. | `caller: yes`<br>`OperationCanceledException leaves` |
| 4 | In every case the 'using' disposes the source, which stops and frees the timer. |  |

**Why it is written this way**

- A timeout and a cancellation arrive as the same exception type but mean opposite things. A timeout says 'try again'; a cancellation says 'stop'. Converting the timeout into `TimeoutException` lets the retry classifier treat them differently.
- The filter checks the caller's token first. If both happen at nearly the same moment, the caller's wish to stop wins.
- Cancelling through the token actually stops the work: the HTTP request is aborted, the SQL command is cancelled. `Task.WhenAny(work, Task.Delay(timeout))` only stops *waiting*; the work continues in the background.
- A `CancellationTokenSource` with a timer or a link must be disposed. Otherwise the timer and the registration on the caller's token stay alive until the caller's token is garbage collected.
- Modern .NET offers `task.WaitAsync(timeout)` and `cts.CancelAfter`, and resilience libraries wrap this pattern. On .NET Framework this method is the pattern.

## Exercise 5

### IdempotentEndpoint.HandleAsync

*Traced with key 'key-1': the first request, then the same request again*

![Line-by-line walkthrough of IdempotentEndpoint.HandleAsync](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public async Task<StoredResponse> HandleAsync(string key, string body,
    Func<Task<StoredResponse>> action)
{
    if (string.IsNullOrEmpty(key)) return new StoredResponse(400, "Idempotency-Key is required");

    var fingerprint = Fingerprint.Of(body);
    var existing = _store.TryBegin(key, fingerprint);

    if (existing != null)
    {
        if (existing.Fingerprint != fingerprint) return new StoredResponse(422,
            "Idempotency-Key was used with a different request");
        if (existing.Response == null) return new StoredResponse(409,
            "The first request with this key is still running");
        return existing.Response;
    }

    StoredResponse response;
    try
    {
        response = await action().ConfigureAwait(false);
    }
    catch
    {
        _store.Abandon(key);
        throw;
    }

    if (response.StatusCode >= 500)
    {
        _store.Abandon(key);
    }
    else
    {
        _store.Complete(key, response);
    }

    return response;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | No key: refuse. Nothing is stored and no work is done. | `key = "key-1": fine` |
| 6 | A hash of the body, to recognise 'the same request' later. | `fingerprint =`<br>` a 64-character hash` |
| 7 | The atomic step: check the key and claim it in one operation. | `returns null: the key is ours` |
| 9 | Not null would mean: somebody was here before. Skipped on the first request. | `null: skip` |
| 21 | Only the owner of the claim runs the real work. | `creates order 12`<br>`response = 201` |
| 29 | Did our own side fail? Then the claim would be erased. | `201: no` |
| 35 | Store the full answer next to the key. | `key-1 -> 201, order 12` |
| 7 | The repeat: same key, same body. | `returns the stored record` |
| 11 | A different body under the same key would be refused here. | `same: continue` |
| 13 | No answer yet would mean the first request is still running. | `there is one: continue` |
| 15 | Hand back the first answer. The action is never called. | `201, order 12`<br>`orders created: 1` |

**Why it is written this way**

- `TryBegin` checks and claims in one atomic step. With 'look first, then write' as two steps, two simultaneous requests could both find nothing and both do the work. In SQL Server the atomic step is an `INSERT` into a table with a unique key.
- The stored answer, not just the key, is what makes a retry useful. The client is retrying because it never received the answer, including the id of what was created.
- A business answer below 500 ('out of stock', 409) is a real result of the operation and is remembered. A 5xx or an exception means the operation did not complete, so the claim is released and the retry gets a real second chance.
- `catch { Abandon; throw; }` has no exception variable and a bare `throw`: whatever went wrong continues upwards unchanged.
- What this cannot fix: if the process dies after the action committed but before `Complete`, the key stays 'running'. In production the claim, the work and the stored answer go into one database transaction, or the in-progress record gets an expiry time.
- Stripe, PayPal and most payment APIs work this way. The header name `Idempotency-Key` is a widely used convention.

## Exercise 6

### ProductionTally.Apply

*Traced with readings #1 = 1000, #2 = 1005, #2 again, then #3 = 4 after a controller restart*

![Line-by-line walkthrough of ProductionTally.Apply](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public bool Apply(CounterReading reading)
{
    if (!_machines.TryGetValue(reading.MachineId, out var state))
    {
        _machines[reading.MachineId] = new MachineState { LastSequence = reading.Sequence,
            LastTotal = reading.TotalCount };
        return true;
    }

    if (reading.Sequence <= state.LastSequence) return false;

    var made = reading.TotalCount >= state.LastTotal
        ? reading.TotalCount - state.LastTotal
        : reading.TotalCount;

    state.Produced += made;
    state.LastSequence = reading.Sequence;
    state.LastTotal = reading.TotalCount;
    return true;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | First reading for this machine: nothing is known yet. | `press-4: unknown` |
| 5 | Remember it as the starting point. Produced stays 0. | `LastSequence = 1`<br>`LastTotal = 1000`<br>`Produced = 0` |
| 10 | Reading #2: is it newer than what was applied? | `2 <= 1: no, continue` |
| 12 | The counter went up: the difference is what was made. | `1005 - 1000 = 5` |
| 16–18 | Add it, and remember this reading as the newest. | `Produced = 5`<br>`LastSequence = 2`<br>`LastTotal = 1005` |
| 10 | Reading #2 arrives a second time. | `2 <= 2: yes` |
| 10 | A duplicate, or a late message. Ignored; nothing changes. | `Produced = 5` |
| 14 | Reading #3 shows 4: lower than 1005. The counter was reset, so all 4 are new. | `made = 4` |
| 16 |  | `Produced = 9` |

**Why it is written this way**

- The message carries a fact ('the counter shows 1005'), so applying it is naturally safe to repeat. The sequence check only has to answer 'is this newer than what I have?'.
- One comparison handles two problems. A duplicate has the same sequence number as the last applied reading; a late message has a lower one. Both fail `Sequence > LastSequence`.
- A lost message costs nothing. The next reading's total still contains the parts from the lost one, so the difference covers the gap.
- `state` is a class instance that lives in the dictionary. Changing its fields changes the stored object; nothing has to be written back.
- The reset rule assumes the counter restarted at zero. If more than one reset can happen between two readings, parts are missed. Machines that matter usually also report a boot counter; then the pair (boot, total) makes this exact.
- The first reading counts as zero production on purpose: what the machine made before the tally started listening is unknown. If the shift start is known, store the counter value at shift start instead.
- In production this state is a table row per machine, and the update runs as `UPDATE ... WHERE MachineId = @id AND LastSequence < @sequence`. The database then enforces the same rule even with several consumers.

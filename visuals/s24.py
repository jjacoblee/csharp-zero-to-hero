from lib import *


class S24E1a(Sol):
    title = "24 · Solution 1 · Exponential"
    goal = "Traced with attempt 4, base 200 ms, ceiling 10 s. Then with attempt 1000"
    module, anchor = "24", "public static TimeSpan Exponential"
    steps = [
        ("attempt < 1", "Attempts are counted from 1. Anything lower is a programming mistake by the caller.", "attempt = 4: fine"),
        ("var delay = baseDelay", "Attempt 1 waits exactly the base delay.", "delay = 200 ms"),
        ("for (var i = 1", "One doubling for every attempt after the first. The loop also stops once the ceiling is reached.", "i = 1, 2, 3"),
        ("delay.Ticks * 2", "Double it, in whole ticks.", "400 ms, 800 ms, 1600 ms"),
        ("delay < maxDelay ?", "Below the ceiling: return the delay.", "returns 1600 ms"),
        ("delay < maxDelay;", "Second call, attempt 1000: after six doublings the delay passes 10 s and the loop ends.", "12.8 s >= 10 s: stop"),
        ("delay < maxDelay ?", "At or above the ceiling: return the ceiling.", "returns 10 s"),
    ]
    why = [
        "The loop condition `delay < maxDelay` is the overflow protection. The delay can never be doubled more than once beyond the ceiling, so `Ticks * 2` stays far from the limit of `long`, whatever the attempt number.",
        "The shorter `baseDelay.Ticks * Math.Pow(2, attempt - 1)` works for small numbers and throws `OverflowException` for large ones. Large attempt numbers happen exactly during long outages, when a crash in the retry code is least welcome.",
        "`TimeSpan * 2` is an operator on modern .NET only. Arithmetic on `Ticks` compiles everywhere and has no rounding.",
        "No clock, no randomness, no state: a pure function. The test table in the README is the full specification.",
    ]


class S24E1b(Sol):
    title = "24 · Solution 1 · FullJitter"
    goal = "Traced with attempt 3, base 200 ms, ceiling 10 s and the random number 0.25"
    module, anchor = "24", "public static TimeSpan FullJitter"
    steps = [
        ("random < 0 || random >= 1", "The contract of the random number: from 0 up to, but not including, 1. That is what Random.NextDouble() returns.", "0.25: fine"),
        ("var ceiling", "The exponential delay is the upper limit of the wait.", "ceiling = 800 ms"),
        ("ceiling.Ticks * random", "A random share of it. The cast to long drops the fraction of a tick.", "800 ms x 0.25 = 200 ms"),
    ]
    why = [
        "The random number is a parameter, not `new Random()` inside. The function stays pure, a test can say 'with 0.25 the answer is exactly 200 ms', and the caller decides where randomness comes from.",
        "On .NET Framework, `Random` objects created in the same millisecond start with the same seed and produce the same sequence. A hundred threads each doing `new Random().NextDouble()` would all get the same 'random' delay. One shared generator behind a lock avoids that; modern .NET has `Random.Shared`.",
        "A wait of zero is possible and intended. Across many clients the waits are spread evenly over the whole interval, which is what protects the server.",
        "If you need a minimum wait, use 'equal jitter': `ceiling / 2 + random * ceiling / 2`.",
    ]


class S24E2a(Sol):
    title = "24 · Solution 2 · IsTransient"
    goal = "Traced with a dropped connection, a 503, a 400, and a NullReferenceException"
    module, anchor = "24", "public static bool IsTransient"
    steps = [
        ("switch (error)", "Decide by the type of the exception.", "error = HttpRequestException"),
        (("case HttpRequestException _", "return true"), "Three cases share one answer: the network failed, or no answer came in time.", "returns true"),
        ("case ApiException api", "Second call: the server answered with an error status. The variable 'api' is typed.", "api.StatusCode = 503"),
        ("status == 408", "Only these six statuses may be different next time.", "503: returns true\n400: returns false"),
        ("default", "Everything else, and null, is not transient. That includes every bug.", "NullReferenceException:\nreturns false"),
    ]
    why = [
        "The list is a whitelist. An error is retried only if it is known to be worth retrying. The opposite ('retry everything except ...') retries bugs.",
        "`TaskCanceledException` inherits from `OperationCanceledException`, so one case covers both. HttpClient reports its timeout this way.",
        "This method cannot tell a timeout from a cancellation the caller asked for; it has no token. That check belongs to the retry loop, which has one.",
        "501 Not Implemented and 505 are 5xx statuses that will never heal, which is why the code lists statuses and does not test `status >= 500`.",
        "Whether a timeout may be retried also depends on the operation being idempotent. This classifier answers 'might it work next time?'. 'Is it safe to do twice?' is a separate question that only the caller can answer.",
    ]


class S24E2b(Sol):
    title = "24 · Solution 2 · DelayFor"
    goal = "Traced with a 429 that says 'Retry-After: 30' while the planned delay is 2 s"
    module, anchor = "24", "public static TimeSpan DelayFor"
    steps = [
        ("error is ApiException api", "Is it an API error? If so, 'api' is available in the rest of the condition.", "yes"),
        ("api.RetryAfter.HasValue", "Did the server send a Retry-After?", "RetryAfter = 30 s"),
        ("api.RetryAfter.Value > planned", "And is it longer than what we planned ourselves?", "30 s > 2 s: true"),
        ("return api.RetryAfter.Value", "Then the server's wish wins.", "returns 30 s"),
        ("return planned", "In every other case: our own plan.", "no Retry-After: 2 s"),
    ]
    why = [
        "The longer of the two, never the shorter. If the server says 1 second and our backoff has already reached 8, coming back early would undo the backoff.",
        "Servers that send `Retry-After` often enforce it. Ignoring it tends to turn a 429 into a longer ban.",
        "`&&` evaluates left to right and stops at the first false, so `.Value` is only read after `.HasValue` was true.",
    ]


class S24E3(Sol):
    title = "24 · Solution 3 · RetryPolicy.ExecuteAsync"
    goal = "Traced with maxAttempts 3: attempt 1 fails with a 503, attempt 2 succeeds. Then with a 400"
    module, anchor = "24", "ExecuteAsync<T>(Func<int, CancellationToken"
    steps = [
        ("for (var attempt = 1", "A loop without an end condition. It ends by 'return' or by an exception.", "attempt = 1"),
        ("return await action", "Run the action. If it succeeds, its result is returned and the loop is over.", "throws ApiException(503)"),
        ("attempt < _maxAttempts", "The filter. Not the last attempt? Caller not cancelled? Error worth retrying? All three: catch it.", "1 < 3: true\nnot cancelled: true\ntransient: true"),
        ("Transient.DelayFor", "How long to wait: the plan for this attempt, or the server's Retry-After if longer.", "delay = 1 s"),
        ("await _sleep", "Wait. The token is passed on, so a shutdown interrupts the wait.", ""),
        ("return await action", "Round two.", "attempt = 2: returns 42"),
        ("attempt < _maxAttempts", "Other run: a 400. The filter is false, so the exception is not caught at all.", "transient: false\nApiException(400) leaves"),
    ]
    why = [
        "An exception filter (`when`) is checked before the exception is caught. When it is false, the exception continues as if there were no `catch`, with its original stack trace. There is no `throw` anywhere in this method.",
        "All three 'stop' conditions are in one place. The last attempt, a cancelled caller and a non-retryable error behave identically: the original error comes out, immediately.",
        "Because the filter is false on the last attempt, there is no wait after the final failure.",
        "`_sleep` is injected. In production it is `Task.Delay`; in the tests it records the requested delays and returns at once, which is how eleven retry tests run in milliseconds.",
        "The attempt number is passed to the action. That is handy for logging, and for a fresh timestamp or signature per attempt.",
        "`ConfigureAwait(false)` on both awaits: this is library code (module 22, exercise 4).",
    ]


class S24E4(Sol):
    title = "24 · Solution 4 · WithTimeoutAsync"
    goal = "Traced with a call that never answers and a timeout of 50 ms. Then with a caller that cancels"
    module, anchor = "24", "WithTimeoutAsync<T>(Func<CancellationToken"
    steps = [
        ("CreateLinkedTokenSource(ct)", "A new token source that is cancelled whenever the caller's token is.", "linked: not cancelled"),
        ("linked.CancelAfter(timeout)", "And additionally when the time is up. This starts a timer.", "timer: 50 ms"),
        ("action(linked.Token)", "The action gets the LINKED token, so either event stops it.", "waiting ..."),
        ("catch (OperationCanceledException error)", "50 ms later the timer fires, and the action stops with a cancellation.", "OperationCanceledException"),
        ("!ct.IsCancellationRequested && linked", "Who cancelled? The caller did not, the linked source did: it was the timer.", "caller: no\nlinked: yes"),
        ("throw new TimeoutException", "Report it as what it is, and keep the original exception inside.", "TimeoutException"),
        ("!ct.IsCancellationRequested && linked", "Other run: the caller cancels. The filter is false; the cancellation passes through untouched.", "caller: yes\nOperationCanceledException leaves"),
        ("using (var linked", "In every case the 'using' disposes the source, which stops and frees the timer.", ""),
    ]
    why = [
        "A timeout and a cancellation arrive as the same exception type but mean opposite things. A timeout says 'try again'; a cancellation says 'stop'. Converting the timeout into `TimeoutException` lets the retry classifier treat them differently.",
        "The filter checks the caller's token first. If both happen at nearly the same moment, the caller's wish to stop wins.",
        "Cancelling through the token actually stops the work: the HTTP request is aborted, the SQL command is cancelled. `Task.WhenAny(work, Task.Delay(timeout))` only stops *waiting*; the work continues in the background.",
        "A `CancellationTokenSource` with a timer or a link must be disposed. Otherwise the timer and the registration on the caller's token stay alive until the caller's token is garbage collected.",
        "Modern .NET offers `task.WaitAsync(timeout)` and `cts.CancelAfter`, and resilience libraries wrap this pattern. On .NET Framework this method is the pattern.",
    ]


class S24E5(Sol):
    title = "24 · Solution 5 · IdempotentEndpoint.HandleAsync"
    goal = "Traced with key 'key-1': the first request, then the same request again"
    module, anchor = "24", "HandleAsync(string key, string body"
    steps = [
        ("string.IsNullOrEmpty(key)", "No key: refuse. Nothing is stored and no work is done.", 'key = "key-1": fine'),
        ("Fingerprint.Of(body)", "A hash of the body, to recognise 'the same request' later.", "fingerprint =\n a 64-character hash"),
        ("_store.TryBegin", "The atomic step: check the key and claim it in one operation.", "returns null: the key is ours"),
        ("existing != null", "Not null would mean: somebody was here before. Skipped on the first request.", "null: skip"),
        ("response = await action()", "Only the owner of the claim runs the real work.", "creates order 12\nresponse = 201"),
        ("response.StatusCode >= 500", "Did our own side fail? Then the claim would be erased.", "201: no"),
        ("_store.Complete", "Store the full answer next to the key.", "key-1 -> 201, order 12"),
        ("_store.TryBegin", "The repeat: same key, same body.", "returns the stored record"),
        ("existing.Fingerprint != fingerprint", "A different body under the same key would be refused here.", "same: continue"),
        ("existing.Response == null", "No answer yet would mean the first request is still running.", "there is one: continue"),
        ("return existing.Response", "Hand back the first answer. The action is never called.", "201, order 12\norders created: 1"),
    ]
    why = [
        "`TryBegin` checks and claims in one atomic step. With 'look first, then write' as two steps, two simultaneous requests could both find nothing and both do the work. In SQL Server the atomic step is an `INSERT` into a table with a unique key.",
        "The stored answer, not just the key, is what makes a retry useful. The client is retrying because it never received the answer, including the id of what was created.",
        "A business answer below 500 ('out of stock', 409) is a real result of the operation and is remembered. A 5xx or an exception means the operation did not complete, so the claim is released and the retry gets a real second chance.",
        "`catch { Abandon; throw; }` has no exception variable and a bare `throw`: whatever went wrong continues upwards unchanged.",
        "What this cannot fix: if the process dies after the action committed but before `Complete`, the key stays 'running'. In production the claim, the work and the stored answer go into one database transaction, or the in-progress record gets an expiry time.",
        "Stripe, PayPal and most payment APIs work this way. The header name `Idempotency-Key` is a widely used convention.",
    ]


class S24E6(Sol):
    title = "24 · Solution 6 · ProductionTally.Apply"
    goal = "Traced with readings #1 = 1000, #2 = 1005, #2 again, then #3 = 4 after a controller restart"
    module, anchor = "24", "public bool Apply(CounterReading"
    steps = [
        ("!_machines.TryGetValue", "First reading for this machine: nothing is known yet.", "press-4: unknown"),
        ("new MachineState", "Remember it as the starting point. Produced stays 0.", "LastSequence = 1\nLastTotal = 1000\nProduced = 0"),
        ("reading.Sequence <= state.LastSequence", "Reading #2: is it newer than what was applied?", "2 <= 1: no, continue"),
        ("var made", "The counter went up: the difference is what was made.", "1005 - 1000 = 5"),
        (("state.Produced += made", "state.LastTotal"), "Add it, and remember this reading as the newest.", "Produced = 5\nLastSequence = 2\nLastTotal = 1005"),
        ("reading.Sequence <= state.LastSequence", "Reading #2 arrives a second time.", "2 <= 2: yes"),
        ("return false", "A duplicate, or a late message. Ignored; nothing changes.", "Produced = 5"),
        (": reading.TotalCount", "Reading #3 shows 4: lower than 1005. The counter was reset, so all 4 are new.", "made = 4"),
        ("state.Produced += made", "", "Produced = 9"),
    ]
    why = [
        "The message carries a fact ('the counter shows 1005'), so applying it is naturally safe to repeat. The sequence check only has to answer 'is this newer than what I have?'.",
        "One comparison handles two problems. A duplicate has the same sequence number as the last applied reading; a late message has a lower one. Both fail `Sequence > LastSequence`.",
        "A lost message costs nothing. The next reading's total still contains the parts from the lost one, so the difference covers the gap.",
        "`state` is a class instance that lives in the dictionary. Changing its fields changes the stored object; nothing has to be written back.",
        "The reset rule assumes the counter restarted at zero. If more than one reset can happen between two readings, parts are missed. Machines that matter usually also report a boot counter; then the pair (boot, total) makes this exact.",
        "The first reading counts as zero production on purpose: what the machine made before the tally started listening is unknown. If the shift start is known, store the counter value at shift start instead.",
        "In production this state is a table row per machine, and the update runs as `UPDATE ... WHERE MachineId = @id AND LastSequence < @sequence`. The database then enforces the same rule even with several consumers.",
    ]

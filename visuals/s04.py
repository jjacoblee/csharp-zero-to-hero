from lib import *


class S04E1(Sol):
    title = "04 · Solution 1 · RunAllAsync"
    goal = "Traced with three jobs that each take one second"
    module, anchor = "04", "RunAllAsync<T>("
    steps = [
        (0, "Each job is a Func<Task<T>>: a function that STARTS some work when it is called and returns its task.", "jobs = [jobA, jobB, jobC]\nnothing is running yet"),
        (2, "Select(job => job()) calls each function. But Select is lazy: on its own it would call nothing.", "tasks = (a recipe, not yet run)"),
        (2, "ToArray forces the loop to happen now. All three jobs are started, one right after the other.", "tasks = [A running,\n         B running,\n         C running]"),
        (3, "WhenAll gives ONE task that completes when all of them have. await frees the thread meanwhile.", "waiting about 1 second\n(not 3)"),
        (3, "The result is an array in the same order as the jobs, whichever finished first.", "result = [a, b, c]"),
    ]
    why = [
        "Starting and awaiting are two separate moments. Start everything first, await afterwards: that is what makes the work overlap.",
        "`foreach (var job in jobs) results.Add(await job());` would run them one after another: three seconds instead of one.",
        "Without `ToArray`, the tasks would be created lazily inside `WhenAll`. It works, but the explicit array makes the moment of starting visible and avoids starting twice if the sequence is enumerated again.",
    ]


class S04E2(Sol):
    title = "04 · Solution 2 · WithTimeoutAsync"
    goal = "Traced with an operation that takes 10 seconds and a timeout of 2 seconds"
    module, anchor = "04", "WithTimeoutAsync<T>("
    steps = [
        (2, "A CancellationTokenSource is the 'stop button'. Its Token is the wire that leads to the work.", "cts created\ncancelled = false"),
        (3, "Start the operation and hand it the token, so it CAN be told to stop later.", "task = running (needs 10 s)"),
        (6, "WaitAsync waits for the task, but gives up with a TimeoutException after the timeout.", "waiting, limit 2 s"),
        (8, "Two seconds pass. We stopped WAITING, but the operation itself is still running in the background.", "TimeoutException\ntask = still running!"),
        (10, "So press the stop button. A well-behaved operation notices the token and ends.", "cancelled = true\ntask = stopping"),
        (11, "'throw;' passes the same TimeoutException on to the caller, stack trace intact.", "caller sees TimeoutException"),
        (2, "'using' disposes the source when the method ends, on every path.", "cts disposed"),
    ]
    why = [
        "A timeout without cancellation only hides the problem: the slow work keeps consuming a connection, memory or CPU after you stopped caring.",
        "`throw;` rethrows the original exception. `throw ex;` would reset its stack trace.",
        "If the operation finishes in time, line 7 returns its result and the `catch` never runs.",
    ]


class S04E3(Sol):
    title = "04 · Solution 3 · RetryAsync"
    goal = "Traced with maxAttempts = 3 and an operation that fails twice, then succeeds"
    module, anchor = "04", "RetryAsync<T>("
    steps = [
        (2, "Guard first: fewer than one attempt makes no sense.", "maxAttempts = 3"),
        (4, "A loop with no end condition. It can only be left by 'return' or by an exception.", "attempt = 1"),
        (8, "Attempt 1 throws.", "attempt = 1\noperation throws"),
        (10, "The 'when' filter decides whether to catch: not a cancellation, and attempts are left? Yes.", "1 < 3: caught\nloop again"),
        (8, "Attempt 2 throws as well, is caught the same way.", "attempt = 2\n2 < 3: caught"),
        (8, "Attempt 3 succeeds: return leaves the loop and the method.", "attempt = 3\nreturns the result"),
        (10, "Had attempt 3 failed too: 3 < 3 is false, the filter says no, and the exception reaches the caller.", "attempt = 3\n3 < 3: NOT caught"),
    ]
    why = [
        "An exception **filter** (`when`) runs before the catch. When it says no, the exception continues as if there were no `catch`, with its original stack trace.",
        "`OperationCanceledException` is excluded: if someone cancelled the work, retrying it is the opposite of what they asked for.",
        "The empty catch block is intentional here: all the logic is in the filter. In real code you would log the attempt and wait a little before retrying.",
    ]


class S04E4(Sol):
    title = "04 · Solution 4 · MapConcurrentAsync"
    goal = "Traced with 5 items and maxConcurrency = 2"
    module, anchor = "04", "MapConcurrentAsync<T, TResult>("
    steps = [
        (4, "A semaphore is a counter of free slots. Here: two.", "free slots = 2"),
        ((6, 17), "One async function per item is created, and ToArray starts all five at once...", "5 tasks started"),
        (8, "...but each must take a slot first. Two get one immediately, three wait here without blocking a thread.", "free slots = 0\nrunning: 1, 2\nwaiting: 3, 4, 5"),
        (11, "Only the two holders are doing the real work.", "in flight = 2"),
        ((13, 16), "When one finishes, 'finally' gives the slot back, even if the work threw.", "item 1 done\nfree slots = 1"),
        (8, "A waiting task takes the freed slot at once.", "free slots = 0\nrunning: 2, 3"),
        (19, "WhenAll collects the results, in the order of the items.", "result = [r1, r2, r3, r4, r5]"),
    ]
    why = [
        "Starting everything and letting a semaphore hold most of it back is simpler than managing a queue of workers by hand.",
        "`try`/`finally` guarantees the slot is returned. If one failure leaked a slot, the method would get slower with every error and finally hang.",
        "`await gate.WaitAsync()` waits without occupying a thread. `gate.Wait()` would block one thread per waiting item.",
    ]


class S04E5(Sol):
    title = "04 · Solution 5 · ReadAllPagesAsync"
    goal = "Traced with page 1 = [a, b], page 2 = [c], page 3 = empty"
    module, anchor = "04", "ReadAllPagesAsync<T>("
    steps = [
        (0, "IAsyncEnumerable<T>: a sequence whose items arrive over time. The caller reads it with 'await foreach'.", "nothing fetched yet"),
        (4, "The first page is fetched only when the caller asks for the first item.", "page = 1\nitems = [a, b]"),
        (9, "yield return hands one item to the caller and PAUSES here until the next one is requested.", "caller receives a\nthen b"),
        (4, "Page 1 is used up, so the loop fetches page 2.", "page = 2\nitems = [c]"),
        (9, "And hands out its item.", "caller receives c"),
        ((4, 5), "Page 3 is empty: yield break ends the sequence. The caller's loop finishes.", "page = 3\nitems = [ ]\ndone"),
    ]
    why = [
        "The caller sees a simple stream of items and never has to know that paging exists.",
        "It is lazy: if the caller stops after the first item (`break`), pages 2 and 3 are never requested.",
        "Collecting everything into a list first would hold all pages in memory and make the caller wait for the last page before seeing the first item.",
    ]


class S04E6(Sol):
    title = "04 · Solution 6 · FirstSuccessfulAsync"
    goal = "Traced with three tasks: A fails after 1 s, B succeeds after 2 s, C succeeds after 5 s"
    module, anchor = "04", "FirstSuccessfulAsync<T>("
    steps = [
        ((2, 3), "Copy the tasks into a list we can remove from. No tasks at all is the caller's mistake.", "pending = [A, B, C]"),
        (5, "Failures are collected in case nobody succeeds.", "errors = [ ]"),
        (8, "WhenAny completes as soon as ONE task is finished, whether it succeeded or failed.", "finished = A (failed)"),
        (9, "Take it out of the list so the next WhenAny looks only at the others.", "pending = [B, C]"),
        (16, "A failed: remember its exception and go round again.", "errors = [A's error]"),
        (8, "Next to finish is B.", "finished = B (success)\npending = [C]"),
        ((11, 13), "B succeeded: its Result is ready, so reading it does not block. We have a winner.", "returns B's value\n(C is not awaited)"),
        (19, "Only if EVERY task failed do we arrive here, and report all the errors together.", "AggregateException(errors)"),
    ]
    why = [
        "`Task.WhenAny` alone returns the first task to *finish*, which may be a failure. The loop is what turns that into the first to *succeed*.",
        "`.Result` is normally dangerous because it blocks. Here it is safe: `IsCompletedSuccessfully` proved the task is already done.",
        "Removing the finished task matters. Otherwise `WhenAny` would return the same finished task forever.",
    ]

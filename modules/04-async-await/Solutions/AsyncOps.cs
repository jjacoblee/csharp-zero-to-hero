namespace M04.Async.Solutions;

public static class AsyncOps
{
    // EXERCISE 1: Start ALL jobs at once and return their results in the same order as the jobs.
    //   (Promise.all(jobs.map(j => j())))
    public static async Task<T[]> RunAllAsync<T>(IEnumerable<Func<Task<T>>> jobs)
    {
        var tasks = jobs.Select(job => job()).ToArray(); // ToArray starts them all NOW
        return await Task.WhenAll(tasks);
    }

    // EXERCISE 2: Run the operation with a deadline.
    //   - finished in time -> return its result
    //   - too slow -> CANCEL the token you handed to the operation, then throw TimeoutException
    //   Hints: CancellationTokenSource, Task.WaitAsync(timeout).
    public static async Task<T> WithTimeoutAsync<T>(Func<CancellationToken, Task<T>> operation, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource();
        var task = operation(cts.Token);
        try
        {
            return await task.WaitAsync(timeout);
        }
        catch (TimeoutException)
        {
            cts.Cancel(); // tell the abandoned work to stop, otherwise it keeps running in the background
            throw;
        }
    }

    // EXERCISE 3: Retry. Call operation(attempt) with attempt = 1, 2, ... until it succeeds.
    //   - after maxAttempts failures, let the LAST exception escape
    //   - never retry an OperationCanceledException: cancellation means stop
    //   - maxAttempts < 1 -> ArgumentOutOfRangeException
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
                // swallowed: loop and try again. A real one would back off here (module 13).
            }
        }
    }

    // EXERCISE 4: Like RunAllAsync, but with a throttle: at most maxConcurrency selectors may be
    //   in flight at any moment. Results keep the input order.
    //   Hint: SemaphoreSlim.WaitAsync / Release in try/finally.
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

    // EXERCISE 5: An async stream over a paginated API. fetchPage(1), fetchPage(2), ... each return a
    //   page of items; an EMPTY page means "no more". Yield every item, and fetch lazily: a consumer
    //   that stops after 3 items must not cause page 99 to be fetched.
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

    // EXERCISE 6: Promise.any. Return the result of the first task that completes SUCCESSFULLY.
    //   Failed tasks are skipped. If every task fails, throw an AggregateException holding all errors.
    //   An empty input throws ArgumentException.
    //   Hint: loop over Task.WhenAny, removing finished tasks.
    public static async Task<T> FirstSuccessfulAsync<T>(IEnumerable<Task<T>> tasks)
    {
        var pending = tasks.ToList();
        if (pending.Count == 0) throw new ArgumentException("At least one task is required.", nameof(tasks));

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
}

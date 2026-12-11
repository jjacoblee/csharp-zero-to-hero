namespace M04.Async.Exercises;

public static class AsyncOps
{
    // EXERCISE 1: Start ALL jobs at once and return their results in the same order as the jobs.
    //   (Promise.all(jobs.map(j => j())))
    public static async Task<T[]> RunAllAsync<T>(IEnumerable<Func<Task<T>>> jobs)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 2: Run the operation with a deadline.
    //   - finished in time -> return its result
    //   - too slow -> CANCEL the token you handed to the operation, then throw TimeoutException
    //   Hints: CancellationTokenSource, Task.WaitAsync(timeout).
    public static async Task<T> WithTimeoutAsync<T>(Func<CancellationToken, Task<T>> operation, TimeSpan timeout)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 3: Retry. Call operation(attempt) with attempt = 1, 2, ... until it succeeds.
    //   - after maxAttempts failures, let the LAST exception escape
    //   - never retry an OperationCanceledException: cancellation means stop
    //   - maxAttempts < 1 -> ArgumentOutOfRangeException
    public static async Task<T> RetryAsync<T>(Func<int, Task<T>> operation, int maxAttempts)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 4: Like RunAllAsync, but with a throttle: at most maxConcurrency selectors may be
    //   in flight at any moment. Results keep the input order.
    //   Hint: SemaphoreSlim.WaitAsync / Release in try/finally.
    public static async Task<TResult[]> MapConcurrentAsync<T, TResult>(
        IReadOnlyList<T> items, int maxConcurrency, Func<T, Task<TResult>> selector)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 5: An async stream over a paginated API. fetchPage(1), fetchPage(2), ... each return a
    //   page of items; an EMPTY page means "no more". Yield every item, and fetch lazily: a consumer
    //   that stops after 3 items must not cause page 99 to be fetched.
    public static async IAsyncEnumerable<T> ReadAllPagesAsync<T>(Func<int, Task<IReadOnlyList<T>>> fetchPage)
    {
        await Task.CompletedTask;
        throw new NotImplementedException("TODO");
#pragma warning disable CS0162 // keeps this an iterator method until you write the real one
        yield break;
#pragma warning restore CS0162
    }

    // EXERCISE 6: Promise.any. Return the result of the first task that completes SUCCESSFULLY.
    //   Failed tasks are skipped. If every task fails, throw an AggregateException holding all errors.
    //   An empty input throws ArgumentException.
    //   Hint: loop over Task.WhenAny, removing finished tasks.
    public static async Task<T> FirstSuccessfulAsync<T>(IEnumerable<Task<T>> tasks)
    {
        throw new NotImplementedException("TODO");
    }
}

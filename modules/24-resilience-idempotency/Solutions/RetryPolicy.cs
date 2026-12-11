using System;
using System.Threading;
using System.Threading.Tasks;

namespace M24.Resilience.Solutions
{
    /// <summary>
    /// Runs an action up to MaxAttempts times. Everything that varies is handed in: which errors
    /// to retry, how long to wait, and even HOW to wait, so that tests do not really sleep.
    /// </summary>
    public sealed class RetryPolicy
    {
        private readonly int _maxAttempts;
        private readonly Func<Exception, bool> _shouldRetry;
        private readonly Func<int, TimeSpan> _delayAfterAttempt;
        private readonly Func<TimeSpan, CancellationToken, Task> _sleep;

        public RetryPolicy(int maxAttempts, Func<Exception, bool> shouldRetry, Func<int, TimeSpan> delayAfterAttempt, Func<TimeSpan, CancellationToken, Task> sleep)
        {
            if (maxAttempts < 1) throw new ArgumentOutOfRangeException(nameof(maxAttempts));
            _maxAttempts = maxAttempts;
            _shouldRetry = shouldRetry;
            _delayAfterAttempt = delayAfterAttempt;
            _sleep = sleep;
        }

        // EXERCISE 3: Call action(attempt, ct) with attempt = 1, 2, 3 ... and return its result
        //   as soon as one call succeeds. When a call throws:
        //     - ct is cancelled                      -> do not retry, let the exception through
        //     - _shouldRetry(exception) is false     -> do not retry, let the exception through
        //     - it was attempt number _maxAttempts   -> do not retry, let the exception through
        //     - otherwise wait: _sleep(Transient.DelayFor(exception, _delayAfterAttempt(attempt)), ct)
        //       and go round again
        //   "Let the exception through" means the ORIGINAL exception with its original stack trace.
        public async Task<T> ExecuteAsync<T>(Func<int, CancellationToken, Task<T>> action, CancellationToken ct = default(CancellationToken))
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
    }
}

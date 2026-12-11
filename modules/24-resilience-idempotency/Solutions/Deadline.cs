using System;
using System.Threading;
using System.Threading.Tasks;

namespace M24.Resilience.Solutions
{
    /// <summary>Gives one attempt a time limit of its own.</summary>
    public static class Deadline
    {
        // EXERCISE 4: Run action with a token that is cancelled when EITHER the caller's token
        //   `ct` is cancelled OR `timeout` has passed.
        //     - the action finishes in time            -> its result
        //     - the action is cancelled by the timeout -> throw TimeoutException (with the
        //                                                 OperationCanceledException as InnerException)
        //     - the caller cancelled                   -> the OperationCanceledException goes through
        //     - any other exception                    -> goes through unchanged
        //   Whatever happens, the timer behind the timeout must be released.
        public static async Task<T> WithTimeoutAsync<T>(Func<CancellationToken, Task<T>> action, TimeSpan timeout, CancellationToken ct = default(CancellationToken))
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
                    throw new TimeoutException("No answer within " + timeout.TotalMilliseconds + " ms.", error);
                }
            }
        }
    }
}

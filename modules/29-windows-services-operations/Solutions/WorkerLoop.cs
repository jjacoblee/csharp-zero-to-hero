using System;
using System.Threading;
using System.Threading.Tasks;

namespace M29.Operations.Solutions
{
    /// <summary>
    /// The heart of every background service: do the work, wait, do it again, until somebody
    /// says stop. It is plain code with no Windows in it, so it can be tested.
    /// </summary>
    public static class WorkerLoop
    {
        // EXERCISE 1: Run 'work' again and again, with a pause of 'interval' after each run, until 'stop' is cancelled.
        //   while stop has not been requested:
        //     - await work(stop).
        //         It threw OperationCanceledException AND stop was requested -> leave the loop.
        //         It threw anything else -> call onError(exception) and carry on. One bad run must not end the service.
        //     - await delay(interval, stop).
        //         It threw OperationCanceledException -> leave the loop.
        //   The method returns normally when stopped. It never throws because of a stop.
        // 'delay' is Task.Delay in production and a fake in the tests.
        public static async Task RunAsync(Func<CancellationToken, Task> work, TimeSpan interval, Func<TimeSpan, CancellationToken, Task> delay, Action<Exception> onError, CancellationToken stop)
        {
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    await work(stop).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stop.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception error)
                {
                    onError(error);
                }

                try
                {
                    await delay(interval, stop).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}

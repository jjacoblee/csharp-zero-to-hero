using System;
using System.Threading;
using System.Threading.Tasks;

namespace M29.Operations.Exercises
{
    /// <summary>
    /// What a Windows service needs from your code: a Start that returns at once, and a Stop that
    /// ends the work cleanly within a time limit. The shells in the Hosts folder only call these two.
    /// </summary>
    public sealed class ServiceRunner
    {
        private readonly Func<CancellationToken, Task> _run;
        private CancellationTokenSource _stopSource;
        private Task _running;

        public ServiceRunner(Func<CancellationToken, Task> run)
        {
            _run = run;
        }

        /// <summary>Given: true between Start and the end of the work.</summary>
        public bool IsRunning
        {
            get { return _running != null && !_running.IsCompleted; }
        }

        // EXERCISE 2a: Start the work and return IMMEDIATELY.
        //   - Already started (_running is not null) -> InvalidOperationException.
        //   - Create the CancellationTokenSource and keep it in _stopSource.
        //   - Take its token into a local variable, and start _run with it on the thread pool:
        //     _running = Task.Run(() => _run(token)). Do not await it and do not call _run directly:
        //     Windows gives OnStart about 30 seconds, and the work runs for months.
        public void Start()
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 2b: Ask the work to stop, and wait for it, but not for ever.
        //   - Never started -> return true.
        //   - Cancel _stopSource.
        //   - Wait for whichever finishes first: _running, or Task.Delay(timeout)  (Task.WhenAny).
        //   - The delay won -> return false: the work did not stop in time.
        //   - Otherwise await _running inside try/catch, so that an exception of the work is
        //     observed and does not escape. Return true.
        public async Task<bool> StopAsync(TimeSpan timeout)
        {
            throw new NotImplementedException("TODO");
        }
    }
}

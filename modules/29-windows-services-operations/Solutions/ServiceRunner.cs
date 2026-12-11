using System;
using System.Threading;
using System.Threading.Tasks;

namespace M29.Operations.Solutions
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
            if (_running != null) throw new InvalidOperationException("The service was already started.");

            _stopSource = new CancellationTokenSource();
            var token = _stopSource.Token;
            _running = Task.Run(() => _run(token));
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
            if (_running == null) return true;

            _stopSource.Cancel();

            var first = await Task.WhenAny(_running, Task.Delay(timeout)).ConfigureAwait(false);
            if (first != _running) return false;

            try
            {
                await _running.ConfigureAwait(false);
            }
            catch (Exception)
            {
                // The work ended with an error. It has ended, which is what Stop was asked for.
            }

            return true;
        }
    }
}

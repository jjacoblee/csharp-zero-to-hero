using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace M30.ControlThreads.Solutions
{
    /// <summary>
    /// A collector runs several loops: one per device, a store-and-forward sender, a health reporter.
    /// The supervisor starts them, restarts one that crashes (waiting longer after each crash), and
    /// stops all of them with ONE cancellation, within a deadline, naming any loop that would not stop.
    /// Erlang made this famous as "let it crash, and let a supervisor restart it".
    /// </summary>
    public sealed class Supervisor
    {
        private static readonly TimeSpan FirstBackoff = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(30);

        private readonly Func<TimeSpan, CancellationToken, Task> _delay;
        private readonly Action<string> _log;
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();
        private readonly Dictionary<string, Func<CancellationToken, Task>> _loops = new Dictionary<string, Func<CancellationToken, Task>>(StringComparer.Ordinal);
        private readonly Dictionary<string, Task> _running = new Dictionary<string, Task>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _restarts = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly object _gate = new object();

        public Supervisor(Func<TimeSpan, CancellationToken, Task> delay, Action<string> log)
        {
            _delay = delay;
            _log = log;
        }

        public void Add(string name, Func<CancellationToken, Task> loop)
        {
            _loops.Add(name, loop);
        }

        public int Restarts(string name)
        {
            lock (_gate)
            {
                int count;
                return _restarts.TryGetValue(name, out count) ? count : 0;
            }
        }

        public void Start()
        {
            foreach (var pair in _loops)
            {
                var name = pair.Key;
                var loop = pair.Value;
                _running[name] = Task.Run(() => SuperviseAsync(name, loop, _stop.Token));
            }
        }

        // EXERCISE 7a: Keep one loop alive until 'stop' is cancelled.
        //   backoff = FirstBackoff. Loop while stop is not requested:
        //     - await loop(stop).
        //       It returned, or threw OperationCanceledException, while stop IS requested: return.
        //       It returned normally otherwise: log "<name> ended", and return (it chose to finish).
        //       It threw anything else: log "<name> crashed: <message>", count a restart (under _gate),
        //       wait 'backoff' with _delay(backoff, stop) (cancelled wait -> return), then double the
        //       backoff, but never above MaxBackoff, and go round again.
        private async Task SuperviseAsync(string name, Func<CancellationToken, Task> loop, CancellationToken stop)
        {
            var backoff = FirstBackoff;
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    await loop(stop).ConfigureAwait(false);
                    if (!stop.IsCancellationRequested) _log(name + " ended");
                    return;
                }
                catch (OperationCanceledException) when (stop.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception error)
                {
                    _log(name + " crashed: " + error.Message);
                    lock (_gate)
                    {
                        int count;
                        _restarts.TryGetValue(name, out count);
                        _restarts[name] = count + 1;
                    }
                }

                try
                {
                    await _delay(backoff, stop).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                backoff = TimeSpan.FromTicks(Math.Min(backoff.Ticks * 2, MaxBackoff.Ticks));
            }
        }

        // EXERCISE 7b: Stop everything, within 'deadline'.
        //   - Cancel _stop: one token reaches every loop.
        //   - Wait for all supervised tasks together, or the deadline, whichever comes first
        //     (Task.WhenAny of Task.WhenAll(...) and Task.Delay(deadline)).
        //   - Return the names whose task has not completed, sorted by name. Empty: a clean stop.
        //   - Log "<name> did not stop" for each of them.
        public async Task<IReadOnlyList<string>> StopAsync(TimeSpan deadline)
        {
            _stop.Cancel();

            var all = Task.WhenAll(_running.Values);
            await Task.WhenAny(all, Task.Delay(deadline)).ConfigureAwait(false);

            var stuck = _running.Where(pair => !pair.Value.IsCompleted).Select(pair => pair.Key).OrderBy(name => name, StringComparer.Ordinal).ToList();
            foreach (var name in stuck) _log(name + " did not stop");
            return stuck;
        }
    }
}

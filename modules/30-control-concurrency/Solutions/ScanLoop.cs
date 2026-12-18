using System;
using System.Threading;
using System.Threading.Tasks;
using M30.ControlThreads.Support;

namespace M30.ControlThreads.Solutions
{
    /// <summary>
    /// Runs a scan at a fixed rate, like a PLC task: every 100 ms on the 100 ms grid, not "100 ms
    /// after the last one finished". It counts the scans that ran late (overruns) instead of hiding them.
    /// </summary>
    public sealed class ScanLoop
    {
        private readonly TimeSpan _period;
        private readonly IMonotonicClock _clock;
        private readonly OverrunPolicy _policy;

        public ScanLoop(TimeSpan period, IMonotonicClock clock, OverrunPolicy policy)
        {
            if (period <= TimeSpan.Zero) throw new ArgumentOutOfRangeException("period");
            _period = period;
            _clock = clock;
            _policy = policy;
        }

        /// <summary>Scans that ran.</summary>
        public long Scans { get; private set; }

        /// <summary>Times a scan finished after the next one was due.</summary>
        public long Overruns { get; private set; }

        /// <summary>Scans that were dropped (OverrunPolicy.Skip only).</summary>
        public long Skipped { get; private set; }

        // EXERCISE 3: Call scan(n) with n = 0, 1, 2 ... until 'stop' is cancelled, on a fixed grid.
        //   - start = _clock.Elapsed. Scan n is due at start + n * period. Keep a variable 'next'.
        //   loop while stop is not requested:
        //     - scan(n); Scans++.
        //     - next = next + period (the due time of the following scan). now = _clock.Elapsed.
        //     - now > next: the scan ran past the following due time. Overruns++.
        //         Skip:    missed = how many whole periods 'next' must move forward to be at or after
        //                  now (round UP). Add them to Skipped, move 'next' forward, and n with it.
        //         CatchUp: leave 'next' where it is; the loop runs the following scan at once.
        //     - wait for (next - now) if that is more than zero, with _clock.Delay(..., stop).
        //       OperationCanceledException from the wait means stop: leave the loop.
        //   Never wait a fixed 'period' after the scan: the scan's own time would add up (drift).
        public async Task RunAsync(Action<long> scan, CancellationToken stop)
        {
            var next = _clock.Elapsed;
            long n = 0;

            while (!stop.IsCancellationRequested)
            {
                scan(n);
                Scans++;
                n++;
                next += _period;

                var now = _clock.Elapsed;
                if (now > next)
                {
                    Overruns++;
                    if (_policy == OverrunPolicy.Skip)
                    {
                        var missed = ((now - next).Ticks + _period.Ticks - 1) / _period.Ticks;
                        Skipped += missed;
                        n += missed;
                        next += TimeSpan.FromTicks(_period.Ticks * missed);
                    }
                }

                var wait = next - now;
                if (wait <= TimeSpan.Zero) continue;

                try
                {
                    await _clock.Delay(wait, stop).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}

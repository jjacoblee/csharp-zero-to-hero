using System;
using M32.FailSafe.Support;

namespace M32.FailSafe.Solutions
{
    /// <summary>
    /// Watches a counter that the other side increments every second (the PLC's "life bit" or
    /// watchdog word). If it stops changing for longer than the timeout, the link is Lost and the
    /// software goes to its safe state (onLost): stop sending setpoints, show the values as stale,
    /// raise an alarm. The PLC runs the mirror image of this for OUR heartbeat.
    /// </summary>
    public sealed class HeartbeatWatchdog
    {
        private readonly IMonotonicClock _clock;
        private readonly TimeSpan _timeout;
        private readonly int _beatsToRecover;
        private readonly Action _onLost;
        private readonly Action _onRestored;
        private readonly object _gate = new object();
        private bool _hasCounter;
        private long _lastCounter;
        private TimeSpan _lastChange;
        private int _goodBeats;

        public HeartbeatWatchdog(IMonotonicClock clock, TimeSpan timeout, int beatsToRecover, Action onLost, Action onRestored)
        {
            _clock = clock;
            _timeout = timeout;
            _beatsToRecover = beatsToRecover;
            _onLost = onLost;
            _onRestored = onRestored;
            _lastChange = clock.Elapsed;
            State = LinkState.Starting;
        }

        public LinkState State { get; private set; }

        // EXERCISE 5a: A heartbeat message arrived, carrying the peer's counter.
        //   - The same counter as last time: the peer's program is frozen, even though its messages
        //     still arrive. This is NOT a beat: return.
        //   - Otherwise remember the counter and the monotonic time of this change. Then:
        //       Starting: become Healthy (no callback).
        //       Lost: count it; once 'beatsToRecover' changing beats have arrived, become Healthy,
        //             reset the count and call onRestored. One beat is not enough: a link that
        //             flickers would switch the plant in and out of its safe state.
        //   Call the callback after leaving the lock.
        public void Beat(long counter)
        {
            var restored = false;
            lock (_gate)
            {
                if (_hasCounter && counter == _lastCounter) return;

                _hasCounter = true;
                _lastCounter = counter;
                _lastChange = _clock.Elapsed;

                if (State == LinkState.Starting)
                {
                    State = LinkState.Healthy;
                }
                else if (State == LinkState.Lost)
                {
                    _goodBeats++;
                    if (_goodBeats >= _beatsToRecover)
                    {
                        State = LinkState.Healthy;
                        _goodBeats = 0;
                        restored = true;
                    }
                }
            }

            if (restored) _onRestored();
        }

        // EXERCISE 5b: Called regularly, by a timer.
        //   - The last change is not older than the timeout: nothing to do.
        //   - Already Lost: the recovery was interrupted; reset the count of good beats.
        //   - Starting or Healthy: become Lost, reset the count, and call onLost (once, outside the lock).
        public void Check()
        {
            var lost = false;
            lock (_gate)
            {
                if (_clock.Elapsed - _lastChange <= _timeout) return;

                _goodBeats = 0;
                if (State != LinkState.Lost)
                {
                    State = LinkState.Lost;
                    lost = true;
                }
            }

            if (lost) _onLost();
        }
    }
}

using System;
using M31.TimeAndUnits.Support;

namespace M31.TimeAndUnits.Solutions
{
    /// <summary>
    /// Records how long a line was down. WHEN it started comes from the wall clock (people need a
    /// time of day). HOW LONG it lasted comes from the monotonic clock, which no time
    /// synchronization can move. The two are kept apart, and a disagreement is reported.
    /// </summary>
    public sealed class DowntimeRecorder
    {
        /// <summary>Disagreements smaller than this are ordinary clock noise.</summary>
        public static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(1);

        private readonly IWallClock _wall;
        private readonly IMonotonicClock _monotonic;
        private string _reason;
        private DateTimeOffset _startedWall;
        private TimeSpan _startedMonotonic;
        private bool _down;

        public DowntimeRecorder(IWallClock wall, IMonotonicClock monotonic)
        {
            _wall = wall;
            _monotonic = monotonic;
        }

        public bool IsDown
        {
            get { return _down; }
        }

        // EXERCISE 2a: The line has stopped.
        //   - Already down: throw InvalidOperationException (one stop at a time).
        //   - Remember the reason, the wall clock's UtcNow and the monotonic clock's Elapsed.
        public void Start(string reason)
        {
            if (_down) throw new InvalidOperationException("Downtime is already being recorded (" + _reason + ").");

            _reason = reason;
            _startedWall = _wall.UtcNow;
            _startedMonotonic = _monotonic.Elapsed;
            _down = true;
        }

        // EXERCISE 2b: The line runs again.
        //   - Not down: throw InvalidOperationException.
        //   - duration = monotonic Elapsed now minus at the start. Never the wall clock difference.
        //   - The wall clock moved by (UtcNow - start). If that differs from 'duration' by more than
        //     Tolerance, the wall clock was adjusted meanwhile: clockAdjusted = true.
        //   - Return new DowntimeEvent(reason, wall time at the start, duration, clockAdjusted).
        public DowntimeEvent Stop()
        {
            if (!_down) throw new InvalidOperationException("No downtime is being recorded.");

            var duration = _monotonic.Elapsed - _startedMonotonic;
            var wallMoved = _wall.UtcNow - _startedWall;
            var adjusted = (wallMoved - duration).Duration() > Tolerance;

            _down = false;
            return new DowntimeEvent(_reason, _startedWall, duration, adjusted);
        }
    }
}

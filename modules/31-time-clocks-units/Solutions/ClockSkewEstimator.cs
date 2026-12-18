using System;
using System.Collections.Generic;
using System.Linq;

namespace M31.TimeAndUnits.Solutions
{
    /// <summary>
    /// A PLC stamps its events with its own clock, which nobody has set since 2019. How far off is
    /// it? Every message tells us a little: it was sent at the device's time T and arrived at our
    /// time A. A - T is the clock difference PLUS the travel time, and travel time is never negative.
    /// So the SMALLEST A - T seen recently is the best estimate of the difference.
    /// </summary>
    public sealed class ClockSkewEstimator
    {
        private readonly int _window;
        private readonly Queue<TimeSpan> _samples = new Queue<TimeSpan>();

        /// <param name="window">How many recent messages to remember. Old ones are forgotten, because device clocks drift.</param>
        public ClockSkewEstimator(int window)
        {
            if (window < 1) throw new ArgumentOutOfRangeException("window");
            _window = window;
        }

        public int Samples
        {
            get { return _samples.Count; }
        }

        // EXERCISE 3a: Remember one message: arrival - deviceTime. Keep only the last 'window' of them.
        public void Observe(DateTimeOffset deviceTime, DateTimeOffset arrival)
        {
            _samples.Enqueue(arrival - deviceTime);
            while (_samples.Count > _window) _samples.Dequeue();
        }

        // EXERCISE 3b: The estimated offset: add it to a device time to get our time.
        //   - No samples yet: throw InvalidOperationException.
        //   - Otherwise the SMALLEST remembered sample (the message that travelled fastest).
        public TimeSpan Offset
        {
            get
            {
                if (_samples.Count == 0) throw new InvalidOperationException("No messages observed yet.");
                return _samples.Min();
            }
        }

        // EXERCISE 3c: A device timestamp, moved onto our clock: deviceTime + Offset.
        public DateTimeOffset ToServerTime(DateTimeOffset deviceTime)
        {
            return deviceTime + Offset;
        }
    }
}

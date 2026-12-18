using System;
using M31.TimeAndUnits.Support;

namespace M31.TimeAndUnits.Solutions
{
    /// <summary>
    /// A PLC part counter is a 16- or 32-bit number. After 65,535 comes 0 (a rollover). After a PLC
    /// restart it is also 0 (a reset). Both look like "the counter went down". Parts made since the
    /// last reading are different in the two cases, and getting it wrong adds 65,000 phantom parts
    /// to the shift report.
    /// </summary>
    public sealed class CounterTracker
    {
        private readonly long _maxValue;
        private readonly long _maxPlausibleDelta;
        private long _last;
        private bool _seen;

        /// <param name="maxValue">The largest value the counter can hold: 65535 for 16 bits, 4294967295 for 32.</param>
        /// <param name="maxPlausibleDelta">The most parts the line can make between two readings.</param>
        public CounterTracker(long maxValue, long maxPlausibleDelta)
        {
            _maxValue = maxValue;
            _maxPlausibleDelta = maxPlausibleDelta;
        }

        // EXERCISE 5: What does this reading mean?
        //   - reading below 0 or above maxValue: ArgumentOutOfRangeException (the tag is mis-mapped).
        //   - First reading ever: remember it; return (0, First). We cannot know what came before.
        //   - reading >= last: (reading - last, Counted).
        //   - reading < last: it went down.
        //       rolled = (maxValue - last) + reading + 1   (up to the top, round to 0, up to reading)
        //       rolled <= maxPlausibleDelta: (rolled, RolledOver).
        //       otherwise the PLC was reset and counted from 0: (reading, Reset).
        //   - Remember the reading for next time, in every case.
        public CounterStep Next(long reading)
        {
            if (reading < 0 || reading > _maxValue) throw new ArgumentOutOfRangeException("reading", reading, "A counter of this size cannot hold " + reading + ".");

            CounterStep step;
            if (!_seen)
            {
                step = new CounterStep(0, CounterChange.First);
            }
            else if (reading >= _last)
            {
                step = new CounterStep(reading - _last, CounterChange.Counted);
            }
            else
            {
                var rolled = (_maxValue - _last) + reading + 1;
                step = rolled <= _maxPlausibleDelta
                    ? new CounterStep(rolled, CounterChange.RolledOver)
                    : new CounterStep(reading, CounterChange.Reset);
            }

            _last = reading;
            _seen = true;
            return step;
        }
    }
}

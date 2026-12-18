using System;
using M35.ProductionDebugging.Support;

namespace M35.ProductionDebugging.Solutions
{
    /// <summary>
    /// An alert with hysteresis, like a level switch with a dead band: it fires only after the value
    /// has been above one limit for several samples in a row, and clears only after it has been below
    /// a LOWER limit for several samples. No flapping, no page at 3 a.m. for one bad sample.
    /// </summary>
    public sealed class AlertRule
    {
        private readonly double _fireAbove;
        private readonly double _clearBelow;
        private readonly int _forSamples;
        private int _aboveInARow;
        private int _belowInARow;

        public AlertRule(double fireAbove, double clearBelow, int forSamples)
        {
            if (clearBelow > fireAbove) throw new ArgumentException("The clear limit must not be above the fire limit.");
            if (forSamples < 1) throw new ArgumentException("At least one sample.");
            _fireAbove = fireAbove;
            _clearBelow = clearBelow;
            _forSamples = forSamples;
        }

        public bool Firing { get; private set; }

        // EXERCISE 1: Take one sample (for example the order queue length, once a minute).
        //   - Above fireAbove: one more "above" in a row; any other value resets that count.
        //   - Below clearBelow: one more "below" in a row; any other value resets that count.
        //   - NaN means no data (the collector missed it): it resets BOTH counts and changes nothing.
        //   - Not firing and forSamples "above" in a row: start firing, return Fired.
        //   - Firing and forSamples "below" in a row: stop firing, return Cleared.
        //   - Otherwise None. A value between the two limits never changes the state.
        public AlertChange Observe(double value)
        {
            _aboveInARow = value > _fireAbove ? _aboveInARow + 1 : 0;
            _belowInARow = value < _clearBelow ? _belowInARow + 1 : 0;

            if (!Firing && _aboveInARow >= _forSamples)
            {
                Firing = true;
                return AlertChange.Fired;
            }

            if (Firing && _belowInARow >= _forSamples)
            {
                Firing = false;
                return AlertChange.Cleared;
            }

            return AlertChange.None;
        }
    }
}

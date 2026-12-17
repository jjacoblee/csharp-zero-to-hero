using System;
using M31.TimeAndUnits.Support;

namespace M31.TimeAndUnits.Solutions
{
    /// <summary>
    /// An analog input arrives as raw counts: a Siemens S7 card gives 0 to 27648 for 4 to 20 mA,
    /// which the transmitter maps to 0 to 10 bar. The conversion is a straight line. The interesting
    /// part is what happens outside the line: a little above or below is still a reading (uncertain);
    /// far outside is a broken wire or a failed card, and must never be shown as a number.
    /// </summary>
    public sealed class LinearScale
    {
        private readonly double _rawLow;
        private readonly double _rawHigh;
        private readonly double _euLow;
        private readonly double _euHigh;
        private readonly double _margin;

        /// <param name="overrangePercent">How far outside the raw range (in % of the span) a reading still counts as Uncertain instead of Bad.</param>
        public LinearScale(double rawLow, double rawHigh, double euLow, double euHigh, double overrangePercent)
        {
            if (rawHigh == rawLow) throw new ArgumentException("The raw range is empty.");
            _rawLow = rawLow;
            _rawHigh = rawHigh;
            _euLow = euLow;
            _euHigh = euHigh;
            _margin = Math.Abs(rawHigh - rawLow) * overrangePercent / 100.0;
        }

        // EXERCISE 4: Convert raw counts to engineering units, with a quality.
        //   - lowest = min(rawLow, rawHigh), highest = max(...).
        //   - raw below lowest - margin, or above highest + margin: Bad, value double.NaN.
        //   - value = euLow + (raw - rawLow) * (euHigh - euLow) / (rawHigh - rawLow).
        //   - raw inside [lowest, highest]: Good. Inside the margin: Uncertain (the value is NOT clamped).
        public Measurement Convert(double raw)
        {
            var lowest = Math.Min(_rawLow, _rawHigh);
            var highest = Math.Max(_rawLow, _rawHigh);

            if (raw < lowest - _margin || raw > highest + _margin) return new Measurement(double.NaN, Quality.Bad);

            var value = _euLow + (raw - _rawLow) * (_euHigh - _euLow) / (_rawHigh - _rawLow);
            var quality = raw >= lowest && raw <= highest ? Quality.Good : Quality.Uncertain;
            return new Measurement(value, quality);
        }
    }
}

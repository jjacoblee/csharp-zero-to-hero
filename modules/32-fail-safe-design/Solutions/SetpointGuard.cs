using System;
using System.Globalization;
using M32.FailSafe.Support;

namespace M32.FailSafe.Solutions
{
    /// <summary>
    /// Checks what an operator typed before it goes anywhere near a controller. The PLC has its own
    /// limits and the safety system has its own trips; this is the first of several layers, and the
    /// one that can tell the operator, in words, what is wrong.
    /// </summary>
    public sealed class SetpointGuard
    {
        private readonly SetpointLimits _limits;

        public SetpointGuard(SetpointLimits limits)
        {
            _limits = limits;
        }

        // EXERCISE 1a: Read a number the way the operator wrote it, in THEIR culture.
        //   - null: false.
        //   - double.TryParse(text.Trim(), NumberStyles.Float, culture, out value).
        //     NumberStyles.Float allows a sign, the culture's decimal separator and an exponent, and
        //     NO thousands separators. So "150,0" typed on an English screen is refused, instead of
        //     being read as 1500.
        //   - NaN and infinity are numbers to .NET but not setpoints: false.
        public static bool TryParse(string text, CultureInfo culture, out double value)
        {
            value = double.NaN;
            if (text == null) return false;
            if (!double.TryParse(text.Trim(), NumberStyles.Float, culture, out value)) return false;
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        // EXERCISE 1b: Check one entry. The first problem found is the answer:
        //   - not a number: NotANumber
        //   - below Minimum: BelowMinimum; above Maximum: AboveMaximum
        //   - more than MaxStep away from the current value: StepTooLarge
        //   - otherwise Accept(value)
        //   Messages are for the operator: say what the limit is.
        public SetpointDecision Check(string text, CultureInfo culture, double current)
        {
            double value;
            if (!TryParse(text, culture, out value))
            {
                var separator = culture.NumberFormat.NumberDecimalSeparator;
                return SetpointDecision.Refuse(SetpointProblem.NotANumber, "'" + text + "' is not a number (decimal point: " + separator + ").");
            }

            if (value < _limits.Minimum)
            {
                return SetpointDecision.Refuse(SetpointProblem.BelowMinimum, _limits.Tag + " must be at least " + _limits.Minimum + ".");
            }

            if (value > _limits.Maximum)
            {
                return SetpointDecision.Refuse(SetpointProblem.AboveMaximum, _limits.Tag + " must be at most " + _limits.Maximum + ".");
            }

            if (Math.Abs(value - current) > _limits.MaxStep)
            {
                return SetpointDecision.Refuse(SetpointProblem.StepTooLarge, _limits.Tag + " may change by " + _limits.MaxStep + " at most.");
            }

            return SetpointDecision.Accept(value);
        }
    }
}

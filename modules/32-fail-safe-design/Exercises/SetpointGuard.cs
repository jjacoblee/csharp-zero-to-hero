using System;
using System.Globalization;
using M32.FailSafe.Support;

namespace M32.FailSafe.Exercises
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
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 1b: Check one entry. The first problem found is the answer:
        //   - not a number: NotANumber
        //   - below Minimum: BelowMinimum; above Maximum: AboveMaximum
        //   - more than MaxStep away from the current value: StepTooLarge
        //   - otherwise Accept(value)
        //   Messages are for the operator: say what the limit is.
        public SetpointDecision Check(string text, CultureInfo culture, double current)
        {
            throw new NotImplementedException("TODO");
        }
    }
}

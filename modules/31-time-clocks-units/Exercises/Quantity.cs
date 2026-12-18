using System;
using M31.TimeAndUnits.Support;

namespace M31.TimeAndUnits.Exercises
{
    /// <summary>
    /// A number with its unit. "weight = 12.5" does not say kilograms or pounds; a Quantity does,
    /// and refuses to add kilograms to millimetres. The unit travels with the value instead of living
    /// in a variable name or a comment.
    /// </summary>
    public sealed class Quantity
    {
        public Quantity(double value, Unit unit)
        {
            Value = value;
            Unit = unit;
        }

        public double Value { get; }

        public Unit Unit { get; }

        public override string ToString()
        {
            return Value + " " + Unit.Symbol;
        }

        // EXERCISE 6a: The same quantity in another unit.
        //   - Different Dimension: throw new UnitMismatchException(Unit, target).
        //   - inBase = Value * Unit.Factor + Unit.Offset   (kg, m or kelvin)
        //   - return new Quantity((inBase - target.Offset) / target.Factor, target)
        public Quantity To(Unit target)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 6b: Add another quantity. The result is in THIS quantity's unit.
        //   - Temperatures: throw InvalidOperationException. 20 °C plus 20 °C is not 40 °C;
        //     adding two temperatures has no meaning.
        //   - Otherwise convert 'other' to this unit (To throws for a different dimension) and add the values.
        public Quantity Plus(Quantity other)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 6c: Equal within a relative tolerance (0.001 = 0.1 %)? Never == on doubles.
        //   - b = other converted to this unit.
        //   - true if |Value - b| <= tolerance * max(|Value|, |b|). (Two zeros are equal.)
        public bool IsCloseTo(Quantity other, double relativeTolerance)
        {
            throw new NotImplementedException("TODO");
        }
    }
}

using System;

namespace M22.NetFramework.Exercises
{
    // The things that can be shipped (given).

    public sealed class Letter
    {
        public Letter(int grams) { Grams = grams; }
        public int Grams { get; }
    }

    public sealed class Parcel
    {
        public Parcel(decimal kilograms, bool fragile) { Kilograms = kilograms; Fragile = fragile; }
        public decimal Kilograms { get; }
        public bool Fragile { get; }
    }

    public sealed class Pallet
    {
        public Pallet(int boxes) { Boxes = boxes; }
        public int Boxes { get; }
    }

    public static class Shipping
    {
        // EXERCISE 2a: The price to ship one item. In C# 8 and later this would be a switch
        //   EXPRESSION with property patterns. C# 7.3 has the switch STATEMENT with type patterns
        //   and "when", which is what you use here:
        //     null                   -> ArgumentNullException
        //     Letter up to 20 grams  -> 1.00
        //     heavier Letter         -> 2.50
        //     Parcel                 -> 5.00 + 2.00 per kilogram (3.00 per kilogram if fragile)
        //     Pallet                 -> 40.00 per box
        //     anything else          -> ArgumentException
        public static decimal Cost(object item)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 2b: The "Try" pattern, the Framework-era way to say "this can fail" without an
        //   exception and without nullable reference types. Parse a size such as "30x40":
        //     - two whole numbers greater than 0, separated by one 'x' (upper or lower case)
        //     - success: return true and put (30, 40) into size
        //     - anything else, including null: return false and put (0, 0) into size
        public static bool TryParseSize(string text, out (int Width, int Height) size)
        {
            throw new NotImplementedException("TODO");
        }
    }
}

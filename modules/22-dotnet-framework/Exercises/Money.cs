using System;
using System.Globalization;

namespace M22.NetFramework.Exercises
{
    // EXERCISE 1: In modern C# this whole file is one line:
    //
    //     public record Money(decimal Amount, string Currency);
    //
    //   Records arrived with C# 9, so a .NET Framework code base writes it out by hand. Make Money:
    //   - immutable: the two values are set in the constructor and never change
    //   - refuse a null currency (ArgumentNullException)
    //   - equal BY VALUE: two Money objects with the same amount and currency are equal for
    //     Equals, for == and !=, and they have the same hash code
    //   - WithAmount returns a NEW Money with another amount and the same currency
    //   - ToString gives "12.50 EUR" (amount with 2 decimals and a dot, whatever the PC's language)
    public sealed class Money : IEquatable<Money>
    {
        public Money(decimal amount, string currency)
        {
            throw new NotImplementedException("TODO");
        }

        public decimal Amount { get; }

        public string Currency { get; }

        public Money WithAmount(decimal amount)
        {
            throw new NotImplementedException("TODO");
        }

        public bool Equals(Money other)
        {
            throw new NotImplementedException("TODO");
        }

        public override bool Equals(object obj)
        {
            throw new NotImplementedException("TODO");
        }

        public override int GetHashCode()
        {
            throw new NotImplementedException("TODO");
        }

        public static bool operator ==(Money left, Money right)
        {
            throw new NotImplementedException("TODO");
        }

        public static bool operator !=(Money left, Money right)
        {
            throw new NotImplementedException("TODO");
        }

        public override string ToString()
        {
            throw new NotImplementedException("TODO");
        }
    }
}

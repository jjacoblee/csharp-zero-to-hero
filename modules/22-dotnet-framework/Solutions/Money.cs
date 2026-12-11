using System;
using System.Globalization;

namespace M22.NetFramework.Solutions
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
            if (currency == null) throw new ArgumentNullException(nameof(currency));

            Amount = amount;
            Currency = currency;
        }

        public decimal Amount { get; }

        public string Currency { get; }

        public Money WithAmount(decimal amount)
        {
            return new Money(amount, Currency);
        }

        public bool Equals(Money other)
        {
            if (other is null) return false;
            return Amount == other.Amount && Currency == other.Currency;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as Money);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Amount.GetHashCode() * 397) ^ Currency.GetHashCode();
            }
        }

        public static bool operator ==(Money left, Money right)
        {
            if (left is null) return right is null;
            return left.Equals(right);
        }

        public static bool operator !=(Money left, Money right)
        {
            return !(left == right);
        }

        public override string ToString()
        {
            return Amount.ToString("0.00", CultureInfo.InvariantCulture) + " " + Currency;
        }
    }
}

using System;
using M34.LegacyCode.Support;

namespace M34.LegacyCode.Solutions
{
    /// <summary>
    /// The new feature, written as a "sprout": new, small, fully tested code next to the legacy
    /// printer, which only gets one new call. An SSCC is the 18-digit GS1 number on a pallet label.
    /// </summary>
    public static class Sscc
    {
        public const string AcmeCompanyPrefix = "4012345";

        // EXERCISE 4a: The GS1 check digit of 17 digits.
        //   - Not exactly 17 characters, or any of them not '0'..'9': ArgumentException.
        //   - From the RIGHTMOST digit going left, multiply by 3, 1, 3, 1, ... and add up.
        //   - The check digit is what brings the sum up to the next multiple of 10: (10 - sum % 10) % 10.
        //   Example: 10614141123456789 has check digit 7.
        public static int CheckDigit(string digits)
        {
            if (digits == null || digits.Length != 17) throw new ArgumentException("17 digits are needed.");

            var sum = 0;
            for (var i = 0; i < 17; i++)
            {
                var c = digits[16 - i];
                if (c < '0' || c > '9') throw new ArgumentException("Not a digit: " + c);
                sum += (c - '0') * (i % 2 == 0 ? 3 : 1);
            }

            return (10 - sum % 10) % 10;
        }

        // EXERCISE 4b: The full 18-digit SSCC.
        //   - extension 0..9, companyPrefix 7 to 10 digits, serial >= 0; anything else: ArgumentException.
        //   - extension + prefix + serial padded with leading zeros to fill 17 digits, then the check digit.
        //   - A serial with too many digits to fit: ArgumentException (never cut it: two pallets would
        //     get the same number).
        public static string Build(int extension, string companyPrefix, long serial)
        {
            if (extension < 0 || extension > 9) throw new ArgumentException("The extension digit is 0 to 9.");
            if (companyPrefix == null || companyPrefix.Length < 7 || companyPrefix.Length > 10)
            {
                throw new ArgumentException("A GS1 company prefix has 7 to 10 digits.");
            }

            if (serial < 0) throw new ArgumentException("The serial cannot be negative.");

            var width = 16 - companyPrefix.Length;
            var digits = serial.ToString();
            if (digits.Length > width) throw new ArgumentException("Serial longer than " + width + " digits.");

            var body = extension + companyPrefix + digits.PadLeft(width, '0');
            return body + CheckDigit(body);
        }

        /// <summary>The one line the legacy printer gets: Acme's pallet number for an order.</summary>
        public static string ForAcme(Order order)
        {
            return Build(0, AcmeCompanyPrefix, order.OrderId);
        }
    }
}

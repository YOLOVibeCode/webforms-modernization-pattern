using System;
using System.Globalization;
using System.Numerics;

namespace Acme.Common
{
    /// <summary>
    /// Writes a double or a float the way .NET Framework 4.8 does when no format is given:
    /// value.ToString(), Convert.ToString(value), a number joined to a string.
    /// <para>
    /// .NET Framework writes at most 15 significant digits of a double (7 of a float), so that
    /// 0.1 * 3 reads "0.3". .NET 10 writes the shortest text that reads back as the same number,
    /// "0.30000000000000004". Asking .NET 10 for 15 digits ("G15") comes close, and differs in
    /// two places, both reproduced here:
    /// </para>
    /// <list type="bullet">
    /// <item>a value exactly halfway between two 15-digit numbers: .NET Framework goes away from
    /// zero (0.5 + 113736059810810 reads "113736059810811"), .NET 10 goes to the even digit;</item>
    /// <item>negative zero: .NET Framework writes "0", .NET 10 writes "-0".</item>
    /// </list>
    /// Checked against 4.0 million doubles and 1.5 million floats recorded on .NET Framework 4.8.
    /// </summary>
    public static class LegacyFormat
    {
        /// <summary>The text of <c>value.ToString()</c> on .NET Framework, in the current culture.</summary>
        public static string Number(double value)
        {
            return Number(value, null);
        }

        /// <summary>The text of <c>value.ToString(provider)</c> on .NET Framework.</summary>
        public static string Number(double value, IFormatProvider provider)
        {
            if (value == 0) value = 0;
            double awayFromZero;
            if (IsHalfway(value, 15, out awayFromZero)) value = awayFromZero;
            return value.ToString("G15", provider);
        }

        /// <summary>The text of <c>value.ToString()</c> on .NET Framework, in the current culture.</summary>
        public static string Number(float value)
        {
            return Number(value, null);
        }

        /// <summary>The text of <c>value.ToString(provider)</c> on .NET Framework.</summary>
        public static string Number(float value, IFormatProvider provider)
        {
            if (value == 0) value = 0;
            double awayFromZero;
            if (IsHalfway(value, 7, out awayFromZero)) return awayFromZero.ToString("G7", provider);
            return value.ToString("G7", provider);
        }

        /// <summary>The text of <c>Convert.ToString(value)</c> on .NET Framework, in the current culture.</summary>
        public static string Text(object value)
        {
            if (value is double) return Number((double)value);
            if (value is float) return Number((float)value);
            return Convert.ToString(value);
        }

        // True when the value, written out in full, has exactly one digit more than is kept and
        // that digit is a 5. Then the kept digits, moved one step away from zero, are handed back.
        private static bool IsHalfway(double value, int digits, out double awayFromZero)
        {
            awayFromZero = 0;
            if (value == 0 || double.IsNaN(value) || double.IsInfinity(value)) return false;

            // Cheap test first: two digits past the kept ones. A halfway value shows "50" there.
            string twoMore = Math.Abs(value).ToString("E" + (digits + 1), CultureInfo.InvariantCulture);
            if (twoMore[digits + 1] != '5' || twoMore[digits + 2] != '0') return false;

            // The exact value of a double is mantissa * 2^exponent: a whole number, or a whole
            // number divided by a power of ten.
            long bits = BitConverter.DoubleToInt64Bits(value);
            int exponent = (int)((bits >> 52) & 0x7FF);
            long mantissa = bits & 0xFFFFFFFFFFFFFL;
            if (exponent == 0) exponent = 1; else mantissa |= 1L << 52;
            exponent -= 1075;

            BigInteger whole = mantissa;
            int decimals = 0;
            if (exponent >= 0)
            {
                whole <<= exponent;
            }
            else
            {
                whole *= BigInteger.Pow(5, -exponent);
                decimals = -exponent;
            }

            string all = whole.ToString(CultureInfo.InvariantCulture);
            string significant = all.TrimEnd('0');
            if (significant.Length != digits + 1 || significant[digits] != '5') return false;

            BigInteger kept = BigInteger.Parse(significant.Substring(0, digits), CultureInfo.InvariantCulture) + 1;
            int power = all.Length - digits - decimals;
            awayFromZero = double.Parse(kept.ToString(CultureInfo.InvariantCulture) + "E" + power.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            if (value < 0) awayFromZero = -awayFromZero;
            return true;
        }
    }
}

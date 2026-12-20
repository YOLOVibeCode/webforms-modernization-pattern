using System;
using System.Data;
using System.Globalization;
#if !NETFRAMEWORK
using Acme.Common;
#endif

namespace Acme.Data
{
    /// <summary>Typed readers for DataRow values, whatever type the provider handed back.</summary>
    public static class DataRowExtensions
    {
        public static bool IsNull(this DataRow row, string column)
        {
            return row[column] == DBNull.Value;
        }

        public static string Str(this DataRow row, string column)
        {
#if NETFRAMEWORK
            return row[column] == DBNull.Value ? "" : Convert.ToString(row[column]);
#else
            // .NET 10 would write a REAL column that holds 0.1 * 3 as "0.30000000000000004".
            return row[column] == DBNull.Value ? "" : LegacyFormat.Text(row[column]);
#endif
        }

        public static int Int(this DataRow row, string column)
        {
            return Convert.ToInt32(row[column]);
        }

        public static decimal Dec(this DataRow row, string column)
        {
            return Convert.ToDecimal(row[column]);
        }

        public static double Dbl(this DataRow row, string column)
        {
#if NETFRAMEWORK
            return Convert.ToDouble(row[column]);
#else
            object value = row[column];
            double number = Convert.ToDouble(value);
            string text = value as string;
            return text == null ? number : AsNetFrameworkReadsIt(text, number);
#endif
        }

#if !NETFRAMEWORK
        // A double read from text is where the two runtimes part. .NET Framework refuses a number
        // too large for a double, where .NET 10 answers infinity. It reads "-0" as plain zero, where
        // .NET 10 keeps the sign. And it takes the culture's words for infinity and not-a-number
        // only when they are spelled exactly, where .NET 10 ignores case and allows a sign in front.
        private static double AsNetFrameworkReadsIt(string text, double number)
        {
            if (number == 0) return 0;
            if (!double.IsInfinity(number) && !double.IsNaN(number)) return number;

            NumberFormatInfo format = NumberFormatInfo.CurrentInfo;
            string word = text.Trim();
            if (word == format.PositiveInfinitySymbol || word == format.NegativeInfinitySymbol || word == format.NaNSymbol)
                return number;

            foreach (char c in word)
            {
                if (c >= '0' && c <= '9')
                    throw new OverflowException("Value was either too large or too small for a Double.");
            }
            throw new FormatException("Input string was not in a correct format.");
        }
#endif

        public static bool Flag(this DataRow row, string column)
        {
            return Convert.ToInt32(row[column]) != 0;
        }

        /// <summary>Reads a date stored as "yyyy-MM-dd HH:mm:ss" text.</summary>
        public static DateTime Date(this DataRow row, string column)
        {
            return DateTime.Parse(Convert.ToString(row[column]), CultureInfo.InvariantCulture);
        }
    }
}

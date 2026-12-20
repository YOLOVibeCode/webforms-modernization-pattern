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
            return Convert.ToDouble(row[column]);
        }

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

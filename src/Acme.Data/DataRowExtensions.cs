using System;
using System.Data;
using System.Globalization;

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
            return row[column] == DBNull.Value ? "" : Convert.ToString(row[column]);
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

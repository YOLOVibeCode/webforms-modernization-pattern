using System;
using System.Data;
using System.Text;
#if !NETFRAMEWORK
using Acme.Common;
#endif

namespace Acme.Data
{
    /// <summary>Turns a DataTable into a CSV download that opens cleanly in Excel.</summary>
    public static class CsvExport
    {
        public static string ToCsv(DataTable table)
        {
            StringBuilder csv = new StringBuilder();
            for (int c = 0; c < table.Columns.Count; c++)
            {
                if (c > 0) csv.Append(',');
                csv.Append(Escape(table.Columns[c].ColumnName));
            }
            csv.Append("\r\n");

            foreach (DataRow row in table.Rows)
            {
                for (int c = 0; c < table.Columns.Count; c++)
                {
                    if (c > 0) csv.Append(',');
#if NETFRAMEWORK
                    csv.Append(Escape(row[c] == DBNull.Value ? "" : Convert.ToString(row[c])));
#else
                    // .NET 10 would write a REAL column that holds 0.1 * 3 as "0.30000000000000004".
                    csv.Append(Escape(row[c] == DBNull.Value ? "" : LegacyFormat.Text(row[c])));
#endif
                }
                csv.Append("\r\n");
            }
            return csv.ToString();
        }

        /// <summary>The CSV as bytes in the encoding Excel expects on our desktops.</summary>
        public static byte[] ToBytes(DataTable table)
        {
#if NETFRAMEWORK
            return Encoding.Default.GetBytes(ToCsv(table));
#else
            return Ansi.GetBytes(ToCsv(table));
#endif
        }

#if !NETFRAMEWORK
        // On .NET Framework Encoding.Default is the ANSI code page of the Windows it runs on, and on
        // Acme's servers and desktops that is 1252. On .NET 10 Encoding.Default is UTF-8 on every
        // operating system, so the code page is named here.
        private static readonly Encoding Ansi = CodePagesEncodingProvider.Instance.GetEncoding(1252);
#endif

        private static string Escape(string value)
        {
            if (value.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) < 0)
                return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}

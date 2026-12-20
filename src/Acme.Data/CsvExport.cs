using System;
using System.Data;
using System.Text;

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
                    csv.Append(Escape(row[c] == DBNull.Value ? "" : Convert.ToString(row[c])));
                }
                csv.Append("\r\n");
            }
            return csv.ToString();
        }

        /// <summary>The CSV as bytes in the encoding Excel expects on our desktops.</summary>
        public static byte[] ToBytes(DataTable table)
        {
            return Encoding.Default.GetBytes(ToCsv(table));
        }

        private static string Escape(string value)
        {
            if (value.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) < 0)
                return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}

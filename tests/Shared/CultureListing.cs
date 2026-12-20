using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Acme.Testing
{
    /// <summary>
    /// Everything about a culture that decides how values are written and read: its number and
    /// date settings, and what a set of values looks like when formatted and parsed with it.
    /// Text outside ASCII is written as \uXXXX so a difference in an invisible character shows.
    /// </summary>
    internal static class CultureListing
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Describe(CultureInfo culture)
        {
            StringBuilder o = new StringBuilder();
            DumpCulture(o, culture.Name, culture);
            return o.ToString().Replace("\r\n", "\n");
        }

        private static string Esc(string s)
        {
            if (s == null) return "(null)";
            StringBuilder sb = new StringBuilder();
            foreach (char c in s) { if (c < 32 || c > 126) sb.Append("\\u" + ((int)c).ToString("X4")); else sb.Append(c); }
            return sb.ToString();
        }

        private static string Show(object v)
        {
            if (v == null) return "(null)";
            if (v is string) return "\"" + Esc((string)v) + "\"";
            if (v is IEnumerable) return "[" + string.Join(", ", ((IEnumerable)v).Cast<object>().Select(Show)) + "]";
            if (v is Calendar) return v.GetType().Name;
            return Esc(Convert.ToString(v, Inv));
        }

        private static void DumpProperties(StringBuilder o, string title, object target)
        {
            o.AppendLine("  " + title);
            foreach (PropertyInfo p in target.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                if (p.GetIndexParameters().Length > 0 || p.Name == "IsReadOnly") continue;
                string value;
                try { value = Show(p.GetValue(target, null)); } catch (Exception ex) { value = "(" + (ex.InnerException ?? ex).GetType().Name + ")"; }
                o.AppendLine("    " + p.Name + " = " + value);
            }
        }

        private static void DumpCulture(StringBuilder o, string label, CultureInfo c)
        {
            o.AppendLine("CULTURE " + label);
            o.AppendLine("  Name=" + c.Name + " LCID=" + c.LCID + " EnglishName=" + Esc(c.EnglishName) + " Calendar=" + c.Calendar.GetType().Name + " UseUserOverride=" + c.UseUserOverride);
            DumpProperties(o, "NumberFormat", c.NumberFormat);
            DumpProperties(o, "DateTimeFormat", c.DateTimeFormat);
            DumpProperties(o, "TextInfo", c.TextInfo);
            o.AppendLine("  all patterns");
            foreach (char f in "dDfFgGmMrRstTuUyY") o.AppendLine("    " + f + " = " + Show(c.DateTimeFormat.GetAllDateTimePatterns(f)));

            o.AppendLine("  formatting");
            decimal[] decimals = { 0m, 1m, -1m, 12.5m, -12.5m, 1234.5m, -1234.567m, 0.005m, 1234567.891m, 0.5m, -0.5m };
            foreach (string f in new[] { "C", "C0", "C3", "N", "N0", "P", "P0", "P1", "F2", "G", "E", "E2", "D" })
            {
                if (f == "D") { o.AppendLine("    int D/N0/C: " + Esc(string.Join(" | ", new[] { 0, 5, -5, 1234567 }.Select(i => i.ToString("D", c) + " " + i.ToString("N0", c) + " " + i.ToString("C", c))))); continue; }
                o.AppendLine("    decimal " + f + ": " + Esc(string.Join(" | ", decimals.Select(d => d.ToString(f, c)))));
            }
            // With a format string, so that the culture decides the text and not the runtime's choice of digits.
            double[] doubles = { 0.0, 0.5, -0.5, 1234.5678, -1234.5678, 1e20, 1e-7, double.NaN, double.PositiveInfinity, double.NegativeInfinity };
            foreach (string f in new[] { "G15", "N", "C", "P", "F2", "E" })
                o.AppendLine("    double " + f + ": " + Esc(string.Join(" | ", doubles.Select(d => d.ToString(f, c)))));
            DateTime[] dates = { new DateTime(2026, 12, 21, 13, 5, 0), new DateTime(2026, 1, 2, 3, 4, 5, 678), new DateTime(2026, 7, 4, 0, 0, 0), new DateTime(2026, 2, 28, 12, 0, 0) };
            foreach (string f in new[] { "d", "D", "f", "F", "g", "G", "M", "t", "T", "Y", "dddd, MMMM d", "MMM d, yyyy h:mm tt", "ddd", "tt", "(default)" })
                o.AppendLine("    date " + f + ": " + Esc(string.Join(" | ", dates.Select(d => f == "(default)" ? d.ToString(c) : d.ToString(f, c)))));
            o.AppendLine("    Convert.ToString: " + Esc(string.Join(" | ", new object[] { 1234.5, 12.50m, 0.1f * 3, true, new DateTime(2026, 12, 21, 13, 5, 0), 'x', (short)-3, 5L, new TimeSpan(1, 2, 3), new Guid("6b0f1c5e-2a41-4e0b-9c3d-1f4e7a8b9c01") }.Select(v => Convert.ToString(v, c)))));

            o.AppendLine("  parsing");
            foreach (string s in new[] { "12/21/2026 1:05 PM", "12/21/2026 1:05\u202FPM", "12/21/2026 1:05:00 PM", "2026-12-21 13:05:00", "21.12.2026 13:05:00", "Dec 21, 2026", "12-21-26", "1:05 PM", "Monday, December 21, 2026" })
            {
                DateTime d;
                // Text with no date in it is read as a time today, so only its time is listed.
                string read = s == "1:05 PM" ? "'time' HH':'mm':'ss" : "s";
                o.AppendLine("    DateTime " + Esc(s) + " -> " + (DateTime.TryParse(s, c, DateTimeStyles.None, out d) ? d.ToString(read, Inv) : "(fails)"));
            }
            foreach (string s in new[] { "1,234.5", "(12.50)", "$12.50", "-$12.50", "($12.50)", "12.5-", " 12 ", "1e3", "\u221212", "12%", "1 234,5", "1.234,5" })
            {
                decimal m; double d; int i;
                o.AppendLine("    number " + Esc(s) + " -> decimal(Number) " + (decimal.TryParse(s, NumberStyles.Number, c, out m) ? m.ToString(Inv) : "(fails)")
                    + ", decimal(Currency) " + (decimal.TryParse(s, NumberStyles.Currency, c, out m) ? m.ToString(Inv) : "(fails)")
                    + ", double " + (double.TryParse(s, NumberStyles.Float | NumberStyles.AllowThousands, c, out d) ? d.ToString("R", Inv) : "(fails)")
                    + ", int " + (int.TryParse(s, NumberStyles.Integer, c, out i) ? i.ToString(Inv) : "(fails)"));
            }
        }
    }
}

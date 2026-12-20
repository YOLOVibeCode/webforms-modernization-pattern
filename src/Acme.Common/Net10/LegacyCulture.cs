using System;
using System.Globalization;

namespace Acme.Common
{
    /// <summary>
    /// The culture the legacy site runs in (Web.config: culture="en-US"), with the number and date
    /// settings .NET Framework 4.8 on Windows has for it.
    /// <para>
    /// .NET Framework takes culture data from Windows. .NET 10 takes it from the ICU library, on
    /// every operating system, and ICU's en-US is not the same: a negative amount is "-$12.50" and
    /// not "($12.50)", "N" and "P" write three decimals and not two, and on Linux and macOS the
    /// time is "1:05" + a narrow no-break space (U+202F) + "PM". The libraries format with the
    /// current culture, as they always have, so a .NET 10 host makes this the current culture:
    /// </para>
    /// <code>CultureInfo.DefaultThreadCurrentCulture = LegacyCulture.EnUS;</code>
    /// <para>
    /// Every setting is spelled out here and none is read from the platform, so a newer ICU
    /// cannot change what the application writes. What a culture object cannot carry is how text
    /// is compared and sorted: that still follows the platform.
    /// </para>
    /// </summary>
    public static class LegacyCulture
    {
        private static readonly CultureInfo Culture = Create();

        /// <summary>en-US as .NET Framework 4.8 on Windows defines it. Read-only.</summary>
        public static CultureInfo EnUS
        {
            get { return Culture; }
        }

        private static CultureInfo Create()
        {
            CultureInfo culture = new CultureInfo("en-US", false);

            NumberFormatInfo number = culture.NumberFormat;
            number.CurrencyDecimalDigits = 2;
            number.CurrencyDecimalSeparator = ".";
            number.CurrencyGroupSeparator = ",";
            number.CurrencyGroupSizes = new[] { 3 };
            number.CurrencyNegativePattern = 0;         // ($n)      ICU: 1, -$n
            number.CurrencyPositivePattern = 0;         // $n
            number.CurrencySymbol = "$";
            number.DigitSubstitution = DigitShapes.None;
            number.NaNSymbol = "NaN";
            number.NativeDigits = new[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
            number.NegativeInfinitySymbol = "-\u221E";
            number.NegativeSign = "-";
            number.NumberDecimalDigits = 2;             // ICU: 3
            number.NumberDecimalSeparator = ".";
            number.NumberGroupSeparator = ",";
            number.NumberGroupSizes = new[] { 3 };
            number.NumberNegativePattern = 1;           // -n
            number.PerMilleSymbol = "\u2030";
            number.PercentDecimalDigits = 2;            // ICU: 3
            number.PercentDecimalSeparator = ".";
            number.PercentGroupSeparator = ",";
            number.PercentGroupSizes = new[] { 3 };
            number.PercentNegativePattern = 1;          // -n%
            number.PercentPositivePattern = 1;          // n%
            number.PercentSymbol = "%";
            number.PositiveInfinitySymbol = "\u221E";
            number.PositiveSign = "+";

            DateTimeFormatInfo date = culture.DateTimeFormat;
            date.AMDesignator = "AM";
            date.PMDesignator = "PM";
            date.DateSeparator = "/";
            date.TimeSeparator = ":";
            date.CalendarWeekRule = CalendarWeekRule.FirstDay;
            date.FirstDayOfWeek = DayOfWeek.Sunday;
            date.DayNames = new[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
            date.AbbreviatedDayNames = new[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
            date.ShortestDayNames = new[] { "Su", "Mo", "Tu", "We", "Th", "Fr", "Sa" };                // ICU on Windows: S, M, T, ...
            date.MonthNames = Months(false);
            date.MonthGenitiveNames = Months(false);
            date.AbbreviatedMonthNames = Months(true);
            date.AbbreviatedMonthGenitiveNames = Months(true);

            // Every pattern a format character stands for. The first of each list is the one used to write.
            date.SetAllDateTimePatterns(new[] { "M/d/yyyy", "M/d/yy", "MM/dd/yy", "MM/dd/yyyy", "yy/MM/dd", "yyyy-MM-dd", "dd-MMM-yy" }, 'd');
            date.SetAllDateTimePatterns(new[] { "dddd, MMMM d, yyyy", "MMMM d, yyyy", "dddd, d MMMM, yyyy", "d MMMM, yyyy" }, 'D');
            date.SetAllDateTimePatterns(new[] { "h:mm tt", "hh:mm tt", "H:mm", "HH:mm" }, 't');           // ICU on Linux and macOS: U+202F before tt
            date.SetAllDateTimePatterns(new[] { "h:mm:ss tt", "hh:mm:ss tt", "H:mm:ss", "HH:mm:ss" }, 'T');
            date.SetAllDateTimePatterns(new[] { "MMMM yyyy" }, 'Y');
            date.ShortDatePattern = "M/d/yyyy";
            date.LongDatePattern = "dddd, MMMM d, yyyy";
            date.ShortTimePattern = "h:mm tt";
            date.LongTimePattern = "h:mm:ss tt";
            date.YearMonthPattern = "MMMM yyyy";
            date.MonthDayPattern = "MMMM d";
            date.FullDateTimePattern = "dddd, MMMM d, yyyy h:mm:ss tt";

            culture.TextInfo.ListSeparator = ",";

            return CultureInfo.ReadOnly(culture);
        }

        private static string[] Months(bool abbreviated)
        {
            string[] names = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December", "" };
            if (abbreviated)
            {
                for (int i = 0; i < 12; i++)
                    names[i] = names[i].Substring(0, 3);
            }
            return names;
        }
    }
}

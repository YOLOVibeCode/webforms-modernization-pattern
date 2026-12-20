using System;
using System.Data;
using System.Globalization;
using System.Text;
using Acme.Testing;
using Xunit;

namespace Acme.Data.Tests
{
    public class DataRowExtensionsTests : IDisposable
    {
        private readonly CultureScope _culture = new CultureScope("en-US");

        public void Dispose()
        {
            _culture.Dispose();
        }

        // One row with one column that holds whatever the provider handed back.
        private static DataRow Row(object value)
        {
            DataTable table = new DataTable();
            table.Columns.Add("Value", typeof(object));
            DataRow row = table.NewRow();
            row["Value"] = value;
            table.Rows.Add(row);
            return row;
        }

        [Fact]
        public void IsNull_is_true_only_for_database_null()
        {
            Assert.True(Row(DBNull.Value).IsNull("Value"));
            Assert.False(Row("").IsNull("Value"));
            Assert.False(Row(0).IsNull("Value"));
        }

        [Fact]
        public void Str_turns_database_null_into_an_empty_string()
        {
            Assert.Equal("", Row(DBNull.Value).Str("Value"));
        }

        [Fact]
        public void Str_writes_values_the_way_the_current_culture_does()
        {
            Assert.Equal("text", Row("text").Str("Value"));
            Assert.Equal("5", Row(5).Str("Value"));
            Assert.Equal("5", Row(5L).Str("Value"));
            Assert.Equal("12.50", Row(12.50m).Str("Value"));
            Assert.Equal("1234.5", Row(1234.5).Str("Value"));
            Assert.Equal("True", Row(true).Str("Value"));
            Assert.Equal("12/21/2026 1:05:00 PM", Row(new DateTime(2026, 12, 21, 13, 5, 0)).Str("Value"));

            using (new CultureScope("de-DE"))
            {
                Assert.Equal("12,50", Row(12.50m).Str("Value"));
                Assert.Equal("1234,5", Row(1234.5).Str("Value"));
            }
        }

        [Fact]
        public void Str_writes_a_double_with_at_most_fifteen_significant_digits()
        {
            Assert.Equal("0.3", Row(0.1 * 3).Str("Value"));
            Assert.Equal("12.6", Row(4.2 * 3).Str("Value"));
            Assert.Equal("47.59", Row(12.5 + 34.99 + 0.1).Str("Value"));
            Assert.Equal("0.333333333333333", Row(1.0 / 3.0).Str("Value"));
            Assert.Equal("0.1", Row(0.1f).Str("Value"));
            Assert.Equal("0.3", Row(0.1f * 3).Str("Value"));
        }

        [Fact]
        public void Str_rounds_a_halfway_value_away_from_zero_and_writes_negative_zero_without_a_sign()
        {
            Assert.Equal("113736059810811", Row(113736059810810.5).Str("Value"));
            Assert.Equal("-56211748698314.3", Row(-56211748698314.25).Str("Value"));
            Assert.Equal("1129971", Row(1129970.5f).Str("Value"));
            Assert.Equal("-738412.3", Row(-738412.25f).Str("Value"));
            Assert.Equal("0", Row(-0.0).Str("Value"));
            Assert.Equal("0", Row(-0.0f).Str("Value"));
        }

        // The values, and the text .NET Framework 4.8 wrote for each of them with the invariant culture.
        [Fact]
        public void Str_writes_every_double_in_the_recording_the_way_it_was_recorded()
        {
            StringBuilder recorded = new StringBuilder(), actual = new StringBuilder();
            using (new CultureScope(""))
            {
                foreach (string line in Recorded.Lines("doubles.net48.tsv"))
                {
                    string bits = line.Split('\t')[0];
                    double value = BitConverter.Int64BitsToDouble(long.Parse(bits, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    recorded.Append(line).Append('\n');
                    actual.Append(bits).Append('\t').Append(Row(value).Str("Value")).Append('\n');
                }
            }

            Recorded.Equal(recorded.ToString(), actual.ToString(), "doubles.Str.txt");
        }

        [Fact]
        public void Str_writes_every_float_in_the_recording_the_way_it_was_recorded()
        {
            StringBuilder recorded = new StringBuilder(), actual = new StringBuilder();
            using (new CultureScope(""))
            {
                foreach (string line in Recorded.Lines("floats.net48.tsv"))
                {
                    string bits = line.Split('\t')[0];
                    float value = BitConverter.ToSingle(BitConverter.GetBytes(int.Parse(bits, NumberStyles.HexNumber, CultureInfo.InvariantCulture)), 0);
                    recorded.Append(line).Append('\n');
                    actual.Append(bits).Append('\t').Append(Row(value).Str("Value")).Append('\n');
                }
            }

            Recorded.Equal(recorded.ToString(), actual.ToString(), "floats.Str.txt");
        }

        [Fact]
        public void Int_converts_and_rounds_halves_to_the_even_number()
        {
            Assert.Equal(5, Row(5).Int("Value"));
            Assert.Equal(5, Row(5L).Int("Value"));
            Assert.Equal(12, Row("12").Int("Value"));
            Assert.Equal(12, Row(" 12 ").Int("Value"));
            Assert.Equal(2, Row(2.5).Int("Value"));
            Assert.Equal(4, Row(3.5).Int("Value"));
            Assert.Equal(-2, Row(-2.5).Int("Value"));
            Assert.Equal(2, Row(2.5m).Int("Value"));
            Assert.Equal(1, Row(true).Int("Value"));
        }

        [Fact]
        public void Int_fails_on_what_is_not_a_whole_number()
        {
            Assert.Throws<FormatException>(() => Row("abc").Int("Value"));
            Assert.Throws<FormatException>(() => Row("2.5").Int("Value"));
            Assert.Throws<FormatException>(() => Row("").Int("Value"));
            Assert.Throws<OverflowException>(() => Row(3000000000L).Int("Value"));
            Assert.Throws<InvalidCastException>(() => Row(DBNull.Value).Int("Value"));
        }

        [Fact]
        public void Dec_converts_numbers_and_reads_text_in_the_current_culture()
        {
            Assert.Equal(12.5m, Row(12.5).Dec("Value"));
            Assert.Equal(0.3m, Row(0.1 * 3).Dec("Value"));         // a double is rounded to fifteen digits on the way
            Assert.Equal(47.59m, Row(12.5 + 34.99 + 0.1).Dec("Value"));
            Assert.Equal(5m, Row(5L).Dec("Value"));
            Assert.Equal(8.25m, Row("8.25").Dec("Value"));
            Assert.Equal(1234.5m, Row("1,234.5").Dec("Value"));

            using (new CultureScope("de-DE"))
            {
                Assert.Equal(8.25m, Row("8,25").Dec("Value"));
                Assert.Equal(825m, Row("8.25").Dec("Value"));      // the same text means a hundred times more
            }
        }

        // Money is REAL in this database, so this is the road every amount takes into a decimal.
        // The decimal .NET Framework 4.8 made of each recorded double, with the zeros it kept.
        [Fact]
        public void Dec_converts_every_double_in_the_recording_the_way_it_was_recorded()
        {
            StringBuilder actual = new StringBuilder();
            foreach (string line in Recorded.Lines("doubles.net48.tsv"))
            {
                string bits = line.Split('\t')[0];
                double value = BitConverter.Int64BitsToDouble(long.Parse(bits, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                actual.Append(bits).Append('\t').Append(DecOrWhyNot(Row(value))).Append('\n');
            }

            Recorded.Equal(Recorded.Text("decimals-of-doubles.net48.tsv"), actual.ToString(), "decimals-of-doubles.tsv");
        }

        [Fact]
        public void Dec_converts_every_float_in_the_recording_the_way_it_was_recorded()
        {
            StringBuilder actual = new StringBuilder();
            foreach (string line in Recorded.Lines("floats.net48.tsv"))
            {
                string bits = line.Split('\t')[0];
                float value = BitConverter.ToSingle(BitConverter.GetBytes(int.Parse(bits, NumberStyles.HexNumber, CultureInfo.InvariantCulture)), 0);
                actual.Append(bits).Append('\t').Append(DecOrWhyNot(Row(value))).Append('\n');
            }

            Recorded.Equal(Recorded.Text("decimals-of-floats.net48.tsv"), actual.ToString(), "decimals-of-floats.tsv");
        }

        private static string DecOrWhyNot(DataRow row)
        {
            try
            {
                decimal value = row.Dec("Value");
                bool negativeZero = value == 0 && decimal.GetBits(value)[3] < 0;
                return value.ToString(CultureInfo.InvariantCulture) + (negativeZero ? "\t(negative zero)" : "");
            }
            catch (OverflowException)
            {
                return "OverflowException";
            }
        }

        [Fact]
        public void Dec_fails_on_what_is_not_a_number()
        {
            Assert.Throws<FormatException>(() => Row("abc").Dec("Value"));
            Assert.Throws<InvalidCastException>(() => Row(DBNull.Value).Dec("Value"));
        }

        [Fact]
        public void Dbl_converts_numbers_and_text()
        {
            Assert.Equal(12.5, Row(12.5).Dbl("Value"));
            Assert.Equal(5.0, Row(5L).Dbl("Value"));
            Assert.Equal(0.1, Row(0.1m).Dbl("Value"));
            Assert.Equal(0.1, Row("0.1").Dbl("Value"));
            Assert.Throws<InvalidCastException>(() => Row(DBNull.Value).Dbl("Value"));
        }

        [Fact]
        public void Dbl_fails_on_text_that_names_a_number_too_large_for_a_double()
        {
            Assert.Throws<OverflowException>(() => Row("1e400").Dbl("Value"));
            Assert.Throws<OverflowException>(() => Row("-1e400").Dbl("Value"));
            Assert.Throws<OverflowException>(() => Row("1.7976931348623159e308").Dbl("Value"));
            Assert.Equal(double.MaxValue, Row("1.7976931348623157e308").Dbl("Value"));
            Assert.Equal(0.0, Row("1e-400").Dbl("Value"));                 // too small is zero, not an error
        }

        [Fact]
        public void Dbl_reads_the_words_the_culture_has_for_infinity_and_not_a_number()
        {
            Assert.Equal(double.PositiveInfinity, Row("\u221E").Dbl("Value"));
            Assert.Equal(double.NegativeInfinity, Row("-\u221E").Dbl("Value"));
            Assert.True(double.IsNaN(Row("NaN").Dbl("Value")));
            Assert.Equal(double.PositiveInfinity, Row(" \u221E ").Dbl("Value"));
        }

        [Fact]
        public void Dbl_reads_those_words_only_when_they_are_spelled_exactly()
        {
            Assert.Throws<FormatException>(() => Row("Infinity").Dbl("Value"));     // the invariant culture's word, not en-US's
            Assert.Throws<FormatException>(() => Row("nan").Dbl("Value"));
            Assert.Throws<FormatException>(() => Row("+\u221E").Dbl("Value"));
            Assert.Throws<FormatException>(() => Row("-NaN").Dbl("Value"));
        }

        [Fact]
        public void Dbl_reads_text_that_names_negative_zero_as_plain_zero()
        {
            Assert.Equal("0000000000000000", Bits(Row("-0").Dbl("Value")));
            Assert.Equal("0000000000000000", Bits(Row("-0.0").Dbl("Value")));
            Assert.Equal("0000000000000000", Bits(Row("-1e-400").Dbl("Value")));
            Assert.Equal("8000000000000000", Bits(Row(-0.0).Dbl("Value")));           // a number that is negative zero stays one
        }

        private static string Bits(double value)
        {
            return BitConverter.DoubleToInt64Bits(value).ToString("X16", CultureInfo.InvariantCulture);
        }

        [Fact]
        public void Flag_is_true_for_any_number_that_is_not_zero_after_rounding()
        {
            Assert.False(Row(0).Flag("Value"));
            Assert.True(Row(1).Flag("Value"));
            Assert.True(Row(2).Flag("Value"));
            Assert.True(Row(-1).Flag("Value"));
            Assert.False(Row(0L).Flag("Value"));
            Assert.True(Row("1").Flag("Value"));
            Assert.False(Row("0").Flag("Value"));
            Assert.True(Row(true).Flag("Value"));
            Assert.False(Row(false).Flag("Value"));
            Assert.False(Row(0.4).Flag("Value"));
            Assert.False(Row(0.5).Flag("Value"));                  // 0.5 rounds to 0
            Assert.True(Row(0.6).Flag("Value"));
        }

        [Fact]
        public void Flag_fails_on_text_that_is_not_a_number()
        {
            Assert.Throws<FormatException>(() => Row("true").Flag("Value"));
            Assert.Throws<InvalidCastException>(() => Row(DBNull.Value).Flag("Value"));
        }

        [Fact]
        public void Date_reads_the_text_form_the_database_stores()
        {
            DateTime moment = Row("2026-12-21 13:05:00").Date("Value");

            Assert.Equal(new DateTime(2026, 12, 21, 13, 5, 0), moment);
            Assert.Equal(DateTimeKind.Unspecified, moment.Kind);
            Assert.Equal(new DateTime(2026, 12, 21), Row("2026-12-21").Date("Value"));
            Assert.Equal(new DateTime(2026, 12, 21, 13, 5, 0), Row("12/21/2026 1:05 PM").Date("Value"));
        }

        [Fact]
        public void Date_reads_a_real_date_value_back_without_its_fraction_of_a_second()
        {
            DateTime stored = new DateTime(2026, 12, 21, 13, 5, 7, 250);

            Assert.Equal(new DateTime(2026, 12, 21, 13, 5, 7), Row(stored).Date("Value"));
        }

        [Fact]
        public void Date_cannot_read_a_real_date_value_under_a_culture_that_writes_the_day_first()
        {
            DataRow row = Row(new DateTime(2026, 12, 21, 13, 5, 0));

            using (new CultureScope("de-DE"))
                Assert.Throws<FormatException>(() => row.Date("Value"));
        }

        [Fact]
        public void Date_fails_on_what_is_not_a_date()
        {
            Assert.Throws<FormatException>(() => Row("not a date").Date("Value"));
            Assert.Throws<FormatException>(() => Row(DBNull.Value).Date("Value"));
            Assert.Throws<FormatException>(() => Row("").Date("Value"));
        }

        [Fact]
        public void A_column_the_row_does_not_have_is_an_error()
        {
            DataRow row = Row(1);

            Assert.Throws<ArgumentException>(() => row.Str("Missing"));
            Assert.Throws<ArgumentException>(() => row.IsNull("Missing"));
            Assert.Throws<ArgumentException>(() => row.Int("Missing"));
        }
    }
}

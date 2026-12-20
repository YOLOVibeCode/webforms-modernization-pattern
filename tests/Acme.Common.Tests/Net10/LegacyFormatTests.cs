using System;
using System.Globalization;
using System.Text;
using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    /// <summary>
    /// LegacyFormat exists on .NET 10 only. What it has to produce is what .NET Framework 4.8
    /// wrote: the recordings in tests/Recorded.
    /// </summary>
    public class LegacyFormatTests
    {
        [Fact]
        public void Number_writes_every_double_in_the_recording_the_way_it_was_recorded()
        {
            StringBuilder recorded = new StringBuilder(), actual = new StringBuilder();
            foreach (string line in Recorded.Lines("doubles.net48.tsv"))
            {
                string bits = line.Split('\t')[0];
                double value = BitConverter.Int64BitsToDouble(long.Parse(bits, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                recorded.Append(line).Append('\n');
                actual.Append(bits).Append('\t').Append(LegacyFormat.Number(value, CultureInfo.InvariantCulture)).Append('\n');
            }

            Recorded.Equal(recorded.ToString(), actual.ToString(), "doubles.Number.txt");
        }

        [Fact]
        public void Number_writes_every_float_in_the_recording_the_way_it_was_recorded()
        {
            StringBuilder recorded = new StringBuilder(), actual = new StringBuilder();
            foreach (string line in Recorded.Lines("floats.net48.tsv"))
            {
                string bits = line.Split('\t')[0];
                float value = BitConverter.ToSingle(BitConverter.GetBytes(int.Parse(bits, NumberStyles.HexNumber, CultureInfo.InvariantCulture)), 0);
                recorded.Append(line).Append('\n');
                actual.Append(bits).Append('\t').Append(LegacyFormat.Number(value, CultureInfo.InvariantCulture)).Append('\n');
            }

            Recorded.Equal(recorded.ToString(), actual.ToString(), "floats.Number.txt");
        }

        [Theory]
        [InlineData(0.30000000000000004, "0.3")]                // .NET 10 alone: 0.30000000000000004
        [InlineData(113736059810810.5, "113736059810811")]      // .NET 10 with 15 digits: 113736059810810
        [InlineData(-56211748698314.25, "-56211748698314.3")]   // .NET 10 with 15 digits: -56211748698314.2
        [InlineData(123456789012345678.0, "1.23456789012346E+17")]
        [InlineData(double.NaN, "NaN")]
        [InlineData(double.PositiveInfinity, "Infinity")]
        [InlineData(double.NegativeInfinity, "-Infinity")]
        public void Number_writes_a_double_as_NET_Framework_does(double value, string expected)
        {
            Assert.Equal(expected, LegacyFormat.Number(value, CultureInfo.InvariantCulture));
        }

        [Theory]
        [InlineData(0.1f, "0.1")]
        [InlineData(1129970.5f, "1129971")]                     // .NET 10 with 7 digits: 1129970
        [InlineData(-738412.25f, "-738412.3")]                  // .NET 10 with 7 digits: -738412.2
        [InlineData(16777216f, "1.677722E+07")]
        [InlineData(float.NaN, "NaN")]
        public void Number_writes_a_float_as_NET_Framework_does(float value, string expected)
        {
            Assert.Equal(expected, LegacyFormat.Number(value, CultureInfo.InvariantCulture));
        }

        [Fact]
        public void Number_writes_negative_zero_without_a_sign()
        {
            double zero = -0.0;
            float single = -0.0f;

            Assert.Equal("0", LegacyFormat.Number(zero, CultureInfo.InvariantCulture));
            Assert.Equal("0", LegacyFormat.Number(single, CultureInfo.InvariantCulture));
            Assert.Equal("0", LegacyFormat.Text(zero));
        }

        [Fact]
        public void Number_follows_the_culture_it_is_given_and_the_current_one_when_given_none()
        {
            CultureInfo german = new CultureInfo("de-DE", false);

            Assert.Equal("12,6", LegacyFormat.Number(12.6, german));
            Assert.Equal("12,6", LegacyFormat.Number(12.6f, german));
            using (new CultureScope("de-DE"))
            {
                Assert.Equal("12,6", LegacyFormat.Number(12.6));
                Assert.Equal("12,6", LegacyFormat.Number(12.6f));
                Assert.Equal("12,6", LegacyFormat.Text(12.6));
            }
        }

        [Fact]
        public void Text_leaves_everything_that_is_not_a_double_or_a_float_to_Convert_ToString()
        {
            using (new CultureScope("en-US"))
            {
                Assert.Equal("", LegacyFormat.Text(null));
                Assert.Equal("", LegacyFormat.Text(DBNull.Value));
                Assert.Equal("text", LegacyFormat.Text("text"));
                Assert.Equal("12.50", LegacyFormat.Text(12.50m));
                Assert.Equal("5", LegacyFormat.Text(5L));
                Assert.Equal("True", LegacyFormat.Text(true));
                Assert.Equal("12/21/2026 1:05:00 PM", LegacyFormat.Text(new DateTime(2026, 12, 21, 13, 5, 0)));
                Assert.Equal("0.3", LegacyFormat.Text(0.1 * 3));
                Assert.Equal("0.3", LegacyFormat.Text(0.1f * 3));
            }
        }
    }
}

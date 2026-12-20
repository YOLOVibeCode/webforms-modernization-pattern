using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    public class UnitsTests
    {
        [Theory]
        [InlineData(12.6, "12.6 lb")]
        [InlineData(84.0, "84 lb")]
        [InlineData(0.0, "0 lb")]
        [InlineData(-2.5, "-2.5 lb")]
        [InlineData(0.30000000000000004, "0.3 lb")]            // what 0.1 * 3 really is
        [InlineData(12.600000000000001, "12.6 lb")]            // what 4.2 * 3 really is
        [InlineData(1.0 / 3.0, "0.333333333333333 lb")]
        [InlineData(2.0 / 3.0, "0.666666666666667 lb")]
        [InlineData(100.0 / 3.0, "33.3333333333333 lb")]
        [InlineData(1234567.125, "1234567.125 lb")]
        [InlineData(123456789012345678.0, "1.23456789012346E+17 lb")]
        [InlineData(1e21, "1E+21 lb")]
        [InlineData(0.00001, "1E-05 lb")]
        [InlineData(0.0001, "0.0001 lb")]
        [InlineData(double.MaxValue, "1.79769313486232E+308 lb")]
        [InlineData(double.Epsilon, "4.94065645841247E-324 lb")]
        [InlineData(double.NaN, "NaN lb")]
        [InlineData(double.PositiveInfinity, "\u221E lb")]        // the infinity sign
        [InlineData(double.NegativeInfinity, "-\u221E lb")]
        public void FormatWeight_writes_at_most_fifteen_significant_digits(double pounds, string expected)
        {
            using (new CultureScope("en-US"))
                Assert.Equal(expected, Units.FormatWeight(pounds));
        }

        [Fact]
        public void FormatWeight_writes_negative_zero_without_a_sign()
        {
            double negativeZero = -0.0;

            using (new CultureScope("en-US"))
                Assert.Equal("0 lb", Units.FormatWeight(negativeZero));
        }

        [Fact]
        public void FormatWeight_gives_the_same_text_for_a_sum_and_for_the_number_it_looks_like()
        {
            using (new CultureScope("en-US"))
            {
                Assert.Equal("0.3 lb", Units.FormatWeight(0.1 * 3));
                Assert.Equal("12.6 lb", Units.FormatWeight(4.2 * 3));
                Assert.Equal("84 lb", Units.FormatWeight(4.2 * 20));
            }
        }

        [Fact]
        public void FormatWeight_follows_the_current_culture()
        {
            using (new CultureScope("de-DE"))
                Assert.Equal("12,6 lb", Units.FormatWeight(12.6));
        }
    }
}

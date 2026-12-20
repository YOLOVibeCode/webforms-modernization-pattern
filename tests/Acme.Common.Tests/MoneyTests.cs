using System;
using System.Globalization;
using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    public class MoneyTests
    {
        private static decimal Dec(string text)
        {
            return decimal.Parse(text, NumberStyles.Number, CultureInfo.InvariantCulture);
        }

        private static string Text(decimal value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        // The expected text also pins how many decimal places the result carries.
        [Theory]
        [InlineData("0", "0")]
        [InlineData("1", "1")]
        [InlineData("1.1", "1.1")]
        [InlineData("1.10", "1.10")]
        [InlineData("1.004", "1.00")]
        [InlineData("1.005", "1.01")]                  // exactly half a cent goes away from zero
        [InlineData("1.015", "1.02")]
        [InlineData("2.675", "2.68")]
        [InlineData("0.005", "0.01")]
        [InlineData("0.0049999", "0.00")]
        [InlineData("-1.004", "-1.00")]
        [InlineData("-1.005", "-1.01")]
        [InlineData("-0.005", "-0.01")]
        [InlineData("-0.004", "0.00")]
        [InlineData("1234567890123456789012345.675", "1234567890123456789012345.68")]
        [InlineData("79228162514264337593543950335", "79228162514264337593543950335")]
        public void RoundCurrency_rounds_to_whole_cents_with_halves_away_from_zero(string amount, string expected)
        {
            Assert.Equal(expected, Text(Money.RoundCurrency(Dec(amount))));
        }

        [Theory]
        [InlineData("100", "8.25", "8.25")]
        [InlineData("237.50", "7", "16.63")]           // 16.625
        [InlineData("12.75", "6", "0.77")]             // 0.765
        [InlineData("19.99", "8.25", "1.65")]          // 1.649175
        [InlineData("0.01", "50", "0.01")]             // 0.005
        [InlineData("-0.01", "50", "-0.01")]
        [InlineData("0", "8.25", "0.00")]
        [InlineData("100", "0", "0")]
        [InlineData("100", "-5", "-5")]
        [InlineData("-10", "10", "-1")]
        [InlineData("100", "100", "100")]
        [InlineData("100", "250", "250")]
        public void PercentOf_takes_the_percentage_and_rounds_to_whole_cents(string amount, string percent, string expected)
        {
            Assert.Equal(expected, Text(Money.PercentOf(Dec(amount), Dec(percent))));
        }

        [Fact]
        public void PercentOf_overflows_when_the_product_does_not_fit()
        {
            Assert.Throws<OverflowException>(() => Money.PercentOf(decimal.MaxValue, 200m));
        }

        [Theory]
        [InlineData("0", "$0.00")]
        [InlineData("1234.5", "$1,234.50")]
        [InlineData("1234567.891", "$1,234,567.89")]
        [InlineData("0.005", "$0.01")]                 // display rounding sends half a cent away from zero
        [InlineData("0.004", "$0.00")]
        [InlineData("-12.5", "($12.50)")]              // negative amounts go in parentheses
        [InlineData("-0.004", "$0.00")]
        [InlineData("79228162514264337593543950335", "$79,228,162,514,264,337,593,543,950,335.00")]
        public void Format_writes_US_dollars_under_the_culture_the_site_runs_in(string amount, string expected)
        {
            using (new CultureScope("en-US"))
                Assert.Equal(expected, Money.Format(Dec(amount)));
        }

        [Fact]
        public void Format_follows_the_current_culture()
        {
            using (new CultureScope("fr-FR"))
            {
                string text = Money.Format(1234.5m);

                Assert.Equal(1234.5m.ToString("C", CultureInfo.CurrentCulture), text);
                Assert.Contains("\u20AC", text);       // a euro sign: the amount is not converted, only relabelled
                Assert.DoesNotContain("$", text);
            }
        }
    }
}

using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    /// <summary>AppConfig reads the appSettings section of the configuration file next to the program.</summary>
    public class AppConfigTests
    {
        [Theory]
        [InlineData("Test.Text", "hello")]
        [InlineData("Test.Padded", "  spaced  ")]      // values are not trimmed
        [InlineData("Test.Empty", "fallback")]         // an empty value counts as missing
        [InlineData("Test.NotThere", "fallback")]
        [InlineData(null, "fallback")]
        public void Get_returns_the_value_or_the_default(string key, string expected)
        {
            Assert.Equal(expected, AppConfig.Get(key, "fallback"));
        }

        [Fact]
        public void Get_passes_a_null_default_through()
        {
            Assert.Null(AppConfig.Get("Test.NotThere", null));
        }

        [Theory]
        [InlineData("Test.Int", 42)]
        [InlineData("Test.Int.Negative", -7)]
        [InlineData("Test.Int.Padded", 12)]            // surrounding spaces are allowed
        [InlineData("Test.Int.Thousands", -1)]         // "1,000" is not an integer here
        [InlineData("Test.Int.Fraction", -1)]
        [InlineData("Test.Int.TooBig", -1)]
        [InlineData("Test.Int.Word", -1)]
        [InlineData("Test.Empty", -1)]
        [InlineData("Test.NotThere", -1)]
        public void GetInt_returns_the_number_or_the_default(string key, int expected)
        {
            using (new CultureScope("en-US"))
                Assert.Equal(expected, AppConfig.GetInt(key, -1));
        }

        [Theory]
        [InlineData("Test.Bool.True", false, true)]
        [InlineData("Test.Bool.False", true, false)]
        [InlineData("Test.Bool.Padded", false, true)]  // case and surrounding spaces do not matter
        [InlineData("Test.Bool.One", false, false)]    // "1" is not a boolean, so the default wins
        [InlineData("Test.Bool.One", true, true)]
        [InlineData("Test.Bool.Yes", false, false)]
        [InlineData("Test.Empty", true, true)]
        [InlineData("Test.NotThere", true, true)]
        public void GetBool_returns_the_flag_or_the_default(string key, bool defaultValue, bool expected)
        {
            Assert.Equal(expected, AppConfig.GetBool(key, defaultValue));
        }

        [Theory]
        [InlineData("Test.Decimal", "8.25")]
        [InlineData("Test.Decimal.Negative", "-0.5")]
        [InlineData("Test.Decimal.Thousands", "1234.5")]
        [InlineData("Test.Decimal.Comma", "825")]      // a comma is a thousands separator, never a decimal point
        [InlineData("Test.Decimal.Exponent", "-1")]
        [InlineData("Test.Decimal.Currency", "-1")]
        [InlineData("Test.Empty", "-1")]
        [InlineData("Test.NotThere", "-1")]
        public void GetDecimal_reads_the_value_the_same_way_under_every_culture(string key, string expected)
        {
            decimal expectedValue = decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture);

            using (new CultureScope("en-US"))
                Assert.Equal(expectedValue, AppConfig.GetDecimal(key, -1m));
            using (new CultureScope("de-DE"))
                Assert.Equal(expectedValue, AppConfig.GetDecimal(key, -1m));
        }

        [Fact]
        public void A_value_changed_in_memory_is_seen_at_once()
        {
            using (new AppSettingScope().Set("Test.Int", "43"))
                Assert.Equal(43, AppConfig.GetInt("Test.Int", -1));

            Assert.Equal(42, AppConfig.GetInt("Test.Int", -1));
        }
    }
}

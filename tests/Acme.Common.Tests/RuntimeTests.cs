using System;
using System.Globalization;
using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    /// <summary>
    /// Not tests of Acme.Common. The pages of the legacy site format REAL columns themselves
    /// ("{0:C}" in a grid, Math.Round(change).ToString() on the home page), and that code moves in a
    /// later phase. These are the answers the runtime gives today, written down while it is still
    /// here to ask.
    /// </summary>
    public class RuntimeTests
    {
        // 2.675 and 1.005 are stored as a little less than they look.
        [Fact]
        public void A_double_written_to_two_decimals_is_first_rounded_to_fifteen_digits()
        {
            using (new CultureScope("en-US"))
            {
                Assert.Equal("2.68", (2.675).ToString("F2"));
                Assert.Equal("1.01", (1.005).ToString("F2"));
                Assert.Equal("$2.68", (2.675).ToString("C"));
                Assert.Equal("2.68", (2.675).ToString("N"));
                Assert.Equal("$2.68", string.Format("{0:C}", 2.675));
            }
        }

        [Fact]
        public void A_double_that_rounds_to_zero_from_below_is_written_without_a_sign()
        {
            double change = -0.4;

            using (new CultureScope("en-US"))
            {
                Assert.Equal("0", Math.Round(change).ToString());
                Assert.Equal("0.00", (-0.001).ToString("F2"));
                Assert.Equal("$0.00", (-0.001).ToString("C"));
            }
        }
    }
}

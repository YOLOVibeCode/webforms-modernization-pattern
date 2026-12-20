using System;
using System.Globalization;
using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    /// <summary>
    /// Not tests of Acme.Common. The pages of the legacy site format REAL columns themselves
    /// ("{0:C}" in a grid, Math.Round(change).ToString() on the home page), and that code moves in a
    /// later phase. These are the answers each runtime gives, side by side, written down while
    /// .NET Framework is still here to ask. Nothing in this phase depends on them, and recording
    /// what .NET 10 answers is not the same as accepting it: the phase that moves the pages decides.
    /// The last fact is of the same kind: text the runtime writes, which the libraries pass on.
    /// </summary>
    public class RuntimeTests
    {
        // 2.675 is stored as 2.67499999999999982236431605997495353221893310546875,
        // 1.005 as 1.00499999999999989341858963598497211933135986328125, 0.35 as 0.34999999999999997779553950749686919152736663818359375.
        [Fact]
        public void How_a_double_is_written_to_a_fixed_number_of_decimals()
        {
            using (new CultureScope("en-US"))
            {
#if NETFRAMEWORK
                // .NET Framework rounds twice: to 15 significant digits (2.67500000000000), then to the decimals asked for.
                Assert.Equal("2.68", (2.675).ToString("F2"));
                Assert.Equal("1.01", (1.005).ToString("F2"));
                Assert.Equal("0.4", (0.35).ToString("F1"));
                Assert.Equal("$2.68", (2.675).ToString("C"));
                Assert.Equal("2.68", (2.675).ToString("N"));
                Assert.Equal("$2.68", string.Format("{0:C}", 2.675));
#else
                // .NET 10 rounds once, the number as it is stored.
                Assert.Equal("2.67", (2.675).ToString("F2"));
                Assert.Equal("1.00", (1.005).ToString("F2"));
                Assert.Equal("0.3", (0.35).ToString("F1"));
                Assert.Equal("$2.67", (2.675).ToString("C"));
                Assert.Equal("2.67", (2.675).ToString("N"));
                Assert.Equal("$2.67", string.Format("{0:C}", 2.675));
#endif
            }
        }

        // A picture such as "0.0" still goes through 15 significant digits on both runtimes.
        [Fact]
        public void A_double_written_with_a_picture_is_rounded_the_same_way_on_both_runtimes()
        {
            using (new CultureScope("en-US"))
            {
                Assert.Equal("0.4%", string.Format("{0:0.0}%", 0.35));
                Assert.Equal("2.68", (2.675).ToString("0.00"));
                Assert.Equal("1.01", (1.005).ToString("#,##0.00"));
            }
        }

        // An exception that names a parameter adds the name to its message, each runtime in its own
        // words. ObjectCopier throws one, and its test compares the start of the message for that reason.
        [Fact]
        public void How_an_ArgumentException_names_its_parameter()
        {
            ArgumentException error = new ArgumentException("The type must be serializable.", "source");

#if NETFRAMEWORK
            Assert.Equal("The type must be serializable.\r\nParameter name: source", error.Message);
#else
            Assert.Equal("The type must be serializable. (Parameter 'source')", error.Message);
#endif
        }

        [Fact]
        public void How_a_double_that_rounds_to_zero_from_below_is_written()
        {
            double change = -0.4;

            using (new CultureScope("en-US"))
            {
#if NETFRAMEWORK
                Assert.Equal("0", Math.Round(change).ToString());
                Assert.Equal("0.00", (-0.001).ToString("F2"));
                Assert.Equal("$0.00", (-0.001).ToString("C"));
#else
                // .NET 10 keeps the sign of a zero.
                Assert.Equal("-0", Math.Round(change).ToString());
                Assert.Equal("-0.00", (-0.001).ToString("F2"));
                Assert.Equal("($0.00)", (-0.001).ToString("C"));
#endif
            }
        }
    }
}

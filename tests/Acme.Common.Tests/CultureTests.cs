using System;
using System.Globalization;
using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    /// <summary>
    /// The legacy site runs under en-US (Web.config) and these libraries format with the current
    /// culture. This is what en-US means there: every number and date setting, and a table of
    /// values formatted and parsed with it, recorded from .NET Framework 4.8 on Windows.
    /// </summary>
    public class CultureTests
    {
        [Fact]
        public void En_US_formats_and_parses_the_way_it_was_recorded()
        {
            using (new CultureScope("en-US"))
                Recorded.Equal(Recorded.Text("culture.en-US.net48.txt"), CultureListing.Describe(CultureInfo.CurrentCulture), "culture.en-US.txt");
        }

#if !NETFRAMEWORK
        // On .NET 10 that culture is LegacyCulture.EnUS: CultureScope installs it, as a host does.
        [Fact]
        public void On_NET_10_the_sites_culture_is_one_object_that_cannot_be_changed()
        {
            Assert.Same(LegacyCulture.EnUS, LegacyCulture.EnUS);
            Assert.Equal("en-US", LegacyCulture.EnUS.Name);
            Assert.True(LegacyCulture.EnUS.IsReadOnly);
            Assert.Throws<InvalidOperationException>(() => LegacyCulture.EnUS.NumberFormat.CurrencySymbol = "USD");
            Assert.Throws<InvalidOperationException>(() => LegacyCulture.EnUS.DateTimeFormat.ShortTimePattern = "HH:mm");
        }
#endif
    }
}

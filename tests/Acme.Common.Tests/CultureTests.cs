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
    }
}

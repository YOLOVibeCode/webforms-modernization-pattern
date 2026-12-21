using System.Globalization;
using Acme.OrderDesk.Business;
using Acme.Testing;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class SiteCultureTests
    {
        [Fact]
        public void Is_the_culture_of_the_request()
        {
            using (new CultureScope("en-US"))
            {
                Assert.Equal("en-US", ((ISiteCulture)new SiteCulture()).Culture.Name);
            }
            using (new CultureScope("fr-FR"))
            {
                Assert.Equal("fr-FR", new SiteCulture().Culture.Name);
            }
        }
    }
}

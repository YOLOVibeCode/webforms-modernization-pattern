using Acme.OrderDesk.Business;
using Acme.Testing;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class SiteUpperCaseTests
    {
        private static string Upper(string text)
        {
            using (new CultureScope("en-US"))
            {
                return ((IUpperCase)new SiteUpperCase()).ToUpper(text);
            }
        }

        [Fact]
        public void Upper_cases_letters_and_leaves_the_rest()
        {
            Assert.Equal("SAVE10", Upper("save10"));
            Assert.Equal("CAF\u00c9 \u0391\u0392\u0393 \u0410\u0411", Upper("caf\u00e9 \u03b1\u03b2\u03b3 \u0430\u0431"));
            // One letter to one letter: the sharp s stays as it is.
            Assert.Equal("STRA\u00dfE", Upper("stra\u00dfe"));
        }

        [Fact]
        public void The_dotless_i_and_the_long_s_have_a_latin_upper_case()
        {
            Assert.Equal("I", Upper("\u0131"));
            Assert.Equal("S", Upper("\u017f"));
        }
    }
}

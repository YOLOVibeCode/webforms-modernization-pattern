using Acme.OrderDesk.Business;
using Acme.Testing;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class SiteTextOrderTests
    {
        private static int Sign(string x, string y)
        {
            using (new CultureScope("en-US"))
            {
                int answer = ((ITextOrder)new SiteTextOrder()).Compare(x, y);
                return answer < 0 ? -1 : answer > 0 ? 1 : 0;
            }
        }

        [Fact]
        public void Case_width_and_kana_type_do_not_count()
        {
            Assert.Equal(0, Sign("Cafe", "CAFE"));
            Assert.Equal(0, Sign("\uff21\uff23\uff2d\uff25", "acme"));
            Assert.Equal(0, Sign("\u3042\u3044", "\u30a2\u30a4"));
        }

        [Fact]
        public void Accents_count_after_the_letters()
        {
            Assert.Equal(-1, Sign("Cafe", "Caf\u00e9"));
            Assert.Equal(-1, Sign("Caf\u00e9", "Cafes"));
            Assert.Equal(0, Sign("Caf\u00e9", "Cafe\u0301"));
        }

        [Fact]
        public void A_hyphen_or_an_apostrophe_counts_only_when_the_letters_are_the_same()
        {
            // Windows' word sort, which .NET Framework uses: O'Brien comes after Oakridge.
            Assert.Equal(1, Sign("O'Brien", "Oakridge"));
            Assert.Equal(1, Sign("Oak-Ridge", "Oakridge"));
            Assert.Equal(-1, Sign("Oak-Ridge", "Oakridges"));
        }

        [Fact]
        public void Characters_the_comparison_looks_past_do_not_count()
        {
            Assert.Equal(0, Sign("Oak\u00adridge", "Oakridge"));
        }
    }
}

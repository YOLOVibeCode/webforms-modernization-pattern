using System.Globalization;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>ENTRY-9, the tier discount. The examples are golden cases in order-entry.json, where Calculate and Submit agree.</summary>
    public class TierDiscountsTests
    {
        private readonly ITierDiscounts _tiers = new TierDiscounts(new CentsOfPercent());

        [Theory]
        // "A gold customer gets 7% off what is not clearance": $15.83 of merchandise, $3.33 of it clearance
        [InlineData("GOLD", "12.50", "0.88")]
        // "Safety gear on a discounted order in Texas"
        [InlineData("GOLD", "140.00", "9.80")]
        // "A taxable amount below zero counts as zero"
        [InlineData("GOLD", "261.25", "18.29")]
        // "Stock sold in another browser before submit", the order that was saved
        [InlineData("GOLD", "1249.95", "87.50")]
        // "A silver customer gets 3% off"
        [InlineData("SILVER", "129.00", "3.87")]
        // "A complete order, and what it changes elsewhere"
        [InlineData("SILVER", "463.20", "13.90")]
        // "A bronze customer gets no tier discount"
        [InlineData("BRONZE", "129.00", "0")]
        public void A_tier_takes_its_percentage(string tier, string discountable, string discount)
        {
            Assert.Equal(
                decimal.Parse(discount, CultureInfo.InvariantCulture),
                _tiers.For(tier, decimal.Parse(discountable, CultureInfo.InvariantCulture)));
        }

        [Fact]
        public void Gold_is_7_percent_and_silver_3_percent_of_the_discountable_merchandise()
        {
            var percentages = new RecordingPercentages { Answer = 1.23m };
            var tiers = new TierDiscounts(percentages);

            Assert.Equal(1.23m, tiers.For("GOLD", 100m));
            Assert.Equal(1.23m, tiers.For("SILVER", 200m));
            Assert.Equal(new[] { "7% of 100", "3% of 200" }, percentages.Asked);
        }

        [Theory]
        [InlineData("BRONZE")]
        [InlineData("gold")]
        [InlineData("")]
        [InlineData(null)]
        public void Any_other_tier_gets_nothing(string tier)
        {
            var percentages = new RecordingPercentages { Answer = 1.23m };

            Assert.Equal(0m, new TierDiscounts(percentages).For(tier, 100m));
            Assert.Empty(percentages.Asked);
        }
    }
}

using System;
using System.Globalization;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>ENTRY-11 up to the rounding. The examples are golden cases in order-entry.json.</summary>
    public class TaxRatesTests
    {
        private readonly ITaxRates _taxes = new TaxRates();

        /// <summary>Calculate's rounding of the tax: to the cent, halves away from zero.</summary>
        private static decimal CalculateTax(ITaxRates taxes, string state, decimal net, decimal safety, decimal shipping)
        {
            return Math.Round(taxes.Taxable(state, net, safety, shipping) * taxes.Rate(state) / 100, 2, MidpointRounding.AwayFromZero);
        }

        [Theory]
        // "Sales tax in each state, with safety gear and freight": $12.50 of hardware and $18.00 of
        // safety gear, a bronze customer, shipping $14.95 ($39.95 to Alaska and Hawaii). The page
        // showed the tax and, in brackets, the rate.
        [InlineData("TX", "14.95", "8.25", "2.26")]
        [InlineData("CA", "14.95", "7.25", "2.21")]
        [InlineData("NY", "14.95", "8.875", "4.03")]
        [InlineData("FL", "14.95", "6", "0.75")]
        [InlineData("WA", "14.95", "6.5", "1.98")]
        [InlineData("AZ", "14.95", "5.6", "1.71")]
        [InlineData("HI", "39.95", "4", "1.22")]
        [InlineData("CO", "14.95", "2.9", "0.88")]
        [InlineData("AK", "39.95", "0", "0.00")]
        [InlineData("OR", "14.95", "0", "0.00")]
        public void Each_state_has_its_rate_and_its_taxable_amount(string state, string shipping, string rate, string tax)
        {
            Assert.Equal(rate, _taxes.Rate(state).ToString(CultureInfo.InvariantCulture));
            Assert.Equal(
                decimal.Parse(tax, CultureInfo.InvariantCulture),
                CalculateTax(_taxes, state, 30.50m, 18.00m, decimal.Parse(shipping, CultureInfo.InvariantCulture)));
        }

        [Fact]
        public void Texas_leaves_out_safety_gear_at_its_full_price_even_after_a_discount()
        {
            // "Safety gear on a discounted order in Texas": $140.00 less 7% is $130.20 net, of which
            // $90.00 was safety gear before the discount; shipping $29.95. The page showed $5.79.
            Assert.Equal(70.15m, _taxes.Taxable("TX", 130.20m, 90.00m, 29.95m));
            Assert.Equal(5.79m, CalculateTax(_taxes, "TX", 130.20m, 90.00m, 29.95m));
        }

        [Fact]
        public void A_taxable_amount_below_zero_counts_as_zero()
        {
            // "A taxable amount below zero counts as zero": $261.25 of safety gear less 7% to Florida.
            Assert.Equal(0m, _taxes.Taxable("FL", 242.96m, 261.25m, 14.95m));
        }

        [Fact]
        public void Freight_is_taxed_only_in_Texas_and_New_York()
        {
            // Written from the code.
            Assert.Equal(110m, _taxes.Taxable("TX", 100m, 0m, 10m));
            Assert.Equal(110m, _taxes.Taxable("NY", 100m, 0m, 10m));
            Assert.Equal(100m, _taxes.Taxable("CA", 100m, 0m, 10m));
            Assert.Equal(100m, _taxes.Taxable("FL", 100m, 0m, 10m));
        }

        [Fact]
        public void An_unknown_state_has_no_tax()
        {
            Assert.Equal(0m, _taxes.Rate("ZZ"));
            Assert.Equal(0m, _taxes.Rate(""));
            Assert.Equal(0m, _taxes.Rate(null));
        }

        [Fact]
        public void The_tax_the_two_copies_of_the_pricing_round_differently()
        {
            // "The quote and the saved order can differ by a cent": $12.75 to Florida at 6% is
            // 0.765. Calculate showed $0.77 (halves away from zero); Submit saved $0.76 (halves to even).
            decimal unrounded = _taxes.Taxable("FL", 12.75m, 0m, 7.95m) * _taxes.Rate("FL") / 100;

            Assert.Equal(0.765m, unrounded);
            Assert.Equal(0.77m, Math.Round(unrounded, 2, MidpointRounding.AwayFromZero));
            Assert.Equal(0.76m, Math.Round(unrounded, 2));
        }
    }
}

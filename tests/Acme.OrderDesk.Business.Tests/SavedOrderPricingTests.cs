using System.Globalization;
using System.Linq;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>
    /// Submit's copy of ENTRY-9 to ENTRY-11. Every example is an order a golden case in
    /// order-entry.json saved, with the figures the Orders table got.
    /// </summary>
    public class SavedOrderPricingTests
    {
        private readonly HistoryInMemory _history = new HistoryInMemory();
        private readonly CustomersInMemory _customers = new CustomersInMemory();

        private ISavedOrderPricing Pricing()
        {
            var percentages = new CentsOfPercent();
            return new SavedOrderPricing(new TierDiscounts(percentages), percentages, _history, new ShippingRates(), new TaxRates(), new CultureUpperCase());
        }

        private OrderPricing Price(int customerId, string lines, string shipState, bool rush, string promo)
        {
            var request = new OrderRequest { CustomerId = customerId, Cart = Carts.Of(lines), ShipState = shipState, Rush = rush, PromoCode = promo };
            return Pricing().Price(request, _customers.Find(customerId));
        }

        private static decimal Money(string amount)
        {
            return decimal.Parse(amount, CultureInfo.InvariantCulture);
        }

        [Theory]
        [InlineData("SAVE10 beats the gold tier, typed in lower case", 1, "3x1", "TX", false, " save10 ", "SAVE10", "129", "12.9", "14.95", "10.81", "141.86")]
        [InlineData("FREESHIP", 3, "2x1", "NY", false, "FREESHIP", "FREESHIP", "24.99", "0", "0", "2.22", "27.21")]
        [InlineData("WELCOME25 on a first order of exactly $200.00", 4, "1x14,8x5", "FL", false, "WELCOME25", "WELCOME25", "200", "25", "205", "10.5", "390.5")]
        [InlineData("WELCOME25 under $200.00", 4, "1x14,8x4", "FL", false, "WELCOME25", "WELCOME25", "193.25", "0", "169", "11.6", "373.85")]
        [InlineData("WELCOME25 when the only earlier order was cancelled", 5, "3x2", "TX", false, "WELCOME25", "WELCOME25", "258", "32.74", "14.95", "0", "240.21")]
        [InlineData("WELCOME25 for a customer with earlier orders", 1, "3x2", "TX", false, "WELCOME25", "WELCOME25", "258", "18.06", "14.95", "21.03", "275.92")]
        [InlineData("SPRING5 after May 2026", 3, "3x1", "NY", false, "SPRING5", "SPRING5", "129", "0", "14.95", "12.78", "156.73")]
        [InlineData("A promo code nobody knows", 3, "3x1", "NY", false, "BOGUS", "BOGUS", "129", "0", "14.95", "12.78", "156.73")]
        [InlineData("Free shipping from exactly $500.00 net", 3, "1x26,7x50", "NY", false, "", "", "500", "0", "0", "44.38", "544.38")]
        [InlineData("Rush and Alaska add to shipping", 6, "1x1", "AK", true, "", "", "12.5", "0.88", "47.95", "0", "59.57")]
        [InlineData("Safety gear on a discounted order in Texas", 1, "5x5,1x4", "TX", false, "", "", "140", "9.8", "29.95", "5.79", "165.94")]
        [InlineData("A tax-exempt customer", 5, "1x1", "TX", false, "", "", "12.5", "0.38", "7.95", "0", "20.07")]
        [InlineData("The quote and the saved order can differ by a cent", 4, "7x3", "FL", false, "", "", "12.75", "0", "7.95", "0.76", "21.46")]
        [InlineData("A customer already over the credit limit", 7, "1x1", "OR", false, "", "", "12.5", "0", "7.95", "0", "20.45")]
        [InlineData("An order that takes a customer over the credit limit", 3, "3x17", "NY", false, "", "", "2083.35", "0", "0", "184.9", "2268.25")]
        [InlineData("An order that stays under the credit limit", 3, "3x15", "NY", false, "", "", "1838.25", "0", "0", "163.14", "2001.39")]
        [InlineData("Stock sold in another browser before submit", 1, "9x5", "TX", false, "", "", "1249.95", "87.5", "0", "95.9", "1258.35")]
        [InlineData("A complete order, and what it changes elsewhere", 2, "3x2,5x12", "CA", false, "", "", "463.2", "13.9", "29.95", "32.57", "511.82")]
        [InlineData("Order numbers count up within the month", 3, "2x1", "NY", false, "", "", "24.99", "0", "7.95", "2.92", "35.86")]
        public void The_figures_a_saved_order_got(
            string goldenCase, int customerId, string lines, string shipState, bool rush, string promo,
            string savedPromo, string merchandise, string discount, string shipping, string tax, string total)
        {
            OrderPricing pricing = Price(customerId, lines, shipState, rush, promo);

            Assert.NotNull(goldenCase);
            Assert.Equal(savedPromo, pricing.PromoCode);
            Assert.Equal(Money(merchandise), pricing.Merchandise);
            Assert.Equal(Money(discount), pricing.Discount);
            Assert.Equal(Money(shipping), pricing.Shipping);
            Assert.Equal(Money(tax), pricing.Tax);
            Assert.Equal(Money(total), pricing.Total);
        }

        [Fact]
        public void Only_WELCOME25_asks_how_many_orders_the_customer_has()
        {
            Price(3, "3x1", "NY", false, "SAVE10");
            Price(3, "3x1", "NY", false, "");
            Assert.Empty(_history.Asked);

            Price(4, "1x14,8x5", "FL", false, " welcome25");
            Assert.Equal(new[] { 4 }, _history.Asked.ToArray());
        }
    }
}

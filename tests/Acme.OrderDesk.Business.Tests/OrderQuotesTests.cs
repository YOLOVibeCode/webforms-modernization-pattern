using System;
using System.Globalization;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>
    /// ENTRY-17 with Calculate's copy of ENTRY-9 to ENTRY-11. Every example is a Calculate the golden
    /// cases in order-entry.json clicked, on Sunday 12/20/2026 at 11:02 PM, and what the page showed.
    /// </summary>
    public class OrderQuotesTests
    {
        private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");

        private readonly FixedClock _clock = new FixedClock(new DateTime(2026, 12, 20, 23, 2, 40));
        private readonly HistoryInMemory _history = new HistoryInMemory();

        private IOrderQuotes Quotes()
        {
            var percentages = new CentsOfPercent();
            return new OrderQuotes(
                new CustomersInMemory(), new TierDiscounts(percentages), percentages, _history, new ShippingRates(), new TaxRates(),
                new HalfAwayFromZero(), new ShipDates(), new CreditCheck(new BalancesInMemory()), _clock, new CultureUpperCase());
        }

        private OrderQuote Quote(string customer, string lines, string shipState, bool rush, string promo)
        {
            return Quotes().Quote(new OrderRequest
            {
                CustomerId = customer == "" ? (int?)null : int.Parse(customer, CultureInfo.InvariantCulture),
                Cart = lines == "" ? new Cart() : Carts.Of(lines),
                ShipState = shipState,
                Rush = rush,
                PromoCode = promo,
            });
        }

        private static string Money(decimal amount)
        {
            return amount.ToString("C", EnUs);
        }

        [Theory]
        [InlineData("Weights are added as binary floating-point numbers", "4", "1x31,4x2", "FL", false, "", "", "$438.03", "$0.00", "$59.20", "$26.28 (6%)", "$523.51", "", "", "Ships Monday, December 21")]
        [InlineData("A gold customer gets 7% off what is not clearance", "1", "1x1,10x1", "TX", false, "", "", "$15.83", "$0.88", "$7.95", "$1.89 (8.25%)", "$24.79", "", "", "Ships Monday, December 21")]
        [InlineData("A silver customer gets 3% off", "2", "3x1", "CA", false, "", "", "$129.00", "$3.87", "$14.95", "$9.07 (7.25%)", "$149.15", "", "", "Ships Monday, December 21")]
        [InlineData("A bronze customer gets no tier discount", "3", "3x1", "NY", false, "", "", "$129.00", "$0.00", "$14.95", "$12.78 (8.875%)", "$156.73", "", "", "Ships Monday, December 21")]
        [InlineData("SAVE10 beats the gold tier, typed in lower case with spaces", "1", "3x1", "TX", false, " save10 ", "", "$129.00", "$12.90", "$14.95", "$10.81 (8.25%)", "$141.86", "SAVE10 applied: 10% off.", "", "Ships Monday, December 21")]
        [InlineData("SAVE10 on clearance alone", "4", "10x1", "FL", false, "SAVE10", "", "$3.33", "$0.00", "$7.95", "$0.20 (6%)", "$11.48", "SAVE10 not applied: the tier discount is better.", "", "Ships Monday, December 21")]
        [InlineData("FREESHIP", "3", "2x1", "NY", false, "FREESHIP", "", "$24.99", "$0.00", "FREE", "$2.22 (8.875%)", "$27.21", "FREESHIP applied.", "", "Ships Monday, December 21")]
        [InlineData("FREESHIP with rush, to Alaska", "6", "2x1", "AK", true, "FREESHIP", "", "$24.99", "$1.75", "$40.00", "$0.00 (0%)", "$63.24", "FREESHIP applied.", "", "Ships Monday, December 21")]
        [InlineData("WELCOME25 on a first order of exactly $200.00", "4", "1x14,8x5", "FL", false, "WELCOME25", "", "$200.00", "$25.00", "$205.00", "$10.50 (6%)", "$390.50", "WELCOME25 applied: $25.00 off.", "", "Ships Monday, December 21")]
        [InlineData("WELCOME25 under $200.00", "4", "1x14,8x4", "FL", false, "WELCOME25", "", "$193.25", "$0.00", "$169.00", "$11.60 (6%)", "$373.85", "WELCOME25 needs $200.00 of merchandise.", "", "Ships Monday, December 21")]
        [InlineData("WELCOME25 when the only earlier order was cancelled", "5", "3x2", "TX", false, "WELCOME25", "", "$258.00", "$32.74", "$14.95", "exempt", "$240.21", "WELCOME25 applied: $25.00 off.", "", "Ships Monday, December 21")]
        [InlineData("WELCOME25 for a customer with earlier orders", "1", "3x2", "TX", false, "WELCOME25", "", "$258.00", "$18.06", "$14.95", "$21.03 (8.25%)", "$275.92", "WELCOME25 is for a customer's first order.", "", "Ships Monday, December 21")]
        [InlineData("SPRING5 after May 2026", "3", "3x1", "NY", false, "SPRING5", "", "$129.00", "$0.00", "$14.95", "$12.78 (8.875%)", "$156.73", "SPRING5 ended May 31.", "", "Ships Monday, December 21")]
        [InlineData("A promo code nobody knows", "3", "3x1", "NY", false, "BOGUS", "", "$129.00", "$0.00", "$14.95", "$12.78 (8.875%)", "$156.73", "Promo code not recognized.", "", "Ships Monday, December 21")]
        [InlineData("Shipping for exactly 5 lb", "3", "2x1", "NY", false, "", "", "$24.99", "$0.00", "$7.95", "$2.92 (8.875%)", "$35.86", "", "", "Ships Monday, December 21")]
        [InlineData("Shipping for just over 5 lb", "3", "2x1,7x1", "NY", false, "", "", "$29.24", "$0.00", "$14.95", "$3.92 (8.875%)", "$48.11", "", "", "Ships Monday, December 21")]
        [InlineData("Shipping for exactly 20 lb", "3", "2x4", "NY", false, "", "", "$99.96", "$0.00", "$14.95", "$10.20 (8.875%)", "$125.11", "", "", "Ships Monday, December 21")]
        [InlineData("Shipping for exactly 70 lb", "3", "2x14", "NY", false, "", "", "$332.37", "$0.00", "$29.95", "$32.16 (8.875%)", "$394.48", "", "", "Ships Monday, December 21")]
        [InlineData("Shipping for just over 70 lb", "3", "2x14,7x1", "NY", false, "", "", "$336.62", "$0.00", "$30.40", "$32.57 (8.875%)", "$399.59", "", "", "Ships Monday, December 21")]
        [InlineData("Shipping for an 80 lb bag", "3", "8x1", "NY", false, "", "", "$6.75", "$0.00", "$34.45", "$3.66 (8.875%)", "$44.86", "", "", "Ships Monday, December 21")]
        [InlineData("Free shipping from exactly $500.00 net", "3", "1x26,7x50", "NY", false, "", "", "$500.00", "$0.00", "FREE", "$44.38 (8.875%)", "$544.38", "", "", "Ships Monday, December 21")]
        [InlineData("Shipping is charged at $499.99 net", "3", "1x40,2x1", "NY", false, "", "", "$499.99", "$0.00", "$76.30", "$51.15 (8.875%)", "$627.44", "", "", "Ships Monday, December 21")]
        [InlineData("Rush and Alaska add to shipping", "6", "1x1", "AK", true, "", "", "$12.50", "$0.88", "$47.95", "$0.00 (0%)", "$59.57", "", "", "Ships Monday, December 21")]
        [InlineData("Hawaii adds to shipping", "3", "1x1", "HI", false, "", "", "$12.50", "$0.00", "$32.95", "$0.50 (4%)", "$45.95", "", "", "Ships Monday, December 21")]
        [InlineData("Sales tax in each state, with safety gear and freight", "3", "1x1,5x1", "TX", false, "", "", "$30.50", "$0.00", "$14.95", "$2.26 (8.25%)", "$47.71", "", "", "Ships Monday, December 21")]
        [InlineData("Sales tax in each state, with safety gear and freight", "3", "1x1,5x1", "CA", false, "", "", "$30.50", "$0.00", "$14.95", "$2.21 (7.25%)", "$47.66", "", "", "Ships Monday, December 21")]
        [InlineData("Sales tax in each state, with safety gear and freight", "3", "1x1,5x1", "NY", false, "", "", "$30.50", "$0.00", "$14.95", "$4.03 (8.875%)", "$49.48", "", "", "Ships Monday, December 21")]
        [InlineData("Sales tax in each state, with safety gear and freight", "3", "1x1,5x1", "FL", false, "", "", "$30.50", "$0.00", "$14.95", "$0.75 (6%)", "$46.20", "", "", "Ships Monday, December 21")]
        [InlineData("Sales tax in each state, with safety gear and freight", "3", "1x1,5x1", "WA", false, "", "", "$30.50", "$0.00", "$14.95", "$1.98 (6.5%)", "$47.43", "", "", "Ships Monday, December 21")]
        [InlineData("Sales tax in each state, with safety gear and freight", "3", "1x1,5x1", "AZ", false, "", "", "$30.50", "$0.00", "$14.95", "$1.71 (5.6%)", "$47.16", "", "", "Ships Monday, December 21")]
        [InlineData("Sales tax in each state, with safety gear and freight", "3", "1x1,5x1", "HI", false, "", "", "$30.50", "$0.00", "$39.95", "$1.22 (4%)", "$71.67", "", "", "Ships Monday, December 21")]
        [InlineData("Sales tax in each state, with safety gear and freight", "3", "1x1,5x1", "CO", false, "", "", "$30.50", "$0.00", "$14.95", "$0.88 (2.9%)", "$46.33", "", "", "Ships Monday, December 21")]
        [InlineData("Sales tax in each state, with safety gear and freight", "3", "1x1,5x1", "AK", false, "", "", "$30.50", "$0.00", "$39.95", "$0.00 (0%)", "$70.45", "", "", "Ships Monday, December 21")]
        [InlineData("Sales tax in each state, with safety gear and freight", "3", "1x1,5x1", "OR", false, "", "", "$30.50", "$0.00", "$14.95", "$0.00 (0%)", "$45.45", "", "", "Ships Monday, December 21")]
        [InlineData("Safety gear on a discounted order in Texas", "1", "5x5,1x4", "TX", false, "", "", "$140.00", "$9.80", "$29.95", "$5.79 (8.25%)", "$165.94", "", "", "Ships Monday, December 21")]
        [InlineData("A taxable amount below zero counts as zero", "1", "6x10", "FL", false, "", "", "$261.25", "$18.29", "$14.95", "$0.00 (6%)", "$257.91", "", "", "Ships Monday, December 21")]
        [InlineData("A tax-exempt customer", "5", "1x1", "TX", false, "", "", "$12.50", "$0.38", "$7.95", "exempt", "$20.07", "", "", "Ships Monday, December 21")]
        [InlineData("The quote and the saved order can differ by a cent", "4", "7x3", "FL", false, "", "", "$12.75", "$0.00", "$7.95", "$0.77 (6%)", "$21.47", "", "", "Ships Monday, December 21")]
        [InlineData("A customer already over the credit limit", "7", "1x1", "OR", false, "", "", "$12.50", "$0.00", "$7.95", "$0.00 (0%)", "$20.45", "", "This order will go on CREDIT HOLD: open balance $1,610.10 plus this order is over the $1,500.00 limit.", "Ships Monday, December 21")]
        [InlineData("An order that takes a customer over the credit limit", "3", "3x17", "NY", false, "", "", "$2,083.35", "$0.00", "FREE", "$184.90 (8.875%)", "$2,268.25", "", "This order will go on CREDIT HOLD: open balance $280.83 plus this order is over the $2,500.00 limit.", "Ships Monday, December 21")]
        [InlineData("An order that stays under the credit limit", "3", "3x15", "NY", false, "", "", "$1,838.25", "$0.00", "FREE", "$163.14 (8.875%)", "$2,001.39", "", "", "Ships Monday, December 21")]
        [InlineData("Calculate and submit need a customer", "", "1x1", "AK", false, "", "Select a customer first.", null, null, null, null, null, null, null, null)]
        [InlineData("Calculate and submit need a line", "1", "", "TX", false, "", "Add at least one line.", null, null, null, null, null, null, null, null)]
        [InlineData("A complete order, and what it changes elsewhere", "2", "3x2,5x12", "CA", false, "", "", "$463.20", "$13.90", "$29.95", "$32.57 (7.25%)", "$511.82", "", "", "Ships Monday, December 21")]
        [InlineData("When an order ships, with and without rush", "3", "1x1", "NY", false, "", "", "$12.50", "$0.00", "$7.95", "$1.81 (8.875%)", "$22.26", "", "", "Ships Monday, December 21")]
        [InlineData("When an order ships, with and without rush", "3", "1x1", "NY", true, "", "", "$12.50", "$0.00", "$22.95", "$3.15 (8.875%)", "$38.60", "", "", "Ships Monday, December 21")]
        public void What_Calculate_showed(
            string goldenCase, string customer, string lines, string shipState, bool rush, string promo, string error,
            string merchandise, string discount, string shipping, string tax, string total, string promoMessage, string credit, string shipDate)
        {
            OrderQuote quote = Quote(customer, lines, shipState, rush, promo);

            // the quote, written the way the page writes it
            Assert.NotNull(goldenCase);
            // the page's error label is empty when Calculate quotes
            Assert.Equal(error, quote.Error ?? "");
            if (quote.Error != null)
                return;
            Assert.Equal(merchandise, Money(quote.Merchandise));
            Assert.Equal(discount, Money(quote.Discount));
            Assert.Equal(shipping, quote.Shipping == 0 ? "FREE" : Money(quote.Shipping));
            Assert.Equal(tax, quote.TaxExempt ? "exempt" : Money(quote.Tax) + " (" + quote.Rate.ToString(EnUs) + "%)");
            Assert.Equal(total, Money(quote.Total));
            Assert.Equal(promoMessage, quote.PromoMessage);
            Assert.Equal(credit, quote.Credit.OverLimit
                ? "This order will go on CREDIT HOLD: open balance " + Money(quote.Credit.OpenBalance) + " plus this order is over the " + Money(quote.Credit.CreditLimit) + " limit."
                : "");
            Assert.Equal(shipDate, "Ships " + quote.ShipDate.ToString("dddd, MMMM d", EnUs));
        }

        // SPRING5 before it ended, written from the code: a CI run cannot go back to May 2026.
        [Fact]
        public void SPRING5_takes_another_5_percent_until_the_end_of_May_31_2026()
        {
            _clock.Now = new DateTime(2026, 5, 31, 23, 59, 59);

            OrderQuote quote = Quote("1", "3x1", "TX", false, "spring5");

            Assert.Equal("SPRING5 applied: 5% off.", quote.PromoMessage);
            Assert.Equal(9.03m + 6.45m, quote.Discount);   // gold 7% of $129.00, then 5% of it on top
        }

        [Fact]
        public void SPRING5_has_ended_a_moment_after_23_59_59_on_May_31()
        {
            _clock.Now = new DateTime(2026, 5, 31, 23, 59, 59).AddMilliseconds(1);

            OrderQuote quote = Quote("1", "3x1", "TX", false, "SPRING5");

            Assert.Equal("SPRING5 ended May 31.", quote.PromoMessage);
            Assert.Equal(9.03m, quote.Discount);
        }

        [Fact]
        public void Only_WELCOME25_asks_how_many_orders_the_customer_has()
        {
            Quote("3", "3x1", "NY", false, "SAVE10");
            Assert.Empty(_history.Asked);

            Quote("4", "1x14,8x5", "FL", false, "WELCOME25");
            Assert.Equal(new[] { 4 }, _history.Asked.ToArray());
        }

        [Fact]
        public void The_ship_date_is_from_the_time_of_the_click()
        {
            _clock.Now = new DateTime(2026, 12, 14, 15, 30, 0);   // a Monday, after 2 PM and before 4 PM

            Assert.Equal(new DateTime(2026, 12, 15), Quote("3", "1x1", "NY", false, "").ShipDate);
            Assert.Equal(new DateTime(2026, 12, 14), Quote("3", "1x1", "NY", true, "").ShipDate);
        }
    }
}

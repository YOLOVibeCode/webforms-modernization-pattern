using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>ENTRY-6. The examples are lines of the golden cases in order-entry.json.</summary>
    public class QuantityBreaksTests
    {
        private readonly IQuantityBreaks _breaks = new QuantityBreaks(new HalfAwayFromZero());

        [Theory]
        // "Quantity breaks at 10, 50 and 100 units"
        [InlineData("HARDWARE", 9, "12.50", "0", "112.50")]
        [InlineData("HARDWARE", 10, "24.99", "5", "237.41")]
        [InlineData("TOOLS", 49, "34.95", "5", "1626.92")]
        [InlineData("SAFETY", 50, "18.00", "10", "810.00")]
        [InlineData("HARDWARE", 99, "4.25", "10", "378.68")]
        [InlineData("HARDWARE", 100, "6.75", "15", "573.75")]
        // "Adding a product that is already on the order adds to its line": 5 + 6 units
        [InlineData("HARDWARE", 11, "12.50", "5", "130.63")]
        // "Clearance items never get a quantity break"
        [InlineData("CLEARANCE", 50, "3.33", "0", "166.50")]
        [InlineData("CLEARANCE", 8, "5.00", "0", "40.00")]
        // "A line total rounds half a cent away from zero": 332.025
        [InlineData("TOOLS", 10, "34.95", "5", "332.03")]
        public void A_line_gets_the_break_for_its_quantity(string category, int quantity, string unitPrice, string breakPct, string lineTotal)
        {
            PricedLine line = _breaks.Price(category, quantity, decimal.Parse(unitPrice, System.Globalization.CultureInfo.InvariantCulture));

            Assert.Equal(decimal.Parse(breakPct, System.Globalization.CultureInfo.InvariantCulture), line.DiscountPct);
            Assert.Equal(decimal.Parse(lineTotal, System.Globalization.CultureInfo.InvariantCulture), line.LineTotal);
        }

        [Fact]
        public void The_line_total_is_the_rounding_of_quantity_times_price_less_the_break()
        {
            var rounding = new RecordingRounding { Answer = 332.03m };

            PricedLine line = new QuantityBreaks(rounding).Price("TOOLS", 10, 34.95m);

            Assert.Equal(new[] { 332.025m }, rounding.Asked);
            Assert.Equal(332.03m, line.LineTotal);
        }

        [Fact]
        public void The_break_is_a_whole_percent_written_without_decimals()
        {
            // The cart shows it as it is: "5", not "5.00".
            Assert.Equal("5", _breaks.Price("TOOLS", 10, 34.95m).DiscountPct.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal("0", _breaks.Price("CLEARANCE", 50, 3.33m).DiscountPct.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}

using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>
    /// ENTRY-10. The examples are golden cases in order-entry.json; each weight is added up the
    /// way the cart adds it, and the net is the merchandise less the discount the page showed.
    /// </summary>
    public class ShippingRatesTests
    {
        private readonly IShippingRates _rates = new ShippingRates();

        [Fact]
        public void By_weight_up_to_5_20_and_70_lb()
        {
            Assert.Equal(7.95m, _rates.Charge(1 * 5.0, 24.99m, false, false, "NY"));              // "Shipping for exactly 5 lb"
            Assert.Equal(14.95m, _rates.Charge(1 * 5.0 + 1 * 0.1, 29.24m, false, false, "NY"));   // "Shipping for just over 5 lb"
            Assert.Equal(14.95m, _rates.Charge(4 * 5.0, 99.96m, false, false, "NY"));             // "Shipping for exactly 20 lb"
            Assert.Equal(29.95m, _rates.Charge(14 * 5.0, 332.37m, false, false, "NY"));           // "Shipping for exactly 70 lb"
        }

        [Fact]
        public void Above_70_lb_45_cents_for_each_pound_or_part_of_one()
        {
            Assert.Equal(30.40m, _rates.Charge(14 * 5.0 + 1 * 0.1, 336.62m, false, false, "NY"));  // "Shipping for just over 70 lb"
            Assert.Equal(34.45m, _rates.Charge(1 * 80.0, 6.75m, false, false, "NY"));             // "Shipping for an 80 lb bag"
            Assert.Equal(76.30m, _rates.Charge(40 * 4.2 + 1 * 5.0, 499.99m, false, false, "NY")); // "Shipping is charged at $499.99 net"
        }

        [Fact]
        public void A_weight_a_hair_over_a_whole_pound_pays_for_the_next_pound()
        {
            // "Weights are added as binary floating-point numbers": 31 x 4.2 lb + 2 x 1.9 lb is
            // 134.00000000000003, so 65 pounds over 70 are charged, not 64 ($58.75).
            Assert.Equal(59.20m, _rates.Charge(31 * 4.2 + 2 * 1.9, 438.03m, false, false, "FL"));
        }

        [Fact]
        public void Free_from_500_dollars_net_or_with_FREESHIP()
        {
            Assert.Equal(0m, _rates.Charge(26 * 4.2 + 50 * 0.1, 500.00m, false, false, "NY"));   // "Free shipping from exactly $500.00 net"
            Assert.Equal(0m, _rates.Charge(17 * 6.5, 2083.35m, false, false, "NY"));              // "An order that takes a customer over the credit limit"
            Assert.Equal(0m, _rates.Charge(1 * 5.0, 24.99m, true, false, "NY"));                  // "FREESHIP"
        }

        [Fact]
        public void Rush_Alaska_and_Hawaii_are_added_even_when_shipping_is_free()
        {
            Assert.Equal(47.95m, _rates.Charge(1 * 4.2, 11.62m, false, true, "AK"));              // "Rush and Alaska add to shipping"
            Assert.Equal(32.95m, _rates.Charge(1 * 4.2, 12.50m, false, false, "HI"));             // "Hawaii adds to shipping"
            Assert.Equal(40.00m, _rates.Charge(1 * 5.0, 23.24m, true, true, "AK"));               // "FREESHIP with rush, to Alaska"
        }
    }
}

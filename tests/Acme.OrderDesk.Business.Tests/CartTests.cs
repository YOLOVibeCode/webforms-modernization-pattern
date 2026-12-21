using System.Globalization;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>ENTRY-7 and the sums the pricing starts from. The carts are those of golden cases in order-entry.json.</summary>
    public class CartTests
    {
        private static CartLine Line(string sku, string category, int quantity, decimal unitPrice, double weightLbs, decimal lineTotal)
        {
            return new CartLine { Sku = sku, Category = category, Quantity = quantity, UnitPrice = unitPrice, WeightLbs = weightLbs, LineTotal = lineTotal };
        }

        private static Cart CartOf(params CartLine[] lines)
        {
            var cart = new Cart();
            foreach (CartLine line in lines) cart.Lines.Add(line);
            return cart;
        }

        [Fact]
        public void An_empty_cart_has_nothing_in_it()
        {
            var cart = new Cart();

            Assert.Equal(0, cart.Count);
            Assert.Equal(0m, cart.Merchandise);
            Assert.Equal(0d, cart.Weight);
        }

        [Fact]
        public void Weights_add_up_in_binary_floating_point()
        {
            // "Weights are added as binary floating-point numbers": 31 x 4.2 lb + 2 x 1.9 lb.
            // The page shows "134 lb"; the shipping it charged ($59.20) is for one pound more than 134.
            Cart cart = CartOf(
                Line("HW-1001", "HARDWARE", 31, 12.50m, 4.2, 368.13m),
                Line("TL-2002", "TOOLS", 2, 34.95m, 1.9, 69.90m));

            Assert.Equal(2, cart.Count);
            Assert.Equal("134.00000000000003", cart.Weight.ToString("R", CultureInfo.InvariantCulture));
            Assert.Equal(438.03m, cart.Merchandise);
        }

        [Fact]
        public void Clearance_and_safety_gear_are_summed_on_their_own()
        {
            // "A gold customer gets 7% off what is not clearance": merchandise $15.83, of it $3.33 clearance.
            Cart gold = CartOf(
                Line("HW-1001", "HARDWARE", 1, 12.50m, 4.2, 12.50m),
                Line("CL-9001", "CLEARANCE", 1, 3.33m, 0.7, 3.33m));
            // "Safety gear on a discounted order in Texas": merchandise $140.00, of it $90.00 safety gear.
            Cart texas = CartOf(
                Line("SF-3001", "SAFETY", 5, 18.00m, 1.1, 90.00m),
                Line("HW-1001", "HARDWARE", 4, 12.50m, 4.2, 50.00m));

            Assert.Equal(15.83m, gold.Merchandise);
            Assert.Equal(3.33m, gold.Clearance);
            Assert.Equal(0m, gold.Safety);
            Assert.Equal(140.00m, texas.Merchandise);
            Assert.Equal(0m, texas.Clearance);
            Assert.Equal(90.00m, texas.Safety);
        }

        [Fact]
        public void Eight_lines_and_their_weight()
        {
            // "An order has at most 8 lines": one of each of the first eight products, then a ninth bolt.
            Cart cart = CartOf(
                Line("HW-1001", "HARDWARE", 2, 12.50m, 4.2, 25.00m),
                Line("HW-1002", "HARDWARE", 1, 24.99m, 5.0, 24.99m),
                Line("TL-2001", "TOOLS", 1, 129.00m, 6.5, 129.00m),
                Line("TL-2002", "TOOLS", 1, 34.95m, 1.9, 34.95m),
                Line("SF-3001", "SAFETY", 1, 18.00m, 1.1, 18.00m),
                Line("SF-3002", "SAFETY", 1, 27.50m, 0.9, 27.50m),
                Line("HW-1003", "HARDWARE", 1, 4.25m, 0.1, 4.25m),
                Line("HW-1004", "HARDWARE", 1, 6.75m, 80.0, 6.75m));

            Assert.Equal(8, cart.Count);
            // The page shows "8 line(s), shipping weight 103.9 lb", written with 15 significant digits.
            Assert.Equal("103.9", cart.Weight.ToString("G15", CultureInfo.InvariantCulture));
        }
    }
}

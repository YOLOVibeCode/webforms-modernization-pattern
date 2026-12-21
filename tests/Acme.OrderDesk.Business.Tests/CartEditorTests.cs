using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>ENTRY-5, ENTRY-6 and ENTRY-8. The examples are golden cases in order-entry.json.</summary>
    public class CartEditorTests
    {
        private readonly ICartEditor _editor = new CartEditor(new ProductsInMemory(), new QuantityBreaks(new HalfAwayFromZero()), new FixedCulture());

        private Cart Add(Cart cart, string productId, string quantity)
        {
            CartChange change = _editor.Add(cart, productId, quantity);
            Assert.Null(change.Error);
            return change.Cart;
        }

        [Fact]
        public void A_line_needs_a_product()
        {
            CartChange change = _editor.Add(new Cart(), "", "1");

            Assert.Equal("Select a product.", change.Error);
            Assert.Null(change.Cart);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-1")]
        [InlineData("abc")]
        [InlineData("1.5")]
        [InlineData("")]
        public void A_quantity_must_be_a_whole_number_of_1_or_more(string quantity)
        {
            Assert.Equal("Quantity must be a whole number of 1 or more.", _editor.Add(new Cart(), "1", quantity).Error);
        }

        [Fact]
        public void Spaces_around_the_quantity_do_not_matter()
        {
            Cart cart = Add(new Cart(), "1", " 5 ");

            Assert.Equal(5, Assert.Single(cart.Lines).Quantity);
        }

        [Fact]
        public void No_more_than_999_of_one_item_and_no_more_than_the_stock()
        {
            Assert.Equal("No more than 999 of one item per order. Call the warehouse for pallet quantities.", _editor.Add(new Cart(), "7", "1000").Error);
            Assert.Equal("Only 900 of HW-1003 in stock.", _editor.Add(new Cart(), "7", "999").Error);
            Assert.Equal(900, Assert.Single(Add(new Cart(), "7", "900").Lines).Quantity);
        }

        [Fact]
        public void A_new_line_takes_the_product_as_it_is_now()
        {
            CartLine line = Assert.Single(Add(new Cart(), "4", "10").Lines);

            Assert.Equal(4, line.ProductId);
            Assert.Equal("TL-2002", line.Sku);
            Assert.Equal("Framing Hammer 22 oz", line.Name);
            Assert.Equal("TOOLS", line.Category);
            Assert.Equal(34.95m, line.UnitPrice);
            Assert.Equal(1.9, line.WeightLbs);
            Assert.Equal(10, line.Quantity);
            Assert.Equal(5m, line.DiscountPct);
            Assert.Equal(332.03m, line.LineTotal);
        }

        [Fact]
        public void Adding_a_product_already_on_the_order_adds_to_its_line_and_prices_it_again()
        {
            Cart cart = Add(Add(new Cart(), "1", "5"), "1", "6");

            CartLine line = Assert.Single(cart.Lines);
            Assert.Equal(11, line.Quantity);
            Assert.Equal(5m, line.DiscountPct);
            Assert.Equal(130.63m, line.LineTotal);
        }

        [Fact]
        public void Adding_past_the_stock_leaves_the_order_as_it_was()
        {
            Cart cart = Add(new Cart(), "9", "4");

            CartChange refused = _editor.Add(cart, "9", "3");

            Assert.Equal("Only 6 of TL-2003 in stock.", refused.Error);
            Assert.Equal(4, Assert.Single(cart.Lines).Quantity);
            Assert.Equal(6, Assert.Single(Add(cart, "9", "2").Lines).Quantity);
        }

        [Fact]
        public void An_order_has_at_most_8_lines_but_a_ninth_unit_of_one_of_them_is_fine()
        {
            Cart cart = new Cart();
            for (int product = 1; product <= 8; product++)
                cart = Add(cart, product.ToString(), "1");

            Assert.Equal("An order can have at most 8 lines.", _editor.Add(cart, "9", "1").Error);
            Cart more = Add(cart, "1", "1");
            Assert.Equal(8, more.Count);
            Assert.Equal(2, more.Lines[0].Quantity);
        }

        [Fact]
        public void Adding_never_changes_the_cart_it_was_given()
        {
            Cart before = Add(new Cart(), "1", "5");

            Cart after = Add(before, "1", "6");

            Assert.NotSame(before, after);
            Assert.Equal(5, before.Lines[0].Quantity);
            Assert.Equal(11, after.Lines[0].Quantity);
        }

        [Fact]
        public void Remove_takes_a_line_off_the_cart_it_is_given()
        {
            // "Removing lines": two lines, then the first twice.
            Cart cart = Add(Add(new Cart(), "1", "1"), "2", "1");

            Cart once = _editor.Remove(cart, 0);
            Assert.Same(cart, once);
            Assert.Equal("HW-1002", Assert.Single(once.Lines).Sku);
            Assert.Empty(_editor.Remove(once, 0).Lines);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(1)]
        public void Removing_a_line_that_is_not_there_changes_nothing(int index)
        {
            Cart cart = Add(new Cart(), "1", "1");

            Assert.Equal(1, _editor.Remove(cart, index).Count);
        }
    }
}

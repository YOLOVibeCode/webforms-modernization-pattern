using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>Carts of seeded products, filled the way the page fills them.</summary>
    internal static class Carts
    {
        private static readonly ICartEditor Editor = new CartEditor(new ProductsInMemory(), new QuantityBreaks(new HalfAwayFromZero()), new FixedCulture());

        /// <summary>Lines written "product x quantity", separated by commas: "1x14,8x5".</summary>
        public static Cart Of(string lines)
        {
            Cart cart = new Cart();
            foreach (string line in lines.Split(','))
            {
                string[] parts = line.Split('x');
                CartChange change = Editor.Add(cart, parts[0], parts[1]);
                Assert.Null(change.Error);
                cart = change.Cart;
            }
            return cart;
        }
    }
}

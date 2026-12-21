using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class ProductLookupTests : SeededDatabase
    {
        private readonly IProductLookup _products = new ProductLookup();

        [Fact]
        public void Finds_a_product_as_the_seed_wrote_it()
        {
            Product product = _products.Find(4);

            Assert.Equal(4, product.Id);
            Assert.Equal("TL-2002", product.Sku);
            Assert.Equal("Framing Hammer 22 oz", product.Name);
            Assert.Equal("TOOLS", product.Category);
            Assert.Equal(34.95m, product.UnitPrice);
            Assert.Equal(1.9, product.WeightLbs);
            Assert.Equal(150, product.UnitsInStock);
        }

        [Fact]
        public void Finds_a_discontinued_product_too()
        {
            Product product = _products.Find(12);

            Assert.Equal("TL-1999", product.Sku);
            Assert.Equal(0, product.UnitsInStock);
        }
    }
}

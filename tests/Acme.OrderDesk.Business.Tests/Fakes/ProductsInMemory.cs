using System.Collections.Generic;
using System.Linq;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>Products held in a list; the seeded ones unless the test gives others.</summary>
    internal sealed class ProductsInMemory : IProductLookup
    {
        public readonly List<Product> Products;

        public ProductsInMemory()
            : this(Seeded.Products())
        {
        }

        public ProductsInMemory(List<Product> products)
        {
            Products = products;
        }

        public Product Find(int productId)
        {
            return Products.Single(p => p.Id == productId);
        }
    }
}

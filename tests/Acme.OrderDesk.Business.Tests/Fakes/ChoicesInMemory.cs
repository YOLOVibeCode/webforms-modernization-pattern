using System.Collections.Generic;
using System.Linq;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>Active customers and products for sale held in lists, as the adapters would return them.</summary>
    internal sealed class ChoicesInMemory : IActiveCustomers, IProductsForSale
    {
        public List<Customer> Customers = Seeded.Customers();
        public List<Product> Products = Seeded.Products().Where(p => p.Id != 12).OrderBy(p => p.Sku).ToList();

        IList<Customer> IActiveCustomers.All()
        {
            return Customers;
        }

        IList<Product> IProductsForSale.All()
        {
            return Products;
        }
    }
}

using System.Linq;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class ChoicesTests : SeededDatabase
    {
        [Fact]
        public void The_active_customers_in_the_database_s_order()
        {
            Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7 }, new ActiveCustomers().All().Select(c => c.Id).ToArray());
            Assert.Equal("Caf\u00e9 Royale Supply", new ActiveCustomers().All()[1].Name);
        }

        [Fact]
        public void The_products_not_discontinued_in_SKU_order()
        {
            var products = new ProductsForSale().All();

            Assert.Equal(
                new[] { "CL-9001", "CL-9002", "HW-1001", "HW-1002", "HW-1003", "HW-1004", "SF-3001", "SF-3002", "TL-2001", "TL-2002", "TL-2003" },
                products.Select(p => p.Sku).ToArray());
            Product hammer = products.Single(p => p.Sku == "TL-2002");
            Assert.Equal(4, hammer.Id);
            Assert.Equal("Framing Hammer 22 oz", hammer.Name);
            Assert.Equal(34.95m, hammer.UnitPrice);
        }
    }
}

using System;
using System.Linq;
using Acme.Data;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class DashboardAdaptersTests : SeededDatabase
    {
        [Fact]
        public void Every_order_s_status_total_and_date()
        {
            var orders = new OrderFigures().All();

            Assert.Equal(new[] { "SHIPPED", "CANCELLED", "SHIPPED", "APPROVED", "NEW", "APPROVED", "HOLD" }, orders.Select(o => o.Status).ToArray());
            Assert.Equal(1484.10m, orders[1].Total);
            Assert.Equal(DateTime.Now.Date.AddDays(-6), orders[4].Placed.Date);
        }

        [Fact]
        public void Every_active_customer_with_the_open_balance()
        {
            var customers = new CreditExposure().ActiveCustomers();

            Assert.Equal(7, customers.Count);
            Assert.DoesNotContain(customers, c => c.Name.StartsWith("Zenith"));
            CustomerExposure obrien = customers.Single(c => c.Name == "O'Brien Builders");
            Assert.Equal(1500m, obrien.CreditLimit);
            Assert.Equal(1610.10m, obrien.OpenBalance);   // an approved order and a held one
            Assert.Equal(0m, customers.Single(c => c.Name == "Baker & Sons Hardware").OpenBalance);   // shipped orders do not count
        }

        [Fact]
        public void The_products_below_a_threshold_fewest_first_then_by_SKU()
        {
            Assert.Equal(new[] { "TL-2003", "CL-9002" }, new StockLevels().Below(10).Select(s => s.Sku).ToArray());

            Database.Execute("UPDATE Products SET UnitsInStock = 6 WHERE Sku = 'CL-9001'");
            var items = new StockLevels().Below(10);

            Assert.Equal(new[] { "CL-9001", "TL-2003", "CL-9002" }, items.Select(s => s.Sku).ToArray());
            Assert.Equal(6, items[0].UnitsInStock);
            Assert.Equal("Paint Tray Set (clearance)", items[0].Name);
        }

        [Fact]
        public void A_discontinued_product_is_never_low()
        {
            Assert.DoesNotContain(new StockLevels().Below(1000), s => s.Sku == "TL-1999");
        }

        [Fact]
        public void The_low_stock_threshold_is_10_unless_set()
        {
            IStockSettings settings = new StockSettings();
            Assert.Equal(10, settings.LowStockThreshold);

            Settings.Set("Inventory.LowStockThreshold", "25");
            Assert.Equal(25, settings.LowStockThreshold);
        }
    }
}

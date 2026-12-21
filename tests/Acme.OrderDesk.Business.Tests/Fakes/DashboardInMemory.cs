using System;
using System.Collections.Generic;
using System.Linq;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>
    /// What the dashboard reads, held in lists: the seeded orders and customers as the golden cases
    /// recorded them on 2026-12-20, and the products not discontinued. Records the thresholds asked for.
    /// </summary>
    internal sealed class DashboardInMemory : IOrderFigures, ICreditExposure, IStockLevels, IStockSettings
    {
        public List<OrderFigure> Orders = new List<OrderFigure>
        {
            Figure("SHIPPED", 551.89m, "2026-11-10 23:02:34"),
            Figure("CANCELLED", 1484.10m, "2026-11-20 23:02:34"),
            Figure("SHIPPED", 278.33m, "2026-11-29 23:02:34"),
            Figure("APPROVED", 328.45m, "2026-12-11 23:02:34"),
            Figure("NEW", 280.83m, "2026-12-14 23:02:34"),
            Figure("APPROVED", 511.82m, "2026-12-18 23:02:34"),
            Figure("HOLD", 1281.65m, "2026-12-19 23:02:34"),
        };

        public List<CustomerExposure> Customers = Seeded.Customers()
            .Select(c => new CustomerExposure { Name = c.Name, CreditLimit = c.CreditLimit, OpenBalance = Seeded.OpenBalances()[c.Id] })
            .ToList();

        public List<StockItem> Stock = Seeded.Products()
            .Where(p => p.Id != 12)
            .Select(p => new StockItem { Sku = p.Sku, Name = p.Name, UnitsInStock = p.UnitsInStock })
            .ToList();

        public readonly List<int> ThresholdsAsked = new List<int>();

        public int LowStockThreshold { get; set; } = 10;

        public static OrderFigure Figure(string status, decimal total, string placed)
        {
            return new OrderFigure { Status = status, Total = total, Placed = DateTime.Parse(placed, System.Globalization.CultureInfo.InvariantCulture) };
        }

        public IList<OrderFigure> All()
        {
            return Orders;
        }

        public IList<CustomerExposure> ActiveCustomers()
        {
            return Customers;
        }

        public IList<StockItem> Below(int threshold)
        {
            ThresholdsAsked.Add(threshold);
            return Stock.Where(s => s.UnitsInStock < threshold).OrderBy(s => s.UnitsInStock).ThenBy(s => s.Sku, StringComparer.Ordinal).ToList();
        }
    }
}

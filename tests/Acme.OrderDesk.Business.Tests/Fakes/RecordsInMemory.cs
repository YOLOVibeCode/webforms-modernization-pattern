using System;
using System.Collections.Generic;
using System.Linq;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>
    /// Saved orders and their lines held in lists: the seeded ones as the golden cases recorded them
    /// on 2026-12-20. Records what it was asked, in order.
    /// </summary>
    internal sealed class RecordsInMemory : IOrderRecords
    {
        public readonly List<OrderRecord> Orders = new List<OrderRecord>
        {
            Order(1, "SHIPPED", "2026-11-10 23:02:34", 516.00m, shippedDate: "2026-11-12 23:02:34", approvedBy: "Clerk"),
            Order(2, "CANCELLED", "2026-11-20 23:02:34", 1530.00m),
            Order(4, "APPROVED", "2026-12-11 23:02:34", 313.50m, approvedBy: "Clerk"),
            Order(5, "NEW", "2026-12-14 23:02:34", 249.99m),
            Order(6, "APPROVED", "2026-12-18 23:02:34", 463.20m, approvedBy: "Clerk"),
            Order(7, "HOLD", "2026-12-19 23:02:34", 1281.65m),
        };

        public readonly Dictionary<int, List<OrderLineRecord>> LinesOf = new Dictionary<int, List<OrderLineRecord>>
        {
            {
                6, new List<OrderLineRecord>
                {
                    new OrderLineRecord { Sku = "TL-2001", Name = "Cordless Drill 18V", Quantity = 2, UnitPrice = 129m, DiscountPct = 0m, LineTotal = 258m },
                    new OrderLineRecord { Sku = "SF-3001", Name = "Safety Glasses (12 pack)", Quantity = 12, UnitPrice = 18m, DiscountPct = 5m, LineTotal = 205.20m },
                }
            },
        };

        public readonly List<string> Asked = new List<string>();

        public static OrderRecord Order(int id, string status, string placed, decimal merchandise, string shippedDate = "", string approvedBy = "")
        {
            return new OrderRecord
            {
                Id = id,
                OrderNumber = "SO-2026xx-000" + id,
                Status = status,
                Placed = DateTime.Parse(placed, System.Globalization.CultureInfo.InvariantCulture),
                Merchandise = merchandise,
                ShippedDate = shippedDate,
                ApprovedBy = approvedBy,
                PromoCode = "",
                Notes = "",
            };
        }

        public OrderRecord Find(int orderId)
        {
            Asked.Add("order " + orderId);
            return Orders.SingleOrDefault(o => o.Id == orderId);
        }

        public IList<OrderLineRecord> Lines(int orderId)
        {
            Asked.Add("lines " + orderId);
            List<OrderLineRecord> lines;
            return LinesOf.TryGetValue(orderId, out lines) ? lines : new List<OrderLineRecord>();
        }
    }
}

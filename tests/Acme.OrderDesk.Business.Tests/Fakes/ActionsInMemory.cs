using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>
    /// The seeded orders the golden cases in order-detail.json act on, as the page read them, and what
    /// the actions asked to change, in the journal.
    /// </summary>
    internal sealed class ActionsInMemory : IApprovals, IShipments, ICancellations
    {
        private readonly Journal _journal;

        public readonly Dictionary<int, OrderSnapshot> Orders = new Dictionary<int, OrderSnapshot>
        {
            { 1, Snapshot("SO-202611-0001", "SHIPPED", 516.00m, 551.89m, 1) },
            { 2, Snapshot("SO-202611-0002", "CANCELLED", 1530.00m, 1484.10m, 5) },
            { 4, Snapshot("SO-202612-0004", "APPROVED", 313.50m, 328.45m, 7) },
            { 5, Snapshot("SO-202612-0005", "NEW", 249.99m, 280.83m, 3) },
            { 7, Snapshot("SO-202612-0007", "HOLD", 1281.65m, 1281.65m, 7) },
        };

        public ActionsInMemory(Journal journal)
        {
            _journal = journal;
        }

        public static OrderSnapshot Snapshot(string orderNumber, string status, decimal merchandise, decimal total, int customerId)
        {
            Customer customer = Seeded.Customers().Single(c => c.Id == customerId);
            return new OrderSnapshot
            {
                OrderNumber = orderNumber,
                Status = status,
                Merchandise = merchandise,
                Total = total,
                CustomerName = customer.Name,
                Email = customer.Email,
            };
        }

        public OrderSnapshot Find(int orderId)
        {
            _journal.Add("find " + orderId);
            OrderSnapshot order;
            return Orders.TryGetValue(orderId, out order) ? order : null;
        }

        public void MarkApproved(int orderId, string role)
        {
            _journal.Add("approve " + orderId + " by " + role);
        }

        public void MarkShipped(int orderId, DateTime at)
        {
            _journal.Add("ship " + orderId + " at " + at.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        }

        public void PutStockBack(int orderId)
        {
            _journal.Add("stock back " + orderId);
        }

        public void MarkCancelled(int orderId, decimal fee)
        {
            _journal.Add("cancel " + orderId + " fee " + fee.ToString(CultureInfo.InvariantCulture));
        }
    }
}

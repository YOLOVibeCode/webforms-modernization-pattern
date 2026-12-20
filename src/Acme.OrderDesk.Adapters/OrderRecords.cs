using System;
using System.Collections.Generic;
using System.Data;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>OrderDetail.GetOrder</c> and <c>LoadOrder</c>.</summary>
    public sealed class OrderRecords : IOrderRecords
    {
        public OrderRecord Find(int orderId)
        {
            DataTable orders = Database.Query(
                "SELECT o.*, c.Name AS CustomerName, c.Tier, c.Email FROM Orders o " +
                "INNER JOIN Customers c ON c.Id = o.CustomerId WHERE o.Id = @p0", orderId);
            if (orders.Rows.Count == 0)
                return null;

            DataRow order = orders.Rows[0];
            return new OrderRecord
            {
                Id = order.Int("Id"),
                OrderNumber = order.Str("OrderNumber"),
                CustomerName = order.Str("CustomerName"),
                Tier = order.Str("Tier"),
                Email = order.Str("Email"),
                Placed = order.Date("OrderDate"),
                Status = order.Str("Status"),
                ApprovedBy = order.Str("ApprovedBy"),
                ShipState = order.Str("ShipState"),
                Rush = order.Flag("Rush"),
                PromoCode = order.Str("PromoCode"),
                Notes = order.Str("Notes"),
                Merchandise = order.Dec("Merchandise"),
                Discount = order.Dec("Discount"),
                Shipping = order.Dec("Shipping"),
                Tax = order.Dec("Tax"),
                Total = order.Dec("Total"),
                ShippedDate = order.Str("ShippedDate"),
                CancelFee = order.Dec("CancelFee"),
            };
        }

        public IList<OrderLineRecord> Lines(int orderId)
        {
            DataTable lines = Database.Query(
                "SELECT p.Sku, p.Name, l.Quantity, l.UnitPrice, l.DiscountPct, l.LineTotal FROM OrderLines l " +
                "INNER JOIN Products p ON p.Id = l.ProductId WHERE l.OrderId = @p0 ORDER BY l.Id", orderId);
            var all = new List<OrderLineRecord>();
            foreach (DataRow line in lines.Rows)
            {
                all.Add(new OrderLineRecord
                {
                    Sku = line.Str("Sku"),
                    Name = line.Str("Name"),
                    Quantity = line.Int("Quantity"),
                    UnitPrice = line.Dec("UnitPrice"),
                    DiscountPct = line.Dec("DiscountPct"),
                    LineTotal = line.Dec("LineTotal"),
                });
            }
            return all;
        }
    }
}

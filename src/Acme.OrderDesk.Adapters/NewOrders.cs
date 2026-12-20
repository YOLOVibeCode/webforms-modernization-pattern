using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>
    /// Moved from <c>OrderEntry.btnSubmit_Click</c>, statement for statement. The order date is written
    /// with the culture of the request, as the page wrote it, and the lines' numbers are glued in the
    /// same way; under the site's en-US both give what the rest of the site reads.
    /// </summary>
    public sealed class NewOrders : INewOrders
    {
        public long Save(NewOrder order)
        {
            long orderId = Database.Insert(
                "INSERT INTO Orders (OrderNumber, CustomerId, OrderDate, Status, ShipState, PromoCode, Rush, Merchandise, Discount, Shipping, Tax, Total, Notes) " +
                "VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12)",
                order.OrderNumber, order.CustomerId, order.Placed.ToString("yyyy-MM-dd HH:mm:ss"), order.Status, order.ShipState,
                order.PromoCode, order.Rush ? 1 : 0,
                order.Merchandise, order.Discount, order.Shipping, order.Tax, order.Total, order.Notes);

            foreach (CartLine line in order.Lines)
            {
                Database.Execute(string.Format(
                    "INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice, DiscountPct, LineTotal) VALUES ({0}, {1}, {2}, {3}, {4}, {5})",
                    orderId, line.ProductId, line.Quantity, line.UnitPrice, line.DiscountPct, line.LineTotal));
                Database.Execute("UPDATE Products SET UnitsInStock = UnitsInStock - " + line.Quantity + " WHERE Id = " + line.ProductId);
            }
            return orderId;
        }
    }
}

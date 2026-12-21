using System.Data;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>OrderDetail.GetOrder</c>: the statement every action on the page read its order with.</summary>
    internal static class OrderSnapshots
    {
        public static OrderSnapshot Find(int orderId)
        {
            DataTable orders = Database.Query(
                "SELECT o.*, c.Name AS CustomerName, c.Tier, c.Email FROM Orders o " +
                "INNER JOIN Customers c ON c.Id = o.CustomerId WHERE o.Id = @p0", orderId);
            if (orders.Rows.Count == 0)
                return null;

            DataRow order = orders.Rows[0];
            return new OrderSnapshot
            {
                OrderNumber = order.Str("OrderNumber"),
                Status = order.Str("Status"),
                Merchandise = order.Dec("Merchandise"),
                Total = order.Dec("Total"),
                CustomerName = order.Str("CustomerName"),
                Email = order.Str("Email"),
            };
        }
    }
}

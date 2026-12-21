using System.Collections.Generic;
using System.Data;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>Default.Page_Load</c>. The date is read as the data library reads stored dates, with the invariant culture.</summary>
    public sealed class OrderFigures : IOrderFigures
    {
        public IList<OrderFigure> All()
        {
            DataTable orders = Database.Query("SELECT Status, Total, OrderDate FROM Orders");
            var all = new List<OrderFigure>();
            foreach (DataRow order in orders.Rows)
            {
                all.Add(new OrderFigure
                {
                    Status = order.Str("Status"),
                    Total = order.Dec("Total"),
                    Placed = order.Date("OrderDate"),
                });
            }
            return all;
        }
    }
}

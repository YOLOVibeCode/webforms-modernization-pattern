using System;
using System.Collections.Generic;
using System.Data;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    public sealed class OrderSearch : IOrderSearch
    {
        public IList<OrderRow> Find(string status, string nameContains)
        {
            OrderSearchStatement statement = OrderSearchStatement.For(status, nameContains);
            DataTable orders = Database.Query(statement.Sql, statement.Args);
            var rows = new List<OrderRow>();
            foreach (DataRow order in orders.Rows)
            {
                rows.Add(new OrderRow
                {
                    Id = Convert.ToInt32(order["Id"]),
                    OrderNumber = Convert.ToString(order["OrderNumber"]),
                    OrderDate = Convert.ToString(order["OrderDate"]),
                    Customer = Convert.ToString(order["Customer"]),
                    Status = Convert.ToString(order["Status"]),
                    Total = Convert.ToDecimal(order["Total"]),
                    Notes = Convert.ToString(order["Notes"]),
                });
            }
            return rows;
        }
    }
}

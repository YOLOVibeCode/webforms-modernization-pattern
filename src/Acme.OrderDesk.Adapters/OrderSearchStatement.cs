using System.Collections.Generic;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>
    /// The statement behind both the list and the export. The status and the search text go in as
    /// parameters, so nothing typed into the search can change the statement. Moved from
    /// <c>Orders.LoadOrders</c>, which glued them in.
    /// </summary>
    internal sealed class OrderSearchStatement
    {
        private OrderSearchStatement(string sql, object[] args)
        {
            Sql = sql;
            Args = args;
        }

        public string Sql { get; private set; }

        /// <summary>The values of @p0, @p1 and so on.</summary>
        public object[] Args { get; private set; }

        public static OrderSearchStatement For(string status, string nameContains)
        {
            string sql =
                "SELECT o.Id, o.OrderNumber, o.OrderDate, c.Name AS Customer, o.Status, o.Total, o.Notes " +
                "FROM Orders o INNER JOIN Customers c ON c.Id = o.CustomerId WHERE 1 = 1";
            var args = new List<object>();
            if (status != "")
            {
                sql += " AND o.Status = @p" + args.Count;
                args.Add(status);
            }
            if (nameContains.Trim() != "")
            {
                // % and _ in the text still match any characters, as they did
                sql += " AND c.Name LIKE '%' || @p" + args.Count + " || '%'";
                args.Add(nameContains.Trim());
            }
            sql += " ORDER BY o.OrderDate DESC, o.Id DESC";
            return new OrderSearchStatement(sql, args.ToArray());
        }
    }
}

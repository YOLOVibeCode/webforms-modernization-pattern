namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>Orders.LoadOrders</c>: the statement behind both the list and the export.</summary>
    internal static class OrderSearchStatement
    {
        public static string For(string status, string nameContains)
        {
            string sql =
                "SELECT o.Id, o.OrderNumber, o.OrderDate, c.Name AS Customer, o.Status, o.Total, o.Notes " +
                "FROM Orders o INNER JOIN Customers c ON c.Id = o.CustomerId WHERE 1 = 1";
            if (status != "")
                sql += " AND o.Status = '" + status + "'";
            if (nameContains.Trim() != "")
                sql += " AND c.Name LIKE '%" + nameContains.Trim() + "%'";
            sql += " ORDER BY o.OrderDate DESC, o.Id DESC";
            return sql;
        }
    }
}

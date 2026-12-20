using System.Collections.Generic;
using System.Data;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>Default.Page_Load</c>.</summary>
    public sealed class CreditExposure : ICreditExposure
    {
        public IList<CustomerExposure> ActiveCustomers()
        {
            DataTable credit = Database.Query(
                "SELECT c.Name, c.CreditLimit, IFNULL(SUM(o.Total), 0.0) AS OpenBalance " +
                "FROM Customers c LEFT JOIN Orders o ON o.CustomerId = c.Id AND o.Status IN (" + OpenStatuses.InList + ") " +
                "WHERE c.IsActive = 1 GROUP BY c.Id, c.Name, c.CreditLimit");
            var all = new List<CustomerExposure>();
            foreach (DataRow row in credit.Rows)
            {
                all.Add(new CustomerExposure
                {
                    Name = row.Str("Name"),
                    CreditLimit = row.Dec("CreditLimit"),
                    OpenBalance = row.Dec("OpenBalance"),
                });
            }
            return all;
        }
    }
}

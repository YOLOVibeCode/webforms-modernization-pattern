using System;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>OrderEntry.ddlCustomer_SelectedIndexChanged</c>, which had the same statement as Calculate and Submit.</summary>
    public sealed class OpenBalances : IOpenBalances
    {
        public decimal OpenBalance(int customerId)
        {
            return Convert.ToDecimal(Database.Scalar(
                "SELECT IFNULL(SUM(Total), 0) FROM Orders WHERE CustomerId = " + customerId +
                " AND Status IN (" + OpenStatuses.InList + ")"));
        }
    }
}

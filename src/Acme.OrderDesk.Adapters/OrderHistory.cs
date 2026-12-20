using System;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>OrderEntry.btnSubmit_Click</c>; Calculate has the same statement until its copy of the pricing moves.</summary>
    public sealed class OrderHistory : IOrderHistory
    {
        public int CountNotCancelled(int customerId)
        {
            return Convert.ToInt32(Database.Scalar(
                "SELECT COUNT(*) FROM Orders WHERE CustomerId = " + customerId + " AND Status <> 'CANCELLED'"));
        }
    }
}

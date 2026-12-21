using System;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>
    /// Moved from <c>OrderEntry.btnSubmit_Click</c>. The prefix is made by the business library from
    /// a date, never typed by anyone, and goes into the statement as it did.
    /// </summary>
    public sealed class OrderNumberSource : IOrderNumberSource
    {
        public int HighestSequence(string prefix)
        {
            return Convert.ToInt32(Database.Scalar(
                "SELECT IFNULL(MAX(CAST(SUBSTR(OrderNumber, 11) AS INTEGER)), 0) FROM Orders WHERE OrderNumber LIKE '" + prefix + "%'"));
        }
    }
}

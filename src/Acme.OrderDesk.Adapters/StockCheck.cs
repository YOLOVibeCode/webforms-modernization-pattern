using System;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>OrderEntry.btnSubmit_Click</c>. The id is a number, so it can be written into the statement.</summary>
    public sealed class StockCheck : IStockCheck
    {
        public int UnitsInStock(int productId)
        {
            return Convert.ToInt32(Database.Scalar("SELECT UnitsInStock FROM Products WHERE Id = " + productId));
        }
    }
}

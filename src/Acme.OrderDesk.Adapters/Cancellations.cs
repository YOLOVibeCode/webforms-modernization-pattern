using System.Data;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>
    /// Moved from <c>OrderDetail.btnCancel_Click</c>, statement for statement. The numbers written into
    /// the statements are the database's own and the fee, written in the request's culture as before.
    /// </summary>
    public sealed class Cancellations : ICancellations
    {
        public OrderSnapshot Find(int orderId)
        {
            return OrderSnapshots.Find(orderId);
        }

        public void PutStockBack(int orderId)
        {
            DataTable lines = Database.Query("SELECT ProductId, Quantity FROM OrderLines WHERE OrderId = " + orderId);
            foreach (DataRow line in lines.Rows)
                Database.Execute("UPDATE Products SET UnitsInStock = UnitsInStock + " + line["Quantity"] + " WHERE Id = " + line["ProductId"]);
        }

        public void MarkCancelled(int orderId, decimal fee)
        {
            Database.Execute("UPDATE Orders SET Status = 'CANCELLED', CancelFee = " + fee + " WHERE Id = " + orderId);
        }
    }
}

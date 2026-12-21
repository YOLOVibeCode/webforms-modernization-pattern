using System;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>
    /// Moved from <c>OrderDetail.btnShip_Click</c>. The time is written with the culture of the
    /// request, as the page wrote it.
    /// </summary>
    public sealed class Shipments : IShipments
    {
        public OrderSnapshot Find(int orderId)
        {
            return OrderSnapshots.Find(orderId);
        }

        public void MarkShipped(int orderId, DateTime at)
        {
            Database.Execute("UPDATE Orders SET Status = 'SHIPPED', ShippedDate = '" + at.ToString("yyyy-MM-dd HH:mm:ss") + "' WHERE Id = " + orderId);
        }
    }
}

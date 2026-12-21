using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>The orders as shipping sees them.</summary>
    public interface IShipments
    {
        /// <summary>Null when there is no such order.</summary>
        OrderSnapshot Find(int orderId);

        void MarkShipped(int orderId, DateTime at);
    }
}

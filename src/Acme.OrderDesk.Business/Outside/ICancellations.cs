namespace Acme.OrderDesk.Business
{
    /// <summary>The orders as cancelling sees them.</summary>
    public interface ICancellations
    {
        /// <summary>Null when there is no such order.</summary>
        OrderSnapshot Find(int orderId);

        /// <summary>Puts the units of each of the order's lines back into stock.</summary>
        void PutStockBack(int orderId);

        void MarkCancelled(int orderId, decimal fee);
    }
}

namespace Acme.OrderDesk.Business
{
    /// <summary>DETAIL-1 and DETAIL-2.</summary>
    public interface IOrderDetails
    {
        /// <summary>Null when there is no such order.</summary>
        OrderDetails Find(int orderId);
    }
}

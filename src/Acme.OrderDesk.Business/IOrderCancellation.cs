namespace Acme.OrderDesk.Business
{
    /// <summary>DETAIL-5.</summary>
    public interface IOrderCancellation
    {
        OrderActionResult Cancel(int orderId);
    }
}

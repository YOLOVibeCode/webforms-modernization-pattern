namespace Acme.OrderDesk.Business
{
    /// <summary>DETAIL-3.</summary>
    public interface IOrderApproval
    {
        OrderActionResult Approve(int orderId, string role);
    }
}

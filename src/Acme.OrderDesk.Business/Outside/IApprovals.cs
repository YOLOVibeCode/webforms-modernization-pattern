namespace Acme.OrderDesk.Business
{
    /// <summary>The orders as approving sees them.</summary>
    public interface IApprovals
    {
        /// <summary>Null when there is no such order.</summary>
        OrderSnapshot Find(int orderId);

        void MarkApproved(int orderId, string role);
    }
}

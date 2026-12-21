using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>
    /// Moved from <c>OrderDetail.btnApprove_Click</c>. The role is written into the statement as it
    /// was: it comes from the header's drop-down, so only its own two items can reach it.
    /// </summary>
    public sealed class Approvals : IApprovals
    {
        public OrderSnapshot Find(int orderId)
        {
            return OrderSnapshots.Find(orderId);
        }

        public void MarkApproved(int orderId, string role)
        {
            Database.Execute("UPDATE Orders SET Status = 'APPROVED', ApprovedBy = '" + role + "' WHERE Id = " + orderId);
        }
    }
}

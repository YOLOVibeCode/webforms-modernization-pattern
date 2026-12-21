namespace Acme.OrderDesk.Business
{
    /// <summary>Moved from <c>OrderDetail.btnApprove_Click</c>.</summary>
    public sealed class OrderApproval : IOrderApproval
    {
        private readonly IApprovals _approvals;
        private readonly IActivityLog _activity;

        public OrderApproval(IApprovals approvals, IActivityLog activity)
        {
            _approvals = approvals;
            _activity = activity;
        }

        public OrderActionResult Approve(int orderId, string role)
        {
            OrderSnapshot order = _approvals.Find(orderId);
            if (order == null) return OrderActionResult.NotFound();

            string status = order.Status;
            if (status != "NEW" && status != "HOLD")
                return OrderActionResult.Refused("Only new or held orders can be approved.");
            if (status == "HOLD" && role != "Manager")
                return OrderActionResult.Refused("Only a manager can release a credit hold.");
            if (order.Total > 5000 && role != "Manager")
                return OrderActionResult.Refused("Orders over $5,000.00 need a manager's approval.");

            _approvals.MarkApproved(orderId, role);
            _activity.Info("Order " + order.OrderNumber + " approved");
            return OrderActionResult.Done();
        }
    }
}

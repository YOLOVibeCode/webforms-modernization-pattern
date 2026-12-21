namespace Acme.OrderDesk.Business
{
    /// <summary>Moved from <c>OrderDetail.btnCancel_Click</c>. The writes go one after the other without a transaction, as they did.</summary>
    public sealed class OrderCancellation : IOrderCancellation
    {
        private readonly ICancellations _cancellations;
        private readonly IPercentages _percentages;
        private readonly IMoneyText _money;
        private readonly IActivityLog _activity;

        public OrderCancellation(ICancellations cancellations, IPercentages percentages, IMoneyText money, IActivityLog activity)
        {
            _cancellations = cancellations;
            _percentages = percentages;
            _money = money;
            _activity = activity;
        }

        public OrderActionResult Cancel(int orderId)
        {
            OrderSnapshot order = _cancellations.Find(orderId);
            if (order == null) return OrderActionResult.NotFound();

            string status = order.Status;
            if (status == "SHIPPED")
                return OrderActionResult.Refused("Shipped orders cannot be cancelled. Enter a return instead.");
            if (status == "CANCELLED")
                return OrderActionResult.Refused("This order is already cancelled.");

            // once the warehouse has picked an approved order, cancelling costs 10% of the merchandise, $5.00 at least
            decimal fee = 0;
            if (status == "APPROVED")
            {
                fee = _percentages.PercentOf(order.Merchandise, 10);
                if (fee < 5) fee = 5;
            }

            // put the stock back
            _cancellations.PutStockBack(orderId);

            _cancellations.MarkCancelled(orderId, fee);
            _activity.Info("Order " + order.OrderNumber + " cancelled, fee " + _money.Format(fee));
            return OrderActionResult.Done(fee);
        }
    }
}

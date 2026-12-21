using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>Moved from <c>OrderDetail.btnShip_Click</c>.</summary>
    public sealed class OrderShipment : IOrderShipment
    {
        private readonly IShipments _shipments;
        private readonly IActivityLog _activity;
        private readonly IFailureLog _failures;
        private readonly ICustomerMail _mail;
        private readonly IStampText _stamps;
        private readonly IClock _clock;

        public OrderShipment(IShipments shipments, IActivityLog activity, IFailureLog failures, ICustomerMail mail, IStampText stamps, IClock clock)
        {
            _shipments = shipments;
            _activity = activity;
            _failures = failures;
            _mail = mail;
            _stamps = stamps;
            _clock = clock;
        }

        public OrderActionResult Ship(int orderId)
        {
            OrderSnapshot order = _shipments.Find(orderId);
            if (order == null) return OrderActionResult.NotFound();

            if (order.Status != "APPROVED")
                return OrderActionResult.Refused("Only approved orders can be shipped.");

            DateTime now = _clock.Now;
            _shipments.MarkShipped(orderId, now);
            _activity.Info("Order " + order.OrderNumber + " shipped");

            try
            {
                _mail.Send(order.Email, "Order " + order.OrderNumber + " shipped",
                    "<p>Hello " + order.CustomerName + ",</p><p>Order <b>" + order.OrderNumber + "</b> left our warehouse "
                    + _stamps.Stamp(now) + ".</p><p>Acme Supply Co.</p>");
            }
            catch (Exception ex)
            {
                _failures.Error("Shipping e-mail failed for " + order.OrderNumber, ex);
            }

            return OrderActionResult.Done();
        }
    }
}

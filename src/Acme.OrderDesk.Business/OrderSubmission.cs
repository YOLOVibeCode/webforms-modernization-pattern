using System;
using System.Text;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Moved from <c>OrderEntry.btnSubmit_Click</c>. The writes go one after the other with no
    /// transaction, as they did (see findings.md).
    /// </summary>
    public sealed class OrderSubmission : IOrderSubmission
    {
        private readonly ICustomerLookup _customers;
        private readonly IStockCheck _stock;
        private readonly ISavedOrderPricing _pricing;
        private readonly ICreditCheck _credit;
        private readonly IOrderNumbers _orderNumbers;
        private readonly INewOrders _newOrders;
        private readonly IActivityLog _activity;
        private readonly IFailureLog _failures;
        private readonly ICustomerMail _mail;
        private readonly IMoneyText _money;
        private readonly IStampText _stamps;
        private readonly IShipDates _shipDates;
        private readonly IClock _clock;
        private readonly ISiteCulture _culture;

        public OrderSubmission(
            ICustomerLookup customers,
            IStockCheck stock,
            ISavedOrderPricing pricing,
            ICreditCheck credit,
            IOrderNumbers orderNumbers,
            INewOrders newOrders,
            IActivityLog activity,
            IFailureLog failures,
            ICustomerMail mail,
            IMoneyText money,
            IStampText stamps,
            IShipDates shipDates,
            IClock clock,
            ISiteCulture culture)
        {
            _customers = customers;
            _stock = stock;
            _pricing = pricing;
            _credit = credit;
            _orderNumbers = orderNumbers;
            _newOrders = newOrders;
            _activity = activity;
            _failures = failures;
            _mail = mail;
            _money = money;
            _stamps = stamps;
            _shipDates = shipDates;
            _clock = clock;
            _culture = culture;
        }

        public SubmitResult Submit(OrderDraft draft)
        {
            OrderRequest request = draft.Request;
            string problem = OrderChecks.CustomerAndLines(request);
            if (problem != null)
                return SubmitResult.Refused(problem);
            Cart cart = request.Cart;
            if (draft.Notes.Length > 500)
                return SubmitResult.Refused("Notes are limited to 500 characters.");

            // stock may have moved since the lines were added
            foreach (CartLine line in cart.Lines)
            {
                int inStock = _stock.UnitsInStock(line.ProductId);
                if (line.Quantity > inStock)
                    return SubmitResult.Refused(line.Sku + " is short: only " + inStock + " left. Remove the line and add it again.");
            }

            int customerId = request.CustomerId.Value;
            Customer customer = _customers.Find(customerId);

            // the figures the order is saved with
            OrderPricing pricing = _pricing.Price(request, customer);
            string promo = pricing.PromoCode;
            decimal merchandise = pricing.Merchandise;
            decimal discount = pricing.Discount;
            decimal shipping = pricing.Shipping;
            decimal tax = pricing.Tax;
            decimal total = pricing.Total;

            // credit check: over the limit goes on hold for the credit desk
            CreditDecision credit = _credit.Check(customerId, customer.CreditLimit, total);
            string status = credit.OverLimit ? OrderStatus.Hold : OrderStatus.New;

            // next order number for the month
            DateTime now = _clock.Now;
            string orderNumber = _orderNumbers.Next(now);

            long orderId = _newOrders.Save(new NewOrder
            {
                OrderNumber = orderNumber,
                CustomerId = customerId,
                Placed = now,
                Status = status,
                ShipState = request.ShipState,
                PromoCode = promo == "" ? null : promo,
                Rush = request.Rush,
                Merchandise = merchandise,
                Discount = discount,
                Shipping = shipping,
                Tax = tax,
                Total = total,
                Notes = draft.Notes.Trim(),
                Lines = cart.Lines,
            });

            _activity.Info("Order " + orderNumber + " saved for customer " + customerId + ": " + _money.Format(total) + ", " + status);

            // confirmation e-mail
            try
            {
                DateTime shipDate = _shipDates.Promised(now, request.Rush);

                StringBuilder body = new StringBuilder();
                body.Append("<p>Hello " + customer.Name + ",</p>");
                body.Append("<p>Thank you for order <b>" + orderNumber + "</b>, placed " + _stamps.Stamp(now) + ".</p>");
                body.Append("<table border=\"1\" cellpadding=\"4\"><tr><th>Item</th><th>Qty</th><th>Line total</th></tr>");
                foreach (CartLine line in cart.Lines)
                {
                    body.Append("<tr><td>" + line.Sku + " " + line.Name + "</td><td>" + line.Quantity + "</td><td>"
                        + _money.Format(line.LineTotal) + "</td></tr>");
                }
                body.Append("</table>");
                body.Append("<p>Merchandise " + _money.Format(merchandise) + "<br />Discount " + _money.Format(discount)
                    + "<br />Shipping " + (shipping == 0 ? "FREE" : _money.Format(shipping))
                    + "<br />Tax " + _money.Format(tax) + "<br /><b>Total " + _money.Format(total) + "</b></p>");
                if (status == "HOLD")
                    body.Append("<p>Your order is on credit hold. Our credit desk will call you within one business day.</p>");
                else
                    body.Append("<p>It ships " + shipDate.ToString("dddd, MMMM d", _culture.Culture) + ".</p>");
                body.Append("<p>Acme Supply Co.</p>");

                string subject = "Order " + orderNumber + (status == "HOLD" ? " received - on credit hold" : " received");
                _mail.Send(customer.Email, subject, body.ToString());
            }
            catch (Exception ex)
            {
                _failures.Error("Confirmation e-mail failed for " + orderNumber, ex);
            }

            return SubmitResult.Saved(orderId, orderNumber, total, status);
        }
    }
}

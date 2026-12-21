using System;
using System.Globalization;

namespace Acme.OrderDesk.Business
{
    /// <summary>Moved from <c>OrderDetail.LoadOrder</c>. The words and formats stay in the page.</summary>
    public sealed class OrderDetailsReader : IOrderDetails
    {
        private readonly IOrderRecords _records;
        private readonly IShipDates _shipDates;
        private readonly IClock _clock;

        public OrderDetailsReader(IOrderRecords records, IShipDates shipDates, IClock clock)
        {
            _records = records;
            _shipDates = shipDates;
            _clock = clock;
        }

        public OrderDetails Find(int orderId)
        {
            OrderRecord order = _records.Find(orderId);
            if (order == null)
                return null;

            var details = new OrderDetails { Order = order };
            string status = order.Status;
            if (status == "SHIPPED")
            {
                details.Note = ShippingNote.Shipped;
                details.ShippedDate = StoredDate(order.ShippedDate);
            }
            else if (status == "CANCELLED")
            {
                details.Note = ShippingNote.Cancelled;
            }
            else
            {
                // the date the customer was promised
                DateTime promised = _shipDates.Promised(order.Placed, order.Rush);
                details.Note = ShippingNote.Promised;
                details.Promised = promised;
                details.Late = _clock.Now.Date > promised;
            }

            details.Lines = _records.Lines(orderId);
            return details;
        }

        /// <summary>A date as the database keeps it, read the way the data library reads one.</summary>
        private static DateTime StoredDate(string text)
        {
            return DateTime.Parse(text, CultureInfo.InvariantCulture);
        }
    }
}

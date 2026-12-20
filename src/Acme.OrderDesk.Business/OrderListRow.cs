using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>A row of the order list.</summary>
    public sealed class OrderListRow
    {
        public int Id { get; set; }

        public string OrderNumber { get; set; }

        public DateTime Placed { get; set; }

        public string Customer { get; set; }

        public string Status { get; set; }

        public decimal Total { get; set; }

        public string Notes { get; set; }

        public OrderFlag Flag { get; set; }

        /// <summary>How old the order is, in whole days, when the list was made.</summary>
        public int AgeDays { get; set; }
    }
}

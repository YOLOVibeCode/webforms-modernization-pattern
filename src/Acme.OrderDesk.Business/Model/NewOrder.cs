using System;
using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>An order to save, with its lines.</summary>
    public sealed class NewOrder
    {
        public string OrderNumber { get; set; }

        public int CustomerId { get; set; }

        public DateTime Placed { get; set; }

        public string Status { get; set; }

        public string ShipState { get; set; }

        /// <summary>Null when there is none.</summary>
        public string PromoCode { get; set; }

        public bool Rush { get; set; }

        public decimal Merchandise { get; set; }

        public decimal Discount { get; set; }

        public decimal Shipping { get; set; }

        public decimal Tax { get; set; }

        public decimal Total { get; set; }

        public string Notes { get; set; }

        public IList<CartLine> Lines { get; set; }
    }
}

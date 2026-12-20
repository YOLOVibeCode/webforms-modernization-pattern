using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>An order with its customer's name, tier and e-mail address, as the database keeps it.</summary>
    public sealed class OrderRecord
    {
        public int Id { get; set; }

        public string OrderNumber { get; set; }

        public string CustomerName { get; set; }

        public string Tier { get; set; }

        public string Email { get; set; }

        public DateTime Placed { get; set; }

        public string Status { get; set; }

        /// <summary>Empty when nobody approved the order.</summary>
        public string ApprovedBy { get; set; }

        public string ShipState { get; set; }

        public bool Rush { get; set; }

        /// <summary>Empty when there is none.</summary>
        public string PromoCode { get; set; }

        /// <summary>Empty when there are none.</summary>
        public string Notes { get; set; }

        public decimal Merchandise { get; set; }

        public decimal Discount { get; set; }

        public decimal Shipping { get; set; }

        public decimal Tax { get; set; }

        public decimal Total { get; set; }

        /// <summary>The time the order shipped as the database keeps it, "yyyy-MM-dd HH:mm:ss"; empty until it ships.</summary>
        public string ShippedDate { get; set; }

        public decimal CancelFee { get; set; }
    }
}

using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>What Calculate shows: the figures, the word on the promo code, the ship date and the credit check; or why it cannot quote.</summary>
    public sealed class OrderQuote
    {
        /// <summary>Why the order cannot be quoted; null when it was.</summary>
        public string Error { get; set; }

        public decimal Merchandise { get; set; }

        public decimal Discount { get; set; }

        public decimal Shipping { get; set; }

        public bool TaxExempt { get; set; }

        /// <summary>The ship-to state's tax rate in percent.</summary>
        public decimal Rate { get; set; }

        public decimal Tax { get; set; }

        public decimal Total { get; set; }

        /// <summary>What became of the promo code; empty when none was typed.</summary>
        public string PromoMessage { get; set; }

        public DateTime ShipDate { get; set; }

        public CreditDecision Credit { get; set; }

        public static OrderQuote Refused(string error)
        {
            return new OrderQuote { Error = error };
        }
    }
}

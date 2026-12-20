namespace Acme.OrderDesk.Business
{
    /// <summary>A customer's terms, as the order entry page shows them.</summary>
    public sealed class CustomerSummary
    {
        public string Tier { get; set; }

        public decimal CreditLimit { get; set; }

        public decimal OpenBalance { get; set; }

        public bool TaxExempt { get; set; }

        /// <summary>The customer's home state when an order can ship there; otherwise null.</summary>
        public string ShipState { get; set; }
    }
}

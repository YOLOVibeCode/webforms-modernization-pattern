namespace Acme.OrderDesk.Business
{
    /// <summary>A row of the credit watch.</summary>
    public sealed class CreditWatchRow
    {
        public string Name { get; set; }

        public decimal CreditLimit { get; set; }

        public decimal OpenBalance { get; set; }

        /// <summary>The share of the limit the open balance uses, in percent to 0.1.</summary>
        public decimal Used { get; set; }

        public CreditFlag Flag { get; set; }
    }
}

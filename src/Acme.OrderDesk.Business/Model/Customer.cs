namespace Acme.OrderDesk.Business
{
    /// <summary>A customer as the rules need it.</summary>
    public sealed class Customer
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string Email { get; set; }

        public string Tier { get; set; }

        /// <summary>The home state.</summary>
        public string State { get; set; }

        public bool TaxExempt { get; set; }

        public decimal CreditLimit { get; set; }
    }
}

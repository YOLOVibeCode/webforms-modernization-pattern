namespace Acme.OrderDesk.Business
{
    /// <summary>An active customer's credit limit and open balance.</summary>
    public sealed class CustomerExposure
    {
        public string Name { get; set; }

        public decimal CreditLimit { get; set; }

        public decimal OpenBalance { get; set; }
    }
}

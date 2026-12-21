namespace Acme.OrderDesk.Business
{
    /// <summary>Moved from <c>OrderEntry.ddlCustomer_SelectedIndexChanged</c>.</summary>
    public sealed class CustomerSummaries : ICustomerSummary
    {
        private readonly ICustomerLookup _customers;
        private readonly IOpenBalances _balances;

        public CustomerSummaries(ICustomerLookup customers, IOpenBalances balances)
        {
            _customers = customers;
            _balances = balances;
        }

        public CustomerSummary For(int customerId)
        {
            Customer customer = _customers.Find(customerId);
            return new CustomerSummary
            {
                Tier = customer.Tier,
                CreditLimit = customer.CreditLimit,
                OpenBalance = _balances.OpenBalance(customerId),
                TaxExempt = customer.TaxExempt,
                ShipState = ShipToStates.All.Contains(customer.State) ? customer.State : null,
            };
        }
    }
}

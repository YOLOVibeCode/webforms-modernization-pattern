namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Moved from <c>OrderEntry.btnCalculate_Click</c>, which warns, and <c>btnSubmit_Click</c>, which
    /// saves the order as HOLD. The copies agree.
    /// </summary>
    public sealed class CreditCheck : ICreditCheck
    {
        private readonly IOpenBalances _balances;

        public CreditCheck(IOpenBalances balances)
        {
            _balances = balances;
        }

        public CreditDecision Check(int customerId, decimal creditLimit, decimal orderTotal)
        {
            decimal openBalance = _balances.OpenBalance(customerId);
            return new CreditDecision(openBalance, creditLimit, openBalance + orderTotal > creditLimit);
        }
    }
}

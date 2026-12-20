namespace Acme.OrderDesk.Business
{
    /// <summary>What the credit check found, with the figures the warning names.</summary>
    public sealed class CreditDecision
    {
        public CreditDecision(decimal openBalance, decimal creditLimit, bool overLimit)
        {
            OpenBalance = openBalance;
            CreditLimit = creditLimit;
            OverLimit = overLimit;
        }

        public decimal OpenBalance { get; private set; }

        public decimal CreditLimit { get; private set; }

        /// <summary>The open balance plus the order is over the limit: the order goes on credit hold.</summary>
        public bool OverLimit { get; private set; }
    }
}

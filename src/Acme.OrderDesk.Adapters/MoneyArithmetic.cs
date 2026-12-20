using Acme.Common;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Money arithmetic as <see cref="Money"/> does it.</summary>
    public sealed class MoneyArithmetic : ICurrencyRounding, IPercentages
    {
        public decimal RoundCurrency(decimal amount)
        {
            return Money.RoundCurrency(amount);
        }

        public decimal PercentOf(decimal amount, decimal percent)
        {
            return Money.PercentOf(amount, percent);
        }
    }
}

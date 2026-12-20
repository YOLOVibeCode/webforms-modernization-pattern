using System;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>Rounds money to cents, halves away from zero: what the site's rounding does.</summary>
    internal sealed class HalfAwayFromZero : ICurrencyRounding
    {
        public decimal RoundCurrency(decimal amount)
        {
            return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        }
    }
}

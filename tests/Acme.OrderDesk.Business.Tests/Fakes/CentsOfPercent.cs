using System;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>A percentage of an amount rounded to cents, halves away from zero: what the site's helper does.</summary>
    internal sealed class CentsOfPercent : IPercentages
    {
        public decimal PercentOf(decimal amount, decimal percent)
        {
            return Math.Round(amount * percent / 100m, 2, MidpointRounding.AwayFromZero);
        }
    }
}

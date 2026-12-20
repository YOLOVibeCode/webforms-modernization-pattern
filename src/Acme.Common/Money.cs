using System;

namespace Acme.Common
{
    /// <summary>Currency helpers. Every amount in an Acme application is US dollars.</summary>
    public static class Money
    {
        /// <summary>Rounds to whole cents, halves away from zero, the way accounting wants it.</summary>
        public static decimal RoundCurrency(decimal amount)
        {
            return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>Returns the given percentage of an amount, rounded to whole cents.</summary>
        public static decimal PercentOf(decimal amount, decimal percent)
        {
            return RoundCurrency(amount * percent / 100m);
        }

        /// <summary>Formats an amount for display, for example "$1,234.50".</summary>
        public static string Format(decimal amount)
        {
            return amount.ToString("C");
        }
    }
}

using System;
using Acme.Common;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Money and times written by the site's helpers, <see cref="Money"/> and <see cref="TextUtil"/>.</summary>
    public sealed class SiteText : IMoneyText, IStampText
    {
        public string Format(decimal amount)
        {
            return Money.Format(amount);
        }

        public string Stamp(DateTime value)
        {
            return TextUtil.Stamp(value);
        }
    }
}

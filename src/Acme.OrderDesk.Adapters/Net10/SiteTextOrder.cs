using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>
    /// The order en-US gave text on .NET Framework 4.8 (<see cref="LegacyTextOrder"/>), which
    /// Web.config sets for the whole site. The .NET 10 build answers the same whatever the culture.
    /// </summary>
    public sealed class SiteTextOrder : ITextOrder
    {
        public int Compare(string x, string y)
        {
            return LegacyTextOrder.Compare(x, y);
        }
    }
}

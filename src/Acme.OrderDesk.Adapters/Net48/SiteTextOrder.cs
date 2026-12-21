using System.Globalization;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>The culture of the request compares the text, as the DataView on the page did.</summary>
    public sealed class SiteTextOrder : ITextOrder
    {
        private const CompareOptions Options = CompareOptions.IgnoreCase | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth;

        public int Compare(string x, string y)
        {
            return CultureInfo.CurrentCulture.CompareInfo.Compare(x, y, Options);
        }
    }
}

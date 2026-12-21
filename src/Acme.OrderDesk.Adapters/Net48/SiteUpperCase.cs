using System.Globalization;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>The upper case of the culture of the request.</summary>
    public sealed class SiteUpperCase : IUpperCase
    {
        public string ToUpper(string text)
        {
            return text.ToUpper(CultureInfo.CurrentCulture);
        }
    }
}

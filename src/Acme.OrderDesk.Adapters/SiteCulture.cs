using System.Globalization;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>The culture of the request: Web.config sets en-US for the whole site.</summary>
    public sealed class SiteCulture : ISiteCulture
    {
        public CultureInfo Culture
        {
            get { return CultureInfo.CurrentCulture; }
        }
    }
}

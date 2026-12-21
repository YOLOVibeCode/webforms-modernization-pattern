using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>
    /// The upper case of en-US as .NET Framework 4.8 had it (<see cref="LegacyUpperCase"/>), which
    /// Web.config sets for the whole site. The .NET 10 build answers the same whatever the culture.
    /// </summary>
    public sealed class SiteUpperCase : IUpperCase
    {
        public string ToUpper(string text)
        {
            return LegacyUpperCase.ToUpper(text);
        }
    }
}

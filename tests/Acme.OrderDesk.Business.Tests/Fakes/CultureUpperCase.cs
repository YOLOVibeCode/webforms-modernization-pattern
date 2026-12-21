using System.Globalization;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>Upper case in en-US, the site's culture, as the platform running the test has it.</summary>
    internal sealed class CultureUpperCase : IUpperCase
    {
        private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");

        public string ToUpper(string text)
        {
            return text.ToUpper(EnUs);
        }
    }
}

using System.Globalization;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>A culture set by the test: en-US, the site's, unless the test says otherwise.</summary>
    internal sealed class FixedCulture : ISiteCulture
    {
        public FixedCulture()
            : this("en-US")
        {
        }

        public FixedCulture(string name)
        {
            Culture = CultureInfo.GetCultureInfo(name);
        }

        public CultureInfo Culture { get; private set; }
    }
}

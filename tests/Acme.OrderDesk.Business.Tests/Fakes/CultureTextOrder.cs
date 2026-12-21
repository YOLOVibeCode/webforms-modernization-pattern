using System.Globalization;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>
    /// The text order of a culture set by the test, as the platform running the test has it: what a
    /// DataView over a table with that locale uses on the same platform.
    /// </summary>
    internal sealed class CultureTextOrder : ITextOrder
    {
        private const CompareOptions Options = CompareOptions.IgnoreCase | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth;

        private readonly CompareInfo _compare;

        public CultureTextOrder(string name)
        {
            _compare = CultureInfo.GetCultureInfo(name).CompareInfo;
        }

        public int Compare(string x, string y)
        {
            return _compare.Compare(x, y, Options);
        }
    }
}

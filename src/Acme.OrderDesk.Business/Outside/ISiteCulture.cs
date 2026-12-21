using System.Globalization;

namespace Acme.OrderDesk.Business
{
    /// <summary>The culture the site runs in: how it reads and writes numbers and dates.</summary>
    public interface ISiteCulture
    {
        CultureInfo Culture { get; }
    }
}

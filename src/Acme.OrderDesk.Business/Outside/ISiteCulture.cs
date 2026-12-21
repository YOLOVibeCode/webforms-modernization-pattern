using System.Globalization;

namespace Acme.OrderDesk.Business
{
    /// <summary>The culture the site runs in: how it reads numbers, sorts names and writes dates.</summary>
    public interface ISiteCulture
    {
        CultureInfo Culture { get; }
    }
}

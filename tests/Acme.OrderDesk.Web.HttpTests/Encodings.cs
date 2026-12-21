using System.Runtime.CompilerServices;
using System.Text;

namespace Acme.OrderDesk.Web.HttpTests;

internal static class Encodings
{
    /// <summary>The site writes Windows code pages (the CSV export, perhaps a mail), which .NET 10 knows only through this provider.</summary>
    [ModuleInitializer]
    internal static void Register() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
}

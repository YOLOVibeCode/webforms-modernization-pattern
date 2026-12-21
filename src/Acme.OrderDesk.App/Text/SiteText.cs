using System.Globalization;
using Acme.Common;
using Acme.OrderDesk.ViewModels;

namespace Acme.OrderDesk.App.Text;

/// <summary>
/// Numbers as the Web Forms pages wrote them, in the current culture, which the host sets to the
/// site's (en-US as .NET Framework writes it). A whole number or a decimal joined to a string, or
/// bound to a grid with no format, was written with ToString(); a double, through LegacyFormat,
/// since .NET 10 writes some doubles otherwise.
/// </summary>
internal sealed class SiteNumbers : INumberText
{
    public string Number(int value) => value.ToString(CultureInfo.CurrentCulture);

    public string Number(decimal value) => value.ToString(CultureInfo.CurrentCulture);

    public string Number(double value) => LegacyFormat.Number(value);

    public string OneDecimal(decimal value) => value.ToString("0.0", CultureInfo.CurrentCulture);
}

/// <summary>A ship date, "dddd, MMMM d", as OrderEntry and OrderDetail wrote it.</summary>
internal sealed class SiteDays : IDayText
{
    public string Day(DateTime value) => value.ToString("dddd, MMMM d", CultureInfo.CurrentCulture);
}

/// <summary>A weight as the shared library writes it.</summary>
internal sealed class SiteWeights : IWeightText
{
    public string Pounds(double weight) => Units.FormatWeight(weight);
}

/// <summary>The first line of the notes, cut, as the shared library's helpers do it for the order list.</summary>
internal sealed class SiteNotes : INoteText
{
    public string FirstLine(string notes, int max) => TextUtil.Truncate(TextUtil.FirstLine(notes), max);
}

/// <summary>This application's version, major and minor, as Site.Master read its own.</summary>
internal sealed class AppVersion : IAppVersion
{
    public string Version { get; } = typeof(AppVersion).Assembly.GetName().Version!.ToString(2);
}

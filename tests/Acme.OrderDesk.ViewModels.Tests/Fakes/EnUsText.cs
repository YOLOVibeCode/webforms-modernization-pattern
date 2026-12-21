using System.Globalization;
using Acme.OrderDesk.ViewModels;

namespace Acme.OrderDesk.ViewModels.Tests.Fakes;

/// <summary>
/// Every text the view models ask for, written the way the legacy site wrote it in en-US, with
/// the formats spelled out so the tests do not depend on the machine's culture. The app's own
/// implementations, over the shared libraries, are checked by the golden journeys.
/// </summary>
internal sealed class EnUsText : IMoneyText, IStampText, INumberText, IDayText, IWeightText, INoteText
{
    private static readonly NumberFormatInfo Dollars = new()
    {
        CurrencySymbol = "$",
        CurrencyDecimalDigits = 2,
        CurrencyDecimalSeparator = ".",
        CurrencyGroupSeparator = ",",
        CurrencyGroupSizes = [3],
        CurrencyPositivePattern = 0,    // $n
        CurrencyNegativePattern = 0,    // ($n), as .NET Framework writes en-US
    };

    public string Format(decimal amount) => amount.ToString("C", Dollars);

    public string Stamp(DateTime value) => value.ToString("M/d/yyyy h:mm tt", CultureInfo.InvariantCulture);

    public string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    public string Number(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    // .NET Framework writes minus zero as "0".
    public string Number(double value) => (value == 0 ? 0d : value).ToString(CultureInfo.InvariantCulture);

    public string OneDecimal(decimal value) => value.ToString("0.0", CultureInfo.InvariantCulture);

    public string Day(DateTime value) => value.ToString("dddd, MMMM d", CultureInfo.InvariantCulture);

    public string Pounds(double weight) => weight.ToString(CultureInfo.InvariantCulture) + " lb";

    public string FirstLine(string notes, int max)
    {
        string line = notes.Split('\n')[0].Trim();
        return line.Length <= max ? line : line[..(max - 3)] + "...";
    }
}

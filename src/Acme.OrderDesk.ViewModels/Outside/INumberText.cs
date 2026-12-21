namespace Acme.OrderDesk.ViewModels;

/// <summary>Numbers as the pages wrote them with no format, in the site's culture.</summary>
public interface INumberText
{
    /// <summary>A whole number: a count, a quantity, units in stock.</summary>
    string Number(int value);

    /// <summary>A decimal as <c>value.ToString()</c> writes it: a tax rate, a quantity break.</summary>
    string Number(decimal value);

    /// <summary>A double as .NET Framework wrote it: the dashboard's trend.</summary>
    string Number(double value);

    /// <summary>A decimal with one decimal place ("0.0"): the share of a credit limit used.</summary>
    string OneDecimal(decimal value);
}

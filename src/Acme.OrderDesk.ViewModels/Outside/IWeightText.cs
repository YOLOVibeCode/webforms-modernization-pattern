namespace Acme.OrderDesk.ViewModels;

/// <summary>A shipping weight as the site writes it: "12.5 lb".</summary>
public interface IWeightText
{
    string Pounds(double weight);
}

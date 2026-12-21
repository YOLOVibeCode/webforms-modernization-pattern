namespace Acme.OrderDesk.ViewModels;

/// <summary>A ship date as the pages write it ("dddd, MMMM d"): "Monday, December 21".</summary>
public interface IDayText
{
    string Day(DateTime value);
}

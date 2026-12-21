namespace Acme.OrderDesk.ViewModels;

/// <summary>
/// The order being entered. The Web Forms site kept it in Session["Cart"]. The app keeps one for
/// each user's connection.
/// </summary>
public interface IOrderEntryCart
{
    Cart Cart { get; set; }
}

public sealed class OrderEntryCart : IOrderEntryCart
{
    public Cart Cart { get; set; } = new();
}

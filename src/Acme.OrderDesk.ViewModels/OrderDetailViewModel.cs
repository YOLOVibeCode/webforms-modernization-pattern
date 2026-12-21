namespace Acme.OrderDesk.ViewModels;

/// <summary>
/// OrderDetail.aspx: one order, its lines and totals, and the three things the desk does to it:
/// approve it, mark it shipped, cancel it.
/// </summary>
public sealed partial class OrderDetailViewModel(
    IOrderDetails details,
    IOrderApproval approval,
    IOrderShipment shipment,
    IOrderCancellation cancellation,
    IActingRole role,
    IMoneyText money,
    IStampText stamps,
    IDayText days,
    INumberText numbers) : ObservableObject
{
    private int orderId;

    /// <summary>False when there is no such order: the page then shows only <see cref="Action"/>.</summary>
    [ObservableProperty]
    public partial bool Found { get; private set; }

    /// <summary>What the last action did, or why it was refused. Every action clears it first, as each postback cleared the label.</summary>
    [ObservableProperty]
    public partial string Action { get; private set; } = "";

    [ObservableProperty]
    public partial string OrderNumber { get; private set; } = "";

    [ObservableProperty]
    public partial string Customer { get; private set; } = "";

    [ObservableProperty]
    public partial string Placed { get; private set; } = "";

    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    [ObservableProperty]
    public partial string ShipTo { get; private set; } = "";

    [ObservableProperty]
    public partial string ShipDate { get; private set; } = "";

    [ObservableProperty]
    public partial string Promo { get; private set; } = "";

    /// <summary>The notes, a line each, split where they were: a line keeps a carriage return that ended it.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> NoteLines { get; private set; } = [];

    [ObservableProperty]
    public partial string Merchandise { get; private set; } = "";

    [ObservableProperty]
    public partial string Discount { get; private set; } = "";

    [ObservableProperty]
    public partial string Shipping { get; private set; } = "";

    [ObservableProperty]
    public partial string Tax { get; private set; } = "";

    [ObservableProperty]
    public partial string Total { get; private set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<OrderDetailLine> Lines { get; private set; } = [];

    /// <summary>Shows the order the address names. Anything but a number names no order; markup is refused.</summary>
    public void Load(string? id)
    {
        Posted.Text(id, "order id");
        orderId = int.TryParse(id, out int number) ? number : 0;
        Show();
    }

    [RelayCommand]
    private void Approve() => Act(approval.Approve(orderId, role.Role), _ => "Order approved.");

    [RelayCommand]
    private void Ship() => Act(shipment.Ship(orderId), _ => "Order marked as shipped.");

    [RelayCommand]
    private void Cancel() => Act(cancellation.Cancel(orderId), result => result.Fee > 0
        ? "Order cancelled. A restocking fee of " + money.Format(result.Fee) + " applies."
        : "Order cancelled.");

    // A refused action leaves the order as it was shown; a done one shows it again.
    private void Act(OrderActionResult result, Func<OrderActionResult, string> done)
    {
        Action = "";
        if (!result.Found) return;
        if (result.Error != null)
        {
            Action = result.Error;
            return;
        }

        Action = done(result);
        Show();
    }

    private void Show()
    {
        OrderDetails? found = details.Find(orderId);
        if (found == null)
        {
            Found = false;
            Action = "Order not found.";
            return;
        }

        OrderRecord order = found.Order;
        Found = true;
        OrderNumber = order.OrderNumber;
        Customer = order.CustomerName + " (" + order.Tier + ")";
        Placed = stamps.Stamp(order.Placed);
        Status = order.Status + (order.ApprovedBy == "" ? "" : " (approved by " + order.ApprovedBy + ")");
        ShipTo = order.ShipState + (order.Rush ? " - RUSH" : "");
        Promo = order.PromoCode == "" ? "none" : order.PromoCode;
        NoteLines = order.Notes.Split('\n');

        Merchandise = money.Format(order.Merchandise);
        Discount = money.Format(order.Discount);
        Shipping = order.Shipping == 0 ? "FREE" : money.Format(order.Shipping);
        Tax = money.Format(order.Tax);
        Total = money.Format(order.Total);

        ShipDate = found.Note switch
        {
            ShippingNote.Shipped => "Shipped " + stamps.Stamp(found.ShippedDate),
            ShippingNote.Cancelled => "Cancelled" + (order.CancelFee > 0 ? ", restocking fee " + money.Format(order.CancelFee) : ""),
            _ => "Promised " + days.Day(found.Promised) + (found.Late ? " - LATE" : ""),
        };

        Lines = found.Lines.Select(line => new OrderDetailLine(
            line.Sku,
            line.Name,
            numbers.Number(line.Quantity),
            money.Format(line.UnitPrice),
            numbers.Number(line.DiscountPct),
            money.Format(line.LineTotal))).ToList();
    }
}

/// <summary>One line of an order, as the page shows it.</summary>
public sealed record OrderDetailLine(string Sku, string Name, string Quantity, string UnitPrice, string DiscountPct, string LineTotal);

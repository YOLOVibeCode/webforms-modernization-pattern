namespace Acme.OrderDesk.ViewModels.Tests.Fakes;

/// <summary>
/// Order 5 as the business library answered for the golden case "Each seeded order", the actions
/// on it, and what they were asked.
/// </summary>
internal sealed class OrderDetailFakes : IOrderDetails, IOrderApproval, IOrderShipment, IOrderCancellation
{
    public OrderDetails? Details { get; set; } = new()
    {
        Order = new OrderRecord
        {
            Id = 5,
            OrderNumber = "SO-202612-0005",
            CustomerName = "Oak-Ridge Tools",
            Tier = "BRONZE",
            Placed = new DateTime(2026, 12, 14, 23, 2, 0),
            Status = "NEW",
            ApprovedBy = "",
            ShipState = "NY",
            Rush = false,
            PromoCode = "",
            Notes = "Leave at loading dock B.\r\nCall Dana before delivery.",
            Merchandise = 249.99m,
            Discount = 0.00m,
            Shipping = 7.95m,
            Tax = 22.89m,
            Total = 280.83m,
            CancelFee = 0m,
        },
        Lines = [new OrderLineRecord { Sku = "TL-2003", Name = "Laser Level", Quantity = 1, UnitPrice = 249.99m, DiscountPct = 0m, LineTotal = 249.99m }],
        Note = ShippingNote.Promised,
        Promised = new DateTime(2026, 12, 21),
        Late = false,
    };

    /// <summary>What the next approval, shipment or cancellation answers.</summary>
    public OrderActionResult Result { get; set; } = OrderActionResult.Done();

    public List<int> Finds { get; } = [];

    public List<(int OrderId, string Role)> Approvals { get; } = [];

    public List<int> Shipments { get; } = [];

    public List<int> Cancellations { get; } = [];

    public OrderRecord Order => Details!.Order;

    public OrderDetails Find(int orderId)
    {
        Finds.Add(orderId);
        return Details!;
    }

    public OrderActionResult Approve(int orderId, string role)
    {
        Approvals.Add((orderId, role));
        return Result;
    }

    public OrderActionResult Ship(int orderId)
    {
        Shipments.Add(orderId);
        return Result;
    }

    public OrderActionResult Cancel(int orderId)
    {
        Cancellations.Add(orderId);
        return Result;
    }
}

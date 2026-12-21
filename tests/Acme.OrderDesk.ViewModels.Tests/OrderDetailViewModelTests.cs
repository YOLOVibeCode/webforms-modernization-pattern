using Acme.OrderDesk.ViewModels.Tests.Fakes;

namespace Acme.OrderDesk.ViewModels.Tests;

/// <summary>OrderDetail.aspx. The expected text is what the page showed in tests/golden/order-detail.json.</summary>
public class OrderDetailViewModelTests
{
    private readonly OrderDetailFakes _business = new();
    private readonly ActingRole _role = new();

    private OrderDetailViewModel Detail()
    {
        var text = new EnUsText();
        return new OrderDetailViewModel(_business, _business, _business, _business, _role, text, text, text, text);
    }

    private OrderDetailViewModel Loaded(string? id = "5")
    {
        OrderDetailViewModel detail = Detail();
        detail.Load(id);
        return detail;
    }

    [Fact]
    public void An_order()
    {
        OrderDetailViewModel detail = Loaded();

        Assert.Equal([5], _business.Finds);
        Assert.True(detail.Found);
        Assert.Equal("", detail.Action);
        Assert.Equal("SO-202612-0005", detail.OrderNumber);
        Assert.Equal("Oak-Ridge Tools (BRONZE)", detail.Customer);
        Assert.Equal("12/14/2026 11:02 PM", detail.Placed);
        Assert.Equal("NEW", detail.Status);
        Assert.Equal("NY", detail.ShipTo);
        Assert.Equal("Promised Monday, December 21", detail.ShipDate);
        Assert.Equal("none", detail.Promo);
        Assert.Equal(["Leave at loading dock B.\r", "Call Dana before delivery."], detail.NoteLines);
        Assert.Equal("$249.99", detail.Merchandise);
        Assert.Equal("$0.00", detail.Discount);
        Assert.Equal("$7.95", detail.Shipping);
        Assert.Equal("$22.89", detail.Tax);
        Assert.Equal("$280.83", detail.Total);
        Assert.Equal([new OrderDetailLine("TL-2003", "Laser Level", "1", "$249.99", "0", "$249.99")], detail.Lines);
    }

    [Theory]
    [InlineData("999", 999)]
    [InlineData("abc", 0)]
    [InlineData(null, 0)]
    public void An_order_that_is_not_there(string? id, int asked)
    {
        _business.Details = null;

        OrderDetailViewModel detail = Loaded(id);

        Assert.Equal([asked], _business.Finds);
        Assert.False(detail.Found);
        Assert.Equal("Order not found.", detail.Action);
        Assert.Equal("", detail.OrderNumber);
    }

    [Fact]
    public void A_rush_order_with_a_promo_code_approved_by_a_manager_with_free_shipping()
    {
        _business.Order.Rush = true;
        _business.Order.PromoCode = "SPRING10";
        _business.Order.Status = "APPROVED";
        _business.Order.ApprovedBy = "Manager";
        _business.Order.Shipping = 0m;

        OrderDetailViewModel detail = Loaded();

        Assert.Equal("NY - RUSH", detail.ShipTo);
        Assert.Equal("SPRING10", detail.Promo);
        Assert.Equal("APPROVED (approved by Manager)", detail.Status);
        Assert.Equal("FREE", detail.Shipping);
    }

    [Fact]
    public void An_order_without_notes_shows_one_empty_line()
    {
        _business.Order.Notes = "";

        Assert.Equal([""], Loaded().NoteLines);
    }

    [Fact]
    public void A_late_order()
    {
        _business.Details!.Late = true;

        Assert.Equal("Promised Monday, December 21 - LATE", Loaded().ShipDate);
    }

    [Fact]
    public void A_shipped_order()
    {
        _business.Details!.Note = ShippingNote.Shipped;
        _business.Details.ShippedDate = new DateTime(2026, 12, 15, 9, 30, 0);

        Assert.Equal("Shipped 12/15/2026 9:30 AM", Loaded().ShipDate);
    }

    [Theory]
    [InlineData(31.35, "Cancelled, restocking fee $31.35")]
    [InlineData(0, "Cancelled")]
    public void A_cancelled_order(decimal fee, string expected)
    {
        _business.Details!.Note = ShippingNote.Cancelled;
        _business.Order.CancelFee = fee;

        Assert.Equal(expected, Loaded().ShipDate);
    }

    [Fact]
    public void Approving_asks_as_the_role_of_the_connection_and_shows_the_order_again()
    {
        _role.Role = "Manager";
        OrderDetailViewModel detail = Loaded("7");
        _business.Order.Status = "APPROVED";
        _business.Order.ApprovedBy = "Manager";

        detail.ApproveCommand.Execute(null);

        Assert.Equal([(7, "Manager")], _business.Approvals);
        Assert.Equal("Order approved.", detail.Action);
        Assert.Equal([7, 7], _business.Finds);
        Assert.Equal("APPROVED (approved by Manager)", detail.Status);
    }

    [Fact]
    public void A_refused_action_says_why_and_leaves_the_order_as_it_was()
    {
        OrderDetailViewModel detail = Loaded("7");
        _business.Order.Status = "APPROVED";
        _business.Result = OrderActionResult.Refused("Only a manager can release a credit hold.");

        detail.ApproveCommand.Execute(null);

        Assert.Equal([(7, "Clerk")], _business.Approvals);
        Assert.Equal("Only a manager can release a credit hold.", detail.Action);
        Assert.Equal([7], _business.Finds);
        Assert.Equal("NEW", detail.Status);
    }

    [Fact]
    public void An_action_on_an_order_that_is_not_there_changes_nothing()
    {
        OrderDetailViewModel detail = Loaded();
        _business.Result = OrderActionResult.Refused("Order is not new.");
        detail.ShipCommand.Execute(null);
        _business.Result = OrderActionResult.NotFound();

        detail.CancelCommand.Execute(null);

        Assert.Equal("", detail.Action);
        Assert.Equal([5], _business.Finds);
    }

    [Fact]
    public void Shipping()
    {
        OrderDetailViewModel detail = Loaded("4");

        detail.ShipCommand.Execute(null);

        Assert.Equal([4], _business.Shipments);
        Assert.Equal("Order marked as shipped.", detail.Action);
        Assert.Equal([4, 4], _business.Finds);
    }

    [Theory]
    [InlineData(31.35, "Order cancelled. A restocking fee of $31.35 applies.")]
    [InlineData(0, "Order cancelled.")]
    public void Cancelling(decimal fee, string expected)
    {
        OrderDetailViewModel detail = Loaded("4");
        _business.Result = OrderActionResult.Done(fee);

        detail.CancelCommand.Execute(null);

        Assert.Equal([4], _business.Cancellations);
        Assert.Equal(expected, detail.Action);
        Assert.Equal([4, 4], _business.Finds);
    }

    [Fact]
    public void An_address_with_markup_is_refused()
    {
        OrderDetailViewModel detail = Detail();

        Assert.Throws<RefusedValueException>(() => detail.Load("<script>"));

        Assert.Empty(_business.Finds);
    }
}

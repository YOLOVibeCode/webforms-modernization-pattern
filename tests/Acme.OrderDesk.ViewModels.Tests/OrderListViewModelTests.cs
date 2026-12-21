using Acme.OrderDesk.ViewModels.Tests.Fakes;

namespace Acme.OrderDesk.ViewModels.Tests;

/// <summary>Orders.aspx. The expected text is what the page showed in tests/golden/order-list.json.</summary>
public class OrderListViewModelTests
{
    private readonly OrderListFakes _business = new();

    private OrderListViewModel List() => new(_business, new EnUsText(), new EnUsText(), new EnUsText(), new EnUsText(), _business);

    private OrderListViewModel Loaded()
    {
        OrderListViewModel list = List();
        list.Load();
        return list;
    }

    [Fact]
    public void Every_order()
    {
        OrderListViewModel list = Loaded();

        Assert.Equal(("", ""), _business.Searches.Single());
        Assert.Equal("", list.Error);
        Assert.Equal("7 order(s), $2,402.75 not yet shipped", list.Count);
        Assert.Equal(
            [
                new OrderListLine("OrderDetail.aspx?id=7", "SO-202612-0007", "12/19/2026 11:02 PM", "O'Brien Builders", "HOLD", "$1,281.65", "CREDIT HOLD", "Second order this month. Check with c...", "row-hold"),
                new OrderListLine("OrderDetail.aspx?id=6", "SO-202612-0006", "12/18/2026 11:02 PM", "Caf\u00e9 Royale Supply", "APPROVED", "$511.82", "", "", ""),
                new OrderListLine("OrderDetail.aspx?id=5", "SO-202612-0005", "12/14/2026 11:02 PM", "Oak-Ridge Tools", "NEW", "$280.83", "STALE 6 days", "Leave at loading dock B.", "row-stale"),
                new OrderListLine("OrderDetail.aspx?id=4", "SO-202612-0004", "12/11/2026 11:02 PM", "O'Brien Builders", "APPROVED", "$328.45", "LATE TO SHIP", "", "row-stale"),
                new OrderListLine("OrderDetail.aspx?id=3", "SO-202611-0003", "11/29/2026 11:02 PM", "Baker & Sons Hardware", "SHIPPED", "$278.33", "", "", ""),
                new OrderListLine("OrderDetail.aspx?id=2", "SO-202611-0002", "11/20/2026 11:02 PM", "St. Mary's School District", "CANCELLED", "$1,484.10", "", "Cancelled by the district: budget fre...", "row-cancelled"),
                new OrderListLine("OrderDetail.aspx?id=1", "SO-202611-0001", "11/10/2026 11:02 PM", "Baker & Sons Hardware", "SHIPPED", "$551.89", "", "", ""),
            ],
            list.Rows);
    }

    [Fact]
    public void Find_searches_with_the_status_and_the_text_chosen()
    {
        OrderListViewModel list = Loaded();
        list.Status = "APPROVED";
        list.Search = "Brien";

        list.FindCommand.Execute(null);

        Assert.Equal(("APPROVED", "Brien"), _business.Searches[^1]);
    }

    [Fact]
    public void Nothing_found()
    {
        _business.Rows.Clear();
        _business.NotYetShipped = 0;

        OrderListViewModel list = Loaded();

        Assert.Empty(list.Rows);
        Assert.Equal("0 order(s), $0.00 not yet shipped", list.Count);
    }

    // No golden case fails a search any more: Phase 2 made the search text a parameter.
    [Fact]
    public void A_search_that_fails()
    {
        _business.Error = "SQL logic error";

        OrderListViewModel list = Loaded();

        Assert.Equal("Search failed: SQL logic error", list.Error);
        Assert.Empty(list.Rows);
        Assert.Equal("", list.Count);
    }

    [Fact]
    public void The_next_search_clears_the_failure()
    {
        _business.Error = "SQL logic error";
        OrderListViewModel list = Loaded();
        _business.Error = null;

        list.FindCommand.Execute(null);

        Assert.Equal("", list.Error);
        Assert.Equal(7, list.Rows.Count);
    }

    [Fact]
    public async Task Export_sends_what_the_search_finds_as_a_CSV_file()
    {
        OrderListViewModel list = Loaded();
        list.Status = "NEW";
        list.Search = "Oak";

        await list.ExportCommand.ExecuteAsync(null);

        Assert.Equal(("NEW", "Oak"), _business.Searches[^1]);
        (string fileName, string contentType, byte[] content) = Assert.Single(_business.Sent);
        Assert.Equal("orders.csv", fileName);
        Assert.Equal("text/csv", contentType);
        Assert.Same(_business.Csv, content);
        Assert.Equal("", list.Error);
    }

    [Fact]
    public async Task An_export_that_fails_sends_nothing_and_leaves_the_list_as_it_was()
    {
        OrderListViewModel list = Loaded();
        _business.Error = "SQL logic error";

        await list.ExportCommand.ExecuteAsync(null);

        Assert.Empty(_business.Sent);
        Assert.Equal("Search failed: SQL logic error", list.Error);
        Assert.Equal(7, list.Rows.Count);
        Assert.Equal("7 order(s), $2,402.75 not yet shipped", list.Count);
    }

    [Fact]
    public void The_statuses_offered()
    {
        Assert.Equal(
            [new Choice("", "(any)"), new Choice("NEW", "NEW"), new Choice("HOLD", "HOLD"), new Choice("APPROVED", "APPROVED"), new Choice("SHIPPED", "SHIPPED"), new Choice("CANCELLED", "CANCELLED")],
            List().Statuses);
    }

    [Fact]
    public void A_status_the_list_did_not_offer_is_refused()
    {
        OrderListViewModel list = Loaded();

        Assert.Throws<RefusedValueException>(() => list.Status = "LOST");

        Assert.Equal("", list.Status);
    }

    [Fact]
    public async Task Search_text_that_looks_like_markup_is_refused_before_anything_is_searched()
    {
        OrderListViewModel list = Loaded();
        list.Search = "<b>Oak</b>";

        Assert.Throws<RefusedValueException>(() => list.FindCommand.Execute(null));
        await Assert.ThrowsAsync<RefusedValueException>(() => list.ExportCommand.ExecuteAsync(null));

        Assert.Single(_business.Searches);
        Assert.Empty(_business.Sent);
    }
}

namespace Acme.OrderDesk.ViewModels;

/// <summary>
/// Orders.aspx: the orders that match a status and part of a customer's name, with the flags the
/// desk works from every morning, and the same orders as a CSV file.
/// </summary>
public sealed partial class OrderListViewModel(
    IOrderList orders,
    IMoneyText money,
    IStampText stamps,
    INumberText numbers,
    INoteText notes,
    IFileDownload download) : ObservableObject
{
    /// <summary>The statuses to choose from.</summary>
    public IReadOnlyList<Choice> Statuses { get; } =
    [
        new("", "(any)"), new("NEW", "NEW"), new("HOLD", "HOLD"), new("APPROVED", "APPROVED"), new("SHIPPED", "SHIPPED"), new("CANCELLED", "CANCELLED"),
    ];

    /// <summary>The status to find, or "" for any. A status the list did not offer is refused.</summary>
    [ObservableProperty]
    public partial string Status { get; set; } = "";

    /// <summary>Part of the customer's name to find, or "" for any.</summary>
    [ObservableProperty]
    public partial string Search { get; set; } = "";

    /// <summary>Why the last search or export failed. Every search or export clears it first, as each postback cleared the label.</summary>
    [ObservableProperty]
    public partial string Error { get; private set; } = "";

    /// <summary>How many orders were found and what is not yet shipped among them; "" when the search failed.</summary>
    [ObservableProperty]
    public partial string Count { get; private set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<OrderListLine> Rows { get; private set; } = [];

    /// <summary>What the page showed when it was opened: every order.</summary>
    public void Load() => Bind();

    [RelayCommand]
    private void Find()
    {
        Posted.Text(Search, "search text");
        Error = "";
        Bind();
    }

    /// <summary>Sends the orders the search finds as orders.csv. When it fails, the list stays as it was.</summary>
    [RelayCommand]
    private async Task Export()
    {
        Posted.Text(Search, "search text");
        Error = "";
        CsvResult csv = orders.Export(Status, Search);
        if (csv.Error != null)
        {
            Error = "Search failed: " + csv.Error;
            return;
        }
        await download.Send("orders.csv", "text/csv", csv.Bytes);
    }

    partial void OnStatusChanging(string value) => Posted.Offered(value, Statuses.Select(status => status.Value), "status");

    private void Bind()
    {
        OrderListResult result = orders.Find(Status, Search);
        if (result.Error != null)
            Error = "Search failed: " + result.Error;

        Rows = result.Rows?.Select(Line).ToList() ?? [];
        Count = result.Rows == null
            ? ""
            : numbers.Number(result.Rows.Count) + " order(s), " + money.Format(result.NotYetShipped) + " not yet shipped";
    }

    private OrderListLine Line(OrderListRow row)
    {
        (string flag, string rowClass) = row.Flag switch
        {
            OrderFlag.CreditHold => ("CREDIT HOLD", "row-hold"),
            OrderFlag.Stale => ("STALE " + numbers.Number(row.AgeDays) + " days", "row-stale"),
            OrderFlag.LateToShip => ("LATE TO SHIP", "row-stale"),
            OrderFlag.Cancelled => ("", "row-cancelled"),
            _ => ("", ""),
        };
        return new OrderListLine(
            "OrderDetail.aspx?id=" + row.Id,
            row.OrderNumber,
            stamps.Stamp(row.Placed),
            row.Customer,
            row.Status,
            money.Format(row.Total),
            flag,
            notes.FirstLine(row.Notes, 40),
            rowClass);
    }
}

/// <summary>One order in the list, as the page shows it. <see cref="RowClass"/> colours the row.</summary>
public sealed record OrderListLine(
    string Link,
    string OrderNumber,
    string Placed,
    string Customer,
    string Status,
    string Total,
    string Flag,
    string Notes,
    string RowClass);

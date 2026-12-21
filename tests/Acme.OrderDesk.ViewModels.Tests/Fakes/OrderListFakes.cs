using Acme.OrderDesk.ViewModels;

namespace Acme.OrderDesk.ViewModels.Tests.Fakes;

/// <summary>What the business library answered for the golden case "Every order", and what it was asked.</summary>
internal sealed class OrderListFakes : IOrderList, IFileDownload
{
    public List<OrderListRow> Rows { get; } =
    [
        Row(7, "SO-202612-0007", "2026-12-19 23:02", "O'Brien Builders", "HOLD", 1281.65m, "Second order this month. Check with credit.", OrderFlag.CreditHold),
        Row(6, "SO-202612-0006", "2026-12-18 23:02", "Caf\u00e9 Royale Supply", "APPROVED", 511.82m, "", OrderFlag.None),
        Row(5, "SO-202612-0005", "2026-12-14 23:02", "Oak-Ridge Tools", "NEW", 280.83m, "Leave at loading dock B.\r\nCall Dana before delivery.", OrderFlag.Stale, ageDays: 6),
        Row(4, "SO-202612-0004", "2026-12-11 23:02", "O'Brien Builders", "APPROVED", 328.45m, "", OrderFlag.LateToShip),
        Row(3, "SO-202611-0003", "2026-11-29 23:02", "Baker & Sons Hardware", "SHIPPED", 278.33m, "", OrderFlag.None),
        Row(2, "SO-202611-0002", "2026-11-20 23:02", "St. Mary's School District", "CANCELLED", 1484.10m, "Cancelled by the district: budget freeze.", OrderFlag.Cancelled),
        Row(1, "SO-202611-0001", "2026-11-10 23:02", "Baker & Sons Hardware", "SHIPPED", 551.89m, "", OrderFlag.None),
    ];

    public decimal NotYetShipped { get; set; } = 2402.75m;

    /// <summary>When set, the search fails with this message.</summary>
    public string? Error { get; set; }

    public byte[] Csv { get; } = [0x49, 0x64, 0x0D, 0x0A];

    public List<(string Status, string NameContains)> Searches { get; } = [];

    public List<(string FileName, string ContentType, byte[] Content)> Sent { get; } = [];

    public OrderListResult Find(string status, string nameContains)
    {
        Searches.Add((status, nameContains));
        return Error != null ? OrderListResult.Failed(Error) : OrderListResult.Found(Rows, NotYetShipped);
    }

    public CsvResult Export(string status, string nameContains)
    {
        Searches.Add((status, nameContains));
        return Error != null ? CsvResult.Failed(Error) : CsvResult.Done(Csv);
    }

    public Task Send(string fileName, string contentType, byte[] content)
    {
        Sent.Add((fileName, contentType, content));
        return Task.CompletedTask;
    }

    private static OrderListRow Row(int id, string number, string placed, string customer, string status, decimal total, string notes, OrderFlag flag, int ageDays = 0) => new()
    {
        Id = id,
        OrderNumber = number,
        Placed = DateTime.Parse(placed, System.Globalization.CultureInfo.InvariantCulture),
        Customer = customer,
        Status = status,
        Total = total,
        Notes = notes,
        Flag = flag,
        AgeDays = ageDays,
    };
}

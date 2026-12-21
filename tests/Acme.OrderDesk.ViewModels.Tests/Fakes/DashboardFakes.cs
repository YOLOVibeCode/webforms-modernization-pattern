namespace Acme.OrderDesk.ViewModels.Tests.Fakes;

/// <summary>What the business library answered for the golden case "The dashboard".</summary>
internal sealed class DashboardFakes : IDeskFigures, ICreditWatch, IReorderList
{
    public DeskFigures Figures { get; set; } = new()
    {
        OpenOrders = 3,
        OnHold = 1,
        MonthToDate = 2402.75m,
        LastMonth = 830.22m,
        Change = 189.40883139649732,
        ChangeInWholePercent = 189,
    };

    public List<CreditWatchRow> Credit { get; } =
    [
        new() { Name = "O'Brien Builders", CreditLimit = 1500m, OpenBalance = 1610.10m, Used = 107.3m, Flag = CreditFlag.OverLimit },
        new() { Name = "Oak-Ridge Tools", CreditLimit = 2500m, OpenBalance = 280.83m, Used = 11.2m, Flag = CreditFlag.None },
        new() { Name = "Caf\u00e9 Royale Supply", CreditLimit = 5000m, OpenBalance = 511.82m, Used = 10.2m, Flag = CreditFlag.None },
    ];

    public List<ReorderRow> LowStock { get; } =
    [
        new() { Sku = "TL-2003", Name = "Laser Level", UnitsInStock = 6, Reorder = 24 },
        new() { Sku = "CL-9002", Name = "Work Gloves, last season (clearance)", UnitsInStock = 8, Reorder = 22 },
    ];

    public int Reads { get; private set; }

    public DeskFigures Read()
    {
        Reads++;
        return Figures;
    }

    IList<CreditWatchRow> ICreditWatch.Rows() => Credit;

    IList<ReorderRow> IReorderList.Rows() => LowStock;
}

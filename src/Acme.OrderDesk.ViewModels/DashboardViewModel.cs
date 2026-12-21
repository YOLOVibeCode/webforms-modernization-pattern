namespace Acme.OrderDesk.ViewModels;

/// <summary>Default.aspx: the desk's figures (DASH-1 to DASH-3), credit watch (DASH-4) and low stock (DASH-5).</summary>
public sealed partial class DashboardViewModel(
    IDeskFigures figures,
    ICreditWatch creditWatch,
    IReorderList reorderList,
    IMoneyText money,
    INumberText numbers) : ObservableObject
{
    [ObservableProperty]
    public partial string OpenOrders { get; private set; } = "";

    [ObservableProperty]
    public partial string OnHold { get; private set; } = "";

    [ObservableProperty]
    public partial string MonthToDate { get; private set; } = "";

    [ObservableProperty]
    public partial string Trend { get; private set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<CreditWatchLine> CreditWatch { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<LowStockLine> LowStock { get; private set; } = [];

    public void Load()
    {
        DeskFigures desk = figures.Read();
        OpenOrders = numbers.Number(desk.OpenOrders);
        OnHold = numbers.Number(desk.OnHold);
        MonthToDate = money.Format(desk.MonthToDate);
        Trend = desk.LastMonth == 0
            ? "no sales last month"
            : (desk.Change > 0 ? "+" : "") + numbers.Number(desk.ChangeInWholePercent) + "% vs last month";

        CreditWatch = creditWatch.Rows()
            .Select(row => new CreditWatchLine(
                row.Name,
                money.Format(row.CreditLimit),
                money.Format(row.OpenBalance),
                numbers.OneDecimal(row.Used) + "%",
                row.Flag switch
                {
                    CreditFlag.OverLimit => "OVER LIMIT",
                    CreditFlag.NearLimit => "NEAR LIMIT",
                    _ => "",
                }))
            .ToList();

        LowStock = reorderList.Rows()
            .Select(row => new LowStockLine(row.Sku, row.Name, numbers.Number(row.UnitsInStock), numbers.Number(row.Reorder)))
            .ToList();
    }
}

/// <summary>A row of credit watch: customer, limit, open balance, used, flag.</summary>
public sealed record CreditWatchLine(string Name, string Limit, string OpenBalance, string Used, string Flag);

/// <summary>A row of low stock: SKU, item, in stock, suggested reorder.</summary>
public sealed record LowStockLine(string Sku, string Name, string InStock, string Reorder);

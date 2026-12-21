using Acme.OrderDesk.ViewModels.Tests.Fakes;

namespace Acme.OrderDesk.ViewModels.Tests;

/// <summary>Default.aspx. The expected text is what the page showed in tests/golden/dashboard.json.</summary>
public class DashboardViewModelTests
{
    private readonly DashboardFakes _business = new();

    private DashboardViewModel Loaded()
    {
        var dashboard = new DashboardViewModel(_business, _business, _business, new EnUsText(), new EnUsText());
        dashboard.Load();
        return dashboard;
    }

    [Fact]
    public void The_figures()
    {
        DashboardViewModel dashboard = Loaded();

        Assert.Equal("3", dashboard.OpenOrders);
        Assert.Equal("1", dashboard.OnHold);
        Assert.Equal("$2,402.75", dashboard.MonthToDate);
        Assert.Equal("+189% vs last month", dashboard.Trend);
    }

    [Fact]
    public void Credit_watch()
    {
        Assert.Equal(
            [
                new CreditWatchLine("O'Brien Builders", "$1,500.00", "$1,610.10", "107.3%", "OVER LIMIT"),
                new CreditWatchLine("Oak-Ridge Tools", "$2,500.00", "$280.83", "11.2%", ""),
                new CreditWatchLine("Caf\u00e9 Royale Supply", "$5,000.00", "$511.82", "10.2%", ""),
            ],
            Loaded().CreditWatch);
    }

    // No golden case has a customer near the limit; the words are the page's.
    [Fact]
    public void A_customer_near_the_limit()
    {
        _business.Credit[1].Flag = CreditFlag.NearLimit;

        Assert.Equal("NEAR LIMIT", Loaded().CreditWatch[1].Flag);
    }

    [Fact]
    public void Low_stock()
    {
        Assert.Equal(
            [
                new LowStockLine("TL-2003", "Laser Level", "6", "24"),
                new LowStockLine("CL-9002", "Work Gloves, last season (clearance)", "8", "22"),
            ],
            Loaded().LowStock);
    }

    [Fact]
    public void Nothing_to_watch()
    {
        _business.Credit.Clear();
        _business.LowStock.Clear();

        DashboardViewModel dashboard = Loaded();

        Assert.Empty(dashboard.CreditWatch);
        Assert.Empty(dashboard.LowStock);
    }

    [Fact]
    public void No_sales_last_month()
    {
        _business.Figures = new DeskFigures { MonthToDate = 10m, LastMonth = 0m, Change = 0, ChangeInWholePercent = 0 };

        Assert.Equal("no sales last month", Loaded().Trend);
    }

    [Fact]
    public void Sales_down()
    {
        _business.Figures = new DeskFigures { MonthToDate = 0m, LastMonth = 2402.75m, Change = -100, ChangeInWholePercent = -100 };

        Assert.Equal("-100% vs last month", Loaded().Trend);
    }

    // The sign follows the change before it is rounded: up 0.3% is "+0%", down 0.3% is "0%".
    [Theory]
    [InlineData(0.3, 0.0, "+0% vs last month")]
    [InlineData(-0.3, -0.0, "0% vs last month")]
    public void A_change_that_rounds_to_nothing(double change, double whole, string expected)
    {
        _business.Figures = new DeskFigures { MonthToDate = 1m, LastMonth = 1m, Change = change, ChangeInWholePercent = whole };

        Assert.Equal(expected, Loaded().Trend);
    }

    [Fact]
    public void Every_load_reads_the_figures_again()
    {
        DashboardViewModel dashboard = Loaded();
        dashboard.Load();

        Assert.Equal(2, _business.Reads);
    }
}

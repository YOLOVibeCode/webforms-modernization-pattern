using System.Text.Json.Nodes;
using Acme.OrderDesk.ViewModels.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.OrderDesk.App.Tests;

/// <summary>
/// The pages over fakes of the business library, so they run without a database: a page's markup
/// and bindings, its view model and the app's words together must show what the Web Forms page
/// showed in a golden case. The golden journeys check the same against the real database, in CI.
/// </summary>
public class PageTests
{
    private readonly Normalizer normalizer = new();

    [Fact]
    public void The_dashboard()
    {
        var business = new DashboardFakes();
        using var browser = new AppBrowser(services =>
        {
            services.AddSingleton<IDeskFigures>(business);
            services.AddSingleton<ICreditWatch>(business);
            services.AddSingleton<IReorderList>(business);
        });

        browser.Open("Default.aspx");

        AssertShows("dashboard", "The dashboard", step: 0, Record(browser, withOptions: true));
    }

    [Fact]
    public void Every_order()
    {
        using var browser = new AppBrowser(services => services.AddSingleton<IOrderList>(new OrderListFakes()));

        browser.Open("Orders.aspx");

        AssertShows("order-list", "Every order", step: 0, Record(browser, withOptions: true));
    }

    [Fact]
    public void Find_searches_with_what_the_fields_hold()
    {
        var business = new OrderListFakes();
        using var browser = new AppBrowser(services => services.AddSingleton<IOrderList>(business));
        browser.Open("Orders.aspx");

        browser.Change("ddlStatus", "APPROVED");
        browser.Change("txtSearch", "Brien");
        browser.Click("btnFilter");

        Assert.Equal([("", ""), ("APPROVED", "Brien")], business.Searches);
    }

    [Fact]
    public void Export_sends_the_file_to_the_browser()
    {
        var business = new OrderListFakes();
        using var browser = new AppBrowser(services => services.AddSingleton<IOrderList>(business));
        browser.Open("Orders.aspx");

        browser.Change("ddlStatus", "NEW");
        browser.Click("btnExport");

        (string fileName, string contentType, byte[] content) = Assert.Single(browser.Downloads.Files);
        Assert.Equal(("orders.csv", "text/csv"), (fileName, contentType));
        Assert.Same(business.Csv, content);
        Assert.Equal(("NEW", ""), business.Searches[^1]);
    }

    [Fact]
    public void An_order()
    {
        using var browser = new AppBrowser(services => AddOrderDetail(services, new OrderDetailFakes()));

        browser.Open("OrderDetail.aspx?id=5");

        AssertShows("order-detail", "Each seeded order", step: 4, Record(browser, withOptions: true));
    }

    [Fact]
    public void An_order_that_is_not_there()
    {
        using var browser = new AppBrowser(services => AddOrderDetail(services, new OrderDetailFakes { Details = null }));

        browser.Open("OrderDetail.aspx?id=999");

        AssertShows("order-detail", "An order that is not there", step: 0, Record(browser, withOptions: true));
    }

    [Fact]
    public void After_switching_role_an_approval_asks_as_the_new_role()
    {
        var business = new OrderDetailFakes();
        using var browser = new AppBrowser(services => AddOrderDetail(services, business));
        browser.Open("OrderDetail.aspx?id=7");

        browser.Change("ddlRole", "Manager");
        browser.Click("btnApprove");

        Assert.Equal([(7, "Manager")], business.Approvals);
        Assert.Equal([7, 7, 7], business.Finds);
        Assert.Equal("Order approved.", (string?)browser.Describe(withOptions: false)["labels"]!["lblAction"]);
    }

    private static void AddOrderDetail(IServiceCollection services, OrderDetailFakes business)
    {
        services.AddSingleton<IOrderDetails>(business);
        services.AddSingleton<IOrderApproval>(business);
        services.AddSingleton<IOrderShipment>(business);
        services.AddSingleton<IOrderCancellation>(business);
    }

    private JsonObject Record(AppBrowser browser, bool withOptions)
    {
        var record = new JsonObject { ["status"] = 200, ["path"] = browser.Url.PathAndQuery };
        foreach (var (key, value) in browser.Describe(withOptions)) record[key] = value!.DeepClone();
        normalizer.Apply(record);
        return record;
    }

    private static void AssertShows(string file, string name, int step, JsonObject actual)
    {
        JsonObject golden = Golden.Load(file)["cases"]!.AsArray().Single(c => (string)c!["name"]! == name)!.AsObject();
        var expected = new JsonArray(golden["expected"]![step]!.DeepClone());
        Assert.True(Golden.Same(expected, new JsonArray(actual)), Golden.Differences(expected, new JsonArray(actual.DeepClone())));
    }
}

using System.Text.Json.Nodes;
using Acme.OrderDesk.ViewModels;
using Acme.OrderDesk.ViewModels.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.OrderDesk.App.Tests;

/// <summary>
/// The pages over fakes of the business library, so they run without a database: a page's markup
/// and bindings, its view model and the app's words together must show what the Web Forms page
/// showed in a golden case. The golden journeys check the same against the real database, in CI.
/// </summary>
public class PageTests(AppHost host)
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

    [Fact]
    public void A_new_order_from_the_form_to_the_confirmation()
    {
        var business = new OrderEntryFakes();
        business.Summary.ShipState = "CA";
        using var browser = new AppBrowser(services => AddOrderEntry(services, business));

        browser.Open("OrderEntry.aspx");
        AssertShows("order-entry", "What a new order offers", step: 0, Record(browser, withOptions: true));

        browser.Change("ddlCustomer", "2");
        browser.Change("ddlProduct", "1");
        browser.Change("txtQuantity", "2");
        browser.Click("btnAdd");
        browser.Check("chkRush", true);
        browser.Change("txtPromo", "SAVE10");
        browser.Change("txtNotes", "Ring twice.");
        browser.Click("btnCalculate");
        JsonObject calculated = browser.Describe(withOptions: false);
        Assert.Equal("SILVER tier | credit limit $20,000.00 | open balance $0.00 | TAX EXEMPT", (string?)calculated["labels"]!["lblCustomerInfo"]);
        Assert.Equal("""{"ddlCustomer":"2","ddlProduct":"1","ddlRole":"Clerk","ddlShipState":"CA"}""", calculated["selects"]!.ToJsonString());
        Assert.Equal("""{"chkRush":"checked","txtNotes":"Ring twice.","txtPromo":"SAVE10","txtQuantity":"1"}""", calculated["fields"]!.ToJsonString());
        Assert.Equal("""[["SKU","Item","Qty","Unit price","Qty break %","Line total",""],["TL-2001","Cordless Drill 18V","2","$129.00","0","$258.00","Remove"]]""", calculated["grids"]!["gvCart"]!["rows"]!.ToJsonString());
        Assert.Equal("$26.28 (6%)", (string?)calculated["labels"]!["lblTax"]);
        OrderRequest request = Assert.Single(business.Quotes);
        Assert.Equal((2, "CA", true, "SAVE10"), (request.CustomerId, request.ShipState, request.Rush, request.PromoCode));

        browser.Click("btnSubmit");
        JsonObject submitted = browser.Describe(withOptions: false);
        Assert.Equal("Order SO-202612-0008 saved. Total $141.86. Status: NEW.", (string?)submitted["labels"]!["lblConfirmation"]);
        Assert.Equal(["lblConfirmation", "lblError", "lblFooter"], submitted["labels"]!.AsObject().Select(label => label.Key));
        Assert.Equal("""{"lnkOrder":"OrderDetail.aspx?id=8"}""", submitted["links"]!.ToJsonString());
        Assert.Equal("Ring twice.", Assert.Single(business.Drafts).Notes);
    }

    [Fact]
    public void Remove_takes_out_the_line_of_its_row()
    {
        var business = new OrderEntryFakes();
        using var browser = new AppBrowser(services => AddOrderEntry(services, business));
        browser.Open("OrderEntry.aspx");
        browser.Click("btnAdd");
        browser.Click("btnAdd");

        browser.ClickInRow("gvCart", 1);

        Assert.Equal(1, Assert.Single(business.Removes).Line);
        Assert.Equal(2, browser.Describe(withOptions: false)["grids"]!["gvCart"]!["rows"]!.AsArray().Count);
    }

    [Fact]
    public void Switching_role_starts_the_order_again()
    {
        var business = new OrderEntryFakes();
        using var browser = new AppBrowser(services => AddOrderEntry(services, business));
        browser.Open("OrderEntry.aspx");
        browser.Click("btnAdd");

        browser.Change("ddlRole", "Manager");

        Assert.Equal("""[["No lines yet."]]""", browser.Describe(withOptions: false)["grids"]!["gvCart"]!["rows"]!.ToJsonString());
        Assert.Equal(0, browser.Services.GetRequiredService<IOrderEntryCart>().Cart.Count);
    }

    [Fact]
    public void A_value_the_site_would_have_refused_shows_the_error_and_is_logged()
    {
        var business = new OrderListFakes();
        using var browser = new AppBrowser(services => services.AddSingleton<IOrderList>(business));
        browser.Open("Orders.aspx");
        Dictionary<string, long> before = LogLengths();

        browser.Change("txtSearch", "<b>Oak</b>");
        browser.Click("btnFilter");

        Assert.Contains("Something went wrong. It has been written to the log.", browser.Markup);
        Assert.Single(business.Searches);
        string logged = NewLog(before);
        Assert.Contains("[ERROR] Clerk: Unhandled error on /Orders.aspx", logged);
        Assert.Contains(nameof(RefusedValueException), logged);
    }

    [Fact]
    public void A_role_the_list_did_not_offer_takes_the_whole_page()
    {
        var business = new DashboardFakes();
        using var browser = new AppBrowser(services =>
        {
            services.AddSingleton<IDeskFigures>(business);
            services.AddSingleton<ICreditWatch>(business);
            services.AddSingleton<IReorderList>(business);
        });
        browser.Open("Default.aspx");

        browser.Change("ddlRole", "Admin");

        Assert.Contains("Something went wrong. It has been written to the log.", browser.Markup);
        Assert.DoesNotContain("lblFooter", browser.Markup);
        Assert.Equal("Clerk", browser.Services.GetRequiredService<IActingRole>().Role);
    }

    private Dictionary<string, long> LogLengths() =>
        Directory.Exists(host.LogFolder)
            ? Directory.GetFiles(host.LogFolder).ToDictionary(file => file, file => new FileInfo(file).Length)
            : [];

    private string NewLog(Dictionary<string, long> before)
    {
        var text = new System.Text.StringBuilder();
        foreach (string file in Directory.GetFiles(host.LogFolder))
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            stream.Position = before.GetValueOrDefault(file);
            text.Append(new StreamReader(stream).ReadToEnd());
        }
        return text.ToString();
    }

    private static void AddOrderEntry(IServiceCollection services, OrderEntryFakes business)
    {
        services.AddSingleton<IOrderEntryChoices>(business);
        services.AddSingleton<ICustomerSummary>(business);
        services.AddSingleton<ICartEditor>(business);
        services.AddSingleton<IOrderQuotes>(business);
        services.AddSingleton<IOrderSubmission>(business);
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

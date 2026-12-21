using Acme.OrderDesk.Adapters;
using Acme.OrderDesk.App.Text;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.ViewModels;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Acme.OrderDesk.App.Hosting;

public static class OrderDeskServices
{
    /// <summary>
    /// Everything the pages need, registered by interface. The business library and its adapters
    /// are put together exactly as the Web Forms site's Services.cs puts them together, one
    /// instance of each for the whole application. What the site kept in the session is one
    /// instance for each user connection. A view model is new for each page.
    /// </summary>
    public static IServiceCollection AddOrderDesk(this IServiceCollection services)
    {
        var money = new MoneyArithmetic();
        var culture = new SiteCulture();
        var textOrder = new SiteTextOrder();
        var upperCase = new SiteUpperCase();
        var balances = new OpenBalances();
        var clock = new SystemClock();
        var siteLog = new SiteLog();
        var history = new OrderHistory();
        var text = new SiteText();
        var mail = new SiteMail();

        ICustomerLookup customers = new CustomerLookup();
        IQuantityBreaks quantityBreaks = new QuantityBreaks(money);
        ITierDiscounts tierDiscounts = new TierDiscounts(money);
        IShippingRates shippingRates = new ShippingRates();
        ITaxRates taxRates = new TaxRates();
        IShipDates shipDates = new ShipDates();
        ICreditCheck creditCheck = new CreditCheck(balances);
        IOrderNumbers orderNumbers = new OrderNumbers(new OrderNumberSource(), culture);
        ISavedOrderPricing savedOrderPricing =
            new SavedOrderPricing(tierDiscounts, money, history, shippingRates, taxRates, upperCase);

        services.AddSingleton<ICartEditor>(new CartEditor(new ProductLookup(), quantityBreaks, culture));
        services.AddSingleton<ICustomerSummary>(new CustomerSummaries(customers, balances));
        services.AddSingleton<IOrderEntryChoices>(new OrderEntryChoices(new ActiveCustomers(), new ProductsForSale(), textOrder));
        services.AddSingleton<IOrderList>(new OrderList(new OrderSearch(), new OrderCsv(), new ListSettings(), clock, culture, siteLog));
        services.AddSingleton<IDeskFigures>(new DeskFiguresReader(new OrderFigures(), clock));
        services.AddSingleton<ICreditWatch>(new CreditWatch(new CreditExposure()));
        services.AddSingleton<IReorderList>(new ReorderList(new StockLevels(), new StockSettings()));
        services.AddSingleton<IOrderDetails>(new OrderDetailsReader(new OrderRecords(), shipDates, clock));
        services.AddSingleton<IOrderQuotes>(new OrderQuotes(
            customers, tierDiscounts, money, history, shippingRates, taxRates, money, shipDates, creditCheck, clock, upperCase));
        services.AddSingleton<IOrderSubmission>(new OrderSubmission(
            customers, new StockCheck(), savedOrderPricing, creditCheck, orderNumbers, new NewOrders(),
            siteLog, siteLog, mail, text, text, shipDates, clock, culture));
        services.AddSingleton<IOrderApproval>(new OrderApproval(new Approvals(), siteLog));
        services.AddSingleton<IOrderShipment>(new OrderShipment(new Shipments(), siteLog, siteLog, mail, text, clock));
        services.AddSingleton<IOrderCancellation>(new OrderCancellation(new Cancellations(), money, text, siteLog));

        // The words: money and times as the site's helpers write them, and the rest (Text).
        services.AddSingleton<IClock>(clock);
        services.AddSingleton<IMoneyText>(text);
        services.AddSingleton<IStampText>(text);
        services.AddSingleton<INumberText, SiteNumbers>();
        services.AddSingleton<IDayText, SiteDays>();
        services.AddSingleton<IWeightText, SiteWeights>();
        services.AddSingleton<INoteText, SiteNotes>();
        services.AddSingleton<IAppVersion, AppVersion>();

        // What lived in the session.
        services.AddScoped<IActingRole, ActingRole>();
        services.AddScoped<IOrderEntryCart, OrderEntryCart>();
        services.AddScoped<IFileDownload, BrowserFileDownload>();
        services.AddScoped<CircuitHandler, ConnectionServicesHandler>();

        services.AddTransient<ShellViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<OrderListViewModel>();
        services.AddTransient<OrderDetailViewModel>();
        services.AddTransient<OrderEntryViewModel>();
        return services;
    }
}

using Acme.OrderDesk.Adapters;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Web
{
    /// <summary>
    /// The composition root: the one place where the pages get the objects of the business library,
    /// each built here with the adapters it needs.
    /// </summary>
    internal static class Services
    {
        // the adapters
        private static readonly MoneyArithmetic Money = new MoneyArithmetic();
        private static readonly SiteCulture Culture = new SiteCulture();
        private static readonly SiteTextOrder TextOrder = new SiteTextOrder();
        private static readonly SiteUpperCase UpperCase = new SiteUpperCase();
        private static readonly OpenBalances Balances = new OpenBalances();
        private static readonly SystemClock Clock = new SystemClock();
        private static readonly SiteLog SiteLog = new SiteLog();
        private static readonly OrderHistory History = new OrderHistory();
        private static readonly SiteText Text = new SiteText();
        private static readonly SiteMail Mail = new SiteMail();

        public static readonly ICustomerLookup Customers = new CustomerLookup();

        // the rules
        public static readonly IQuantityBreaks QuantityBreaks = new QuantityBreaks(Money);

        public static readonly ITierDiscounts TierDiscounts = new TierDiscounts(Money);

        public static readonly IShippingRates ShippingRates = new ShippingRates();

        public static readonly ITaxRates TaxRates = new TaxRates();

        public static readonly IShipDates ShipDates = new ShipDates();

        public static readonly ICreditCheck CreditCheck = new CreditCheck(Balances);

        public static readonly IOrderNumbers OrderNumbers = new OrderNumbers(new OrderNumberSource(), Culture);

        public static readonly ISavedOrderPricing SavedOrderPricing =
            new SavedOrderPricing(TierDiscounts, Money, History, ShippingRates, TaxRates, UpperCase);

        // what the pages call
        public static readonly ICartEditor CartEditor = new CartEditor(new ProductLookup(), QuantityBreaks, Culture);

        public static readonly ICustomerSummary CustomerSummary = new CustomerSummaries(Customers, Balances);

        public static readonly IOrderEntryChoices OrderEntryChoices = new OrderEntryChoices(new ActiveCustomers(), new ProductsForSale(), TextOrder);

        public static readonly IOrderList OrderList =
            new OrderList(new OrderSearch(), new OrderCsv(), new ListSettings(), Clock, Culture, SiteLog);

        public static readonly IDeskFigures DeskFigures = new DeskFiguresReader(new OrderFigures(), Clock);

        public static readonly ICreditWatch CreditWatch = new CreditWatch(new CreditExposure());

        public static readonly IReorderList ReorderList = new ReorderList(new StockLevels(), new StockSettings());

        public static readonly IOrderDetails OrderDetails = new OrderDetailsReader(new OrderRecords(), ShipDates, Clock);

        public static readonly IOrderQuotes OrderQuotes = new OrderQuotes(
            Customers, TierDiscounts, Money, History, ShippingRates, TaxRates, Money, ShipDates, CreditCheck, Clock, UpperCase);

        public static readonly IOrderSubmission OrderSubmission = new OrderSubmission(
            Customers, new StockCheck(), SavedOrderPricing, CreditCheck, OrderNumbers, new NewOrders(),
            SiteLog, SiteLog, Mail, Text, Text, ShipDates, Clock, Culture);

        public static readonly IOrderApproval OrderApproval = new OrderApproval(new Approvals(), SiteLog);

        public static readonly IOrderShipment OrderShipment = new OrderShipment(new Shipments(), SiteLog, SiteLog, Mail, Text, Clock);

        public static readonly IOrderCancellation OrderCancellation = new OrderCancellation(new Cancellations(), Money, Text, SiteLog);
    }
}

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
        private static readonly MoneyArithmetic Money = new MoneyArithmetic();
        private static readonly SiteCulture Culture = new SiteCulture();
        private static readonly OpenBalances Balances = new OpenBalances();

        public static readonly IQuantityBreaks QuantityBreaks = new QuantityBreaks(Money);

        public static readonly ICartEditor CartEditor = new CartEditor(new ProductLookup(), QuantityBreaks, Culture);

        public static readonly ICustomerSummary CustomerSummary = new CustomerSummaries(new CustomerLookup(), Balances);

        public static readonly ICreditCheck CreditCheck = new CreditCheck(Balances);

        public static readonly IOrderNumbers OrderNumbers = new OrderNumbers(new OrderNumberSource(), Culture);

        public static readonly ITierDiscounts TierDiscounts = new TierDiscounts(Money);

        public static readonly IShippingRates ShippingRates = new ShippingRates();

        public static readonly ITaxRates TaxRates = new TaxRates();

        public static readonly IShipDates ShipDates = new ShipDates();
    }
}

namespace Acme.OrderDesk.Business
{
    /// <summary>The figures an order is saved with.</summary>
    public sealed class OrderPricing
    {
        public OrderPricing(string promoCode, decimal merchandise, decimal discount, decimal shipping, decimal tax, decimal total)
        {
            PromoCode = promoCode;
            Merchandise = merchandise;
            Discount = discount;
            Shipping = shipping;
            Tax = tax;
            Total = total;
        }

        /// <summary>The code trimmed and upper-cased; empty when none was typed.</summary>
        public string PromoCode { get; private set; }

        public decimal Merchandise { get; private set; }

        public decimal Discount { get; private set; }

        public decimal Shipping { get; private set; }

        public decimal Tax { get; private set; }

        public decimal Total { get; private set; }
    }
}

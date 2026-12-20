using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Moved from <c>OrderEntry.btnSubmit_Click</c>. This is Submit's copy of the pricing, which differs
    /// from Calculate's (see findings.md): it rounds the tax to the even cent, knows nothing of
    /// SPRING5, and accepts any code without a word. The parts the copies share are the rules it calls.
    /// </summary>
    public sealed class SavedOrderPricing : ISavedOrderPricing
    {
        private readonly ITierDiscounts _tierDiscounts;
        private readonly IPercentages _percentages;
        private readonly IOrderHistory _history;
        private readonly IShippingRates _shippingRates;
        private readonly ITaxRates _taxRates;
        private readonly ISiteCulture _culture;

        public SavedOrderPricing(
            ITierDiscounts tierDiscounts,
            IPercentages percentages,
            IOrderHistory history,
            IShippingRates shippingRates,
            ITaxRates taxRates,
            ISiteCulture culture)
        {
            _tierDiscounts = tierDiscounts;
            _percentages = percentages;
            _history = history;
            _shippingRates = shippingRates;
            _taxRates = taxRates;
            _culture = culture;
        }

        public OrderPricing Price(OrderRequest request, Customer customer)
        {
            Cart cart = request.Cart;
            string tier = customer.Tier;
            string state = request.ShipState;
            bool exempt = customer.TaxExempt;

            // merchandise
            decimal merchandise = cart.Merchandise;
            decimal clearance = cart.Clearance;
            decimal safety = cart.Safety;
            double weight = cart.Weight;

            // discount
            decimal discountable = merchandise - clearance;
            decimal discount = _tierDiscounts.For(tier, discountable);

            bool freeShipping = false;
            string promo = request.PromoCode.Trim().ToUpper(_culture.Culture);
            if (promo == "SAVE10")
            {
                decimal promoDiscount = _percentages.PercentOf(discountable, 10);
                if (promoDiscount > discount) discount = promoDiscount;
            }
            else if (promo == "FREESHIP")
            {
                freeShipping = true;
            }
            else if (promo == "WELCOME25")
            {
                int earlier = _history.CountNotCancelled(request.CustomerId);
                if (earlier == 0 && merchandise >= 200) discount += 25;
            }
            if (discount > merchandise) discount = merchandise;
            decimal net = merchandise - discount;

            // shipping
            decimal shipping = _shippingRates.Charge(weight, net, freeShipping, request.Rush, state);

            // tax
            decimal rate = _taxRates.Rate(state);
            decimal taxable = _taxRates.Taxable(state, net, safety, shipping);
            decimal tax = exempt ? 0 : Math.Round(taxable * rate / 100, 2);

            decimal total = net + shipping + tax;
            return new OrderPricing(promo, merchandise, discount, shipping, tax, total);
        }
    }
}

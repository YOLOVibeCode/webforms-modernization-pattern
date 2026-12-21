using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Moved from <c>OrderEntry.btnCalculate_Click</c>. This is Calculate's copy of the pricing, which
    /// differs from Submit's (see findings.md): it rounds the tax half a cent up, knows SPRING5, and
    /// says when a code is not recognized. The parts the copies share are the rules it calls.
    /// </summary>
    public sealed class OrderQuotes : IOrderQuotes
    {
        private readonly ICustomerLookup _customers;
        private readonly ITierDiscounts _tierDiscounts;
        private readonly IPercentages _percentages;
        private readonly IOrderHistory _history;
        private readonly IShippingRates _shippingRates;
        private readonly ITaxRates _taxRates;
        private readonly ICurrencyRounding _rounding;
        private readonly IShipDates _shipDates;
        private readonly ICreditCheck _credit;
        private readonly IClock _clock;
        private readonly ISiteCulture _culture;

        public OrderQuotes(
            ICustomerLookup customers,
            ITierDiscounts tierDiscounts,
            IPercentages percentages,
            IOrderHistory history,
            IShippingRates shippingRates,
            ITaxRates taxRates,
            ICurrencyRounding rounding,
            IShipDates shipDates,
            ICreditCheck credit,
            IClock clock,
            ISiteCulture culture)
        {
            _customers = customers;
            _tierDiscounts = tierDiscounts;
            _percentages = percentages;
            _history = history;
            _shippingRates = shippingRates;
            _taxRates = taxRates;
            _rounding = rounding;
            _shipDates = shipDates;
            _credit = credit;
            _clock = clock;
            _culture = culture;
        }

        public OrderQuote Quote(OrderRequest request)
        {
            string problem = OrderChecks.CustomerAndLines(request);
            if (problem != null)
                return OrderQuote.Refused(problem);

            Cart cart = request.Cart;
            int customerId = request.CustomerId.Value;
            Customer customer = _customers.Find(customerId);
            string tier = customer.Tier;
            string state = request.ShipState;
            bool exempt = customer.TaxExempt;
            string promoMessage = "";

            // merchandise
            decimal merchandise = cart.Merchandise;
            decimal clearance = cart.Clearance;
            decimal safety = cart.Safety;
            double weight = cart.Weight;

            // discount: the customer's tier or a promo code, whichever is better. Clearance never discounts.
            decimal discountable = merchandise - clearance;
            decimal discount = _tierDiscounts.For(tier, discountable);

            bool freeShipping = false;
            string promo = request.PromoCode.Trim().ToUpper(_culture.Culture);
            if (promo == "SAVE10")
            {
                decimal promoDiscount = _percentages.PercentOf(discountable, 10);
                if (promoDiscount > discount)
                {
                    discount = promoDiscount;
                    promoMessage = "SAVE10 applied: 10% off.";
                }
                else
                {
                    promoMessage = "SAVE10 not applied: the tier discount is better.";
                }
            }
            else if (promo == "FREESHIP")
            {
                freeShipping = true;
                promoMessage = "FREESHIP applied.";
            }
            else if (promo == "WELCOME25")
            {
                int earlier = _history.CountNotCancelled(customerId);
                if (earlier > 0)
                {
                    promoMessage = "WELCOME25 is for a customer's first order.";
                }
                else if (merchandise < 200)
                {
                    promoMessage = "WELCOME25 needs $200.00 of merchandise.";
                }
                else
                {
                    discount += 25;
                    promoMessage = "WELCOME25 applied: $25.00 off.";
                }
            }
            else if (promo == "SPRING5")
            {
                if (_clock.Now > new DateTime(2026, 5, 31, 23, 59, 59))
                {
                    promoMessage = "SPRING5 ended May 31.";
                }
                else
                {
                    discount += _percentages.PercentOf(discountable, 5);
                    promoMessage = "SPRING5 applied: 5% off.";
                }
            }
            else if (promo != "")
            {
                promoMessage = "Promo code not recognized.";
            }
            if (discount > merchandise) discount = merchandise;
            decimal net = merchandise - discount;

            // shipping by weight
            decimal shipping = _shippingRates.Charge(weight, net, freeShipping, request.Rush, state);

            // sales tax
            decimal rate = _taxRates.Rate(state);
            decimal taxable = _taxRates.Taxable(state, net, safety, shipping);
            decimal tax = exempt ? 0 : _rounding.RoundCurrency(taxable * rate / 100);

            decimal total = net + shipping + tax;

            return new OrderQuote
            {
                Merchandise = merchandise,
                Discount = discount,
                Shipping = shipping,
                TaxExempt = exempt,
                Rate = rate,
                Tax = tax,
                Total = total,
                PromoMessage = promoMessage,

                // when it will ship
                ShipDate = _shipDates.Promised(_clock.Now, request.Rush),

                // credit check preview
                Credit = _credit.Check(customerId, customer.CreditLimit, total),
            };
        }
    }
}

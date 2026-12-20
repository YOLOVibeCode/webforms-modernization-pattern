using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Moved from <c>OrderEntry.btnCalculate_Click</c> and <c>btnSubmit_Click</c>, which charged
    /// shipping the same way.
    /// </summary>
    public sealed class ShippingRates : IShippingRates
    {
        public decimal Charge(double weight, decimal net, bool freeShipping, bool rush, string state)
        {
            // shipping by weight
            decimal shipping;
            if (weight <= 5) shipping = 7.95m;
            else if (weight <= 20) shipping = 14.95m;
            else if (weight <= 70) shipping = 29.95m;
            else shipping = 29.95m + 0.45m * (decimal)Math.Ceiling(weight - 70);
            if (net >= 500 || freeShipping) shipping = 0;
            if (rush) shipping += 15;
            if (state == "AK" || state == "HI") shipping += 25;
            return shipping;
        }
    }
}

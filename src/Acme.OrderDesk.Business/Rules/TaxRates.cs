namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Moved from <c>OrderEntry.btnCalculate_Click</c> and <c>btnSubmit_Click</c>, which had the same
    /// rates and the same taxable amount.
    /// </summary>
    public sealed class TaxRates : ITaxRates
    {
        public decimal Rate(string state)
        {
            decimal rate;
            switch (state)
            {
                case "TX": rate = 8.25m; break;
                case "CA": rate = 7.25m; break;
                case "NY": rate = 8.875m; break;
                case "FL": rate = 6m; break;
                case "WA": rate = 6.5m; break;
                case "AZ": rate = 5.6m; break;
                case "HI": rate = 4m; break;
                case "CO": rate = 2.9m; break;
                default: rate = 0; break;   // AK and OR have no sales tax
            }
            return rate;
        }

        public decimal Taxable(string state, decimal net, decimal safety, decimal shipping)
        {
            decimal taxable = net;
            if (state == "TX" || state == "FL") taxable -= safety;      // safety gear is exempt in TX and FL
            if (state == "TX" || state == "NY") taxable += shipping;    // freight is taxable in TX and NY
            if (taxable < 0) taxable = 0;
            return taxable;
        }
    }
}

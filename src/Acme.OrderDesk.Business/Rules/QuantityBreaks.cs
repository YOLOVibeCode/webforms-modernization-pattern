namespace Acme.OrderDesk.Business
{
    /// <summary>Moved from <c>OrderEntry.btnAdd_Click</c>.</summary>
    public sealed class QuantityBreaks : IQuantityBreaks
    {
        private readonly ICurrencyRounding _rounding;

        public QuantityBreaks(ICurrencyRounding rounding)
        {
            _rounding = rounding;
        }

        public PricedLine Price(string category, int quantity, decimal unitPrice)
        {
            // quantity breaks; clearance items never get one
            decimal breakPct = 0;
            if (category != "CLEARANCE")
            {
                if (quantity >= 100) breakPct = 15;
                else if (quantity >= 50) breakPct = 10;
                else if (quantity >= 10) breakPct = 5;
            }
            return new PricedLine(breakPct, _rounding.RoundCurrency(quantity * unitPrice * (100 - breakPct) / 100));
        }
    }
}

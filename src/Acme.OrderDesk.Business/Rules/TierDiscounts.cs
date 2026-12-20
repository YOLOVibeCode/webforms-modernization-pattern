namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Moved from <c>OrderEntry.btnCalculate_Click</c> and <c>btnSubmit_Click</c>, which worked out
    /// the tier discount the same way.
    /// </summary>
    public sealed class TierDiscounts : ITierDiscounts
    {
        private readonly IPercentages _percentages;

        public TierDiscounts(IPercentages percentages)
        {
            _percentages = percentages;
        }

        public decimal For(string tier, decimal discountable)
        {
            decimal discount = 0;
            if (tier == "GOLD") discount = _percentages.PercentOf(discountable, 7);
            else if (tier == "SILVER") discount = _percentages.PercentOf(discountable, 3);
            return discount;
        }
    }
}

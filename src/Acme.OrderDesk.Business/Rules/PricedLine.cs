namespace Acme.OrderDesk.Business
{
    /// <summary>A line priced: the quantity break in percent and the line total.</summary>
    public sealed class PricedLine
    {
        public PricedLine(decimal discountPct, decimal lineTotal)
        {
            DiscountPct = discountPct;
            LineTotal = lineTotal;
        }

        public decimal DiscountPct { get; private set; }

        public decimal LineTotal { get; private set; }
    }
}

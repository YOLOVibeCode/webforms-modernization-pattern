using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>One line of the order being entered: a product, how many, and what it costs.</summary>
    [Serializable]
    public sealed class CartLine
    {
        public int ProductId { get; set; }

        public string Sku { get; set; }

        public string Name { get; set; }

        public string Category { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public double WeightLbs { get; set; }

        /// <summary>The quantity break in percent (ENTRY-6).</summary>
        public decimal DiscountPct { get; set; }

        public decimal LineTotal { get; set; }

        public CartLine Copy()
        {
            return (CartLine)MemberwiseClone();
        }
    }
}

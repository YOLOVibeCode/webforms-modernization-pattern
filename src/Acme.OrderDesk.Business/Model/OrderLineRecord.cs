namespace Acme.OrderDesk.Business
{
    /// <summary>A line of a saved order, with its product's SKU and name.</summary>
    public sealed class OrderLineRecord
    {
        public string Sku { get; set; }

        public string Name { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal DiscountPct { get; set; }

        public decimal LineTotal { get; set; }
    }
}

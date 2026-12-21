namespace Acme.OrderDesk.Business
{
    /// <summary>A product and the units in stock.</summary>
    public sealed class StockItem
    {
        public string Sku { get; set; }

        public string Name { get; set; }

        public int UnitsInStock { get; set; }
    }
}

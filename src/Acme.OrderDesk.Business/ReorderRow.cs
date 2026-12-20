namespace Acme.OrderDesk.Business
{
    /// <summary>A row of the low-stock list.</summary>
    public sealed class ReorderRow
    {
        public string Sku { get; set; }

        public string Name { get; set; }

        public int UnitsInStock { get; set; }

        /// <summary>The units that bring the stock to three times the threshold.</summary>
        public int Reorder { get; set; }
    }
}

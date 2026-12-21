namespace Acme.OrderDesk.Business
{
    /// <summary>A product as the rules need it.</summary>
    public sealed class Product
    {
        public int Id { get; set; }

        public string Sku { get; set; }

        public string Name { get; set; }

        public string Category { get; set; }

        public decimal UnitPrice { get; set; }

        public double WeightLbs { get; set; }

        public int UnitsInStock { get; set; }
    }
}

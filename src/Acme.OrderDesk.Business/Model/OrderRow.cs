namespace Acme.OrderDesk.Business
{
    /// <summary>An order as the search finds it.</summary>
    public sealed class OrderRow
    {
        public int Id { get; set; }

        public string OrderNumber { get; set; }

        /// <summary>The date as the database keeps it, "yyyy-MM-dd HH:mm:ss".</summary>
        public string OrderDate { get; set; }

        /// <summary>The customer's name.</summary>
        public string Customer { get; set; }

        public string Status { get; set; }

        public decimal Total { get; set; }

        /// <summary>Empty when there are none.</summary>
        public string Notes { get; set; }
    }
}

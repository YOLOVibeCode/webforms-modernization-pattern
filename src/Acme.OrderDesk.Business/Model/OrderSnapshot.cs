namespace Acme.OrderDesk.Business
{
    /// <summary>What approving, shipping or cancelling an order needs to know about it.</summary>
    public sealed class OrderSnapshot
    {
        public string OrderNumber { get; set; }

        public string Status { get; set; }

        public decimal Merchandise { get; set; }

        public decimal Total { get; set; }

        public string CustomerName { get; set; }

        public string Email { get; set; }
    }
}

namespace Acme.OrderDesk.Business
{
    /// <summary>What Submit came to: the saved order, or why it was refused.</summary>
    public sealed class SubmitResult
    {
        /// <summary>Why the order was not saved; null when it was.</summary>
        public string Error { get; private set; }

        public long OrderId { get; private set; }

        public string OrderNumber { get; private set; }

        public decimal Total { get; private set; }

        public string Status { get; private set; }

        public static SubmitResult Refused(string error)
        {
            return new SubmitResult { Error = error };
        }

        public static SubmitResult Saved(long orderId, string orderNumber, decimal total, string status)
        {
            return new SubmitResult { OrderId = orderId, OrderNumber = orderNumber, Total = total, Status = status };
        }
    }
}

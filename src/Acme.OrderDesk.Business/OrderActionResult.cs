namespace Acme.OrderDesk.Business
{
    /// <summary>What approving, shipping or cancelling an order came to.</summary>
    public sealed class OrderActionResult
    {
        /// <summary>False when there is no such order; the page then does nothing, as it did.</summary>
        public bool Found { get; private set; }

        /// <summary>Why the order was left as it was; null when the action was done.</summary>
        public string Error { get; private set; }

        /// <summary>The restocking fee a cancellation charged.</summary>
        public decimal Fee { get; private set; }

        public static OrderActionResult NotFound()
        {
            return new OrderActionResult();
        }

        public static OrderActionResult Refused(string error)
        {
            return new OrderActionResult { Found = true, Error = error };
        }

        public static OrderActionResult Done(decimal fee = 0)
        {
            return new OrderActionResult { Found = true, Fee = fee };
        }
    }
}

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// ENTRY-14 and ENTRY-17: Calculate and Submit both need a customer and at least one line, and
    /// said so in the same words. The two copies agree, so the check is here once.
    /// </summary>
    internal static class OrderChecks
    {
        /// <summary>Why the order cannot be quoted or submitted yet; null when it can.</summary>
        public static string CustomerAndLines(OrderRequest request)
        {
            if (request.CustomerId == null)
                return "Select a customer first.";
            if (request.Cart.Count == 0)
                return "Add at least one line.";
            return null;
        }
    }
}

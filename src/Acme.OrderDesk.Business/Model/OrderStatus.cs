using System.Collections.ObjectModel;

namespace Acme.OrderDesk.Business
{
    /// <summary>The statuses an order goes through, and the set of them that counts as open.</summary>
    public static class OrderStatus
    {
        public const string New = "NEW";
        public const string Hold = "HOLD";
        public const string Approved = "APPROVED";
        public const string Shipped = "SHIPPED";
        public const string Cancelled = "CANCELLED";

        /// <summary>
        /// Orders not yet shipped or cancelled. The open balance of a customer (ENTRY-4, ENTRY-13,
        /// DASH-4) and the list's "not yet shipped" (LIST-2) count these; four statements and one
        /// condition in the pages wrote the same three. The dashboard's "Open orders" figure is
        /// not this set (DASH-1).
        /// </summary>
        public static readonly ReadOnlyCollection<string> Open = new ReadOnlyCollection<string>(new[] { New, Hold, Approved });

        /// <summary>
        /// DASH-1: what the dashboard's "Open orders" figure counts. Held orders are left out and
        /// counted on their own, unlike everywhere else (see findings.md).
        /// </summary>
        public static readonly ReadOnlyCollection<string> OpenOnTheDashboard = new ReadOnlyCollection<string>(new[] { New, Approved });
    }
}

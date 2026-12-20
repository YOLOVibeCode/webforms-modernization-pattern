namespace Acme.OrderDesk.Business
{
    /// <summary>LIST-3: what the desk is told about an order in the list. The page words it.</summary>
    public enum OrderFlag
    {
        None,

        /// <summary>The order is on credit hold.</summary>
        CreditHold,

        /// <summary>A new order older than the stale limit; the row says how many whole days old.</summary>
        Stale,

        /// <summary>An approved order older than twice the stale limit.</summary>
        LateToShip,

        /// <summary>A cancelled order: the row is greyed, with no words.</summary>
        Cancelled,
    }
}

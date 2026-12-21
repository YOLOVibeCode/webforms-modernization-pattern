namespace Acme.OrderDesk.Business
{
    /// <summary>DETAIL-2: what the order page says under shipping. The page words it.</summary>
    public enum ShippingNote
    {
        /// <summary>The ship date promised; LATE once today is past it.</summary>
        Promised,

        /// <summary>When the order shipped.</summary>
        Shipped,

        /// <summary>The order was cancelled, with the restocking fee if there was one.</summary>
        Cancelled,
    }
}

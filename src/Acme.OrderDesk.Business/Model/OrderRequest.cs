namespace Acme.OrderDesk.Business
{
    /// <summary>An order as the entry page has it when Calculate or Submit is clicked.</summary>
    public sealed class OrderRequest
    {
        /// <summary>Null when no customer is chosen.</summary>
        public int? CustomerId { get; set; }

        public Cart Cart { get; set; }

        public string ShipState { get; set; }

        public bool Rush { get; set; }

        /// <summary>The promo code as typed, spaces and all.</summary>
        public string PromoCode { get; set; }
    }
}

namespace Acme.OrderDesk.Business
{
    /// <summary>An order as the entry page has it when Submit is clicked.</summary>
    public sealed class OrderDraft
    {
        public OrderRequest Request { get; set; }

        /// <summary>The notes as typed, spaces and all.</summary>
        public string Notes { get; set; }
    }
}

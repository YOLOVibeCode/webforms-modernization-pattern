namespace Acme.OrderDesk.Business
{
    /// <summary>ENTRY-5, ENTRY-6 and ENTRY-8: adding a line to the order being entered and removing one.</summary>
    public interface ICartEditor
    {
        /// <summary>The product and the quantity as the page has them: the drop-down's value and the text typed.</summary>
        CartChange Add(Cart cart, string productId, string quantity);

        Cart Remove(Cart cart, int lineIndex);
    }
}

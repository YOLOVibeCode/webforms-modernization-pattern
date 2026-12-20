namespace Acme.OrderDesk.Business
{
    /// <summary>ENTRY-17, with Calculate's copy of ENTRY-9 to ENTRY-11.</summary>
    public interface IOrderQuotes
    {
        OrderQuote Quote(OrderRequest request);
    }
}

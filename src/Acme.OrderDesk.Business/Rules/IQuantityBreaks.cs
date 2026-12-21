namespace Acme.OrderDesk.Business
{
    /// <summary>ENTRY-6: the quantity break of a line and its total.</summary>
    public interface IQuantityBreaks
    {
        PricedLine Price(string category, int quantity, decimal unitPrice);
    }
}

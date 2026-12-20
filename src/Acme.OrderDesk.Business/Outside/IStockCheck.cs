namespace Acme.OrderDesk.Business
{
    /// <summary>The units of a product in stock now.</summary>
    public interface IStockCheck
    {
        int UnitsInStock(int productId);
    }
}

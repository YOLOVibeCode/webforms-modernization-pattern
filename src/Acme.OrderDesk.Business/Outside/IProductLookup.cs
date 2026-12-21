namespace Acme.OrderDesk.Business
{
    /// <summary>One product, by its id.</summary>
    public interface IProductLookup
    {
        Product Find(int productId);
    }
}

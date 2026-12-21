namespace Acme.OrderDesk.Business
{
    /// <summary>Submit's copy of ENTRY-9 to ENTRY-11: the figures an order is saved with.</summary>
    public interface ISavedOrderPricing
    {
        OrderPricing Price(OrderRequest request, Customer customer);
    }
}

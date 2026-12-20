namespace Acme.OrderDesk.Business
{
    /// <summary>Saves a new order: the order, then each line and the units it takes out of stock. Returns the order's id.</summary>
    public interface INewOrders
    {
        long Save(NewOrder order);
    }
}

namespace Acme.OrderDesk.Business
{
    /// <summary>How many orders a customer has that were not cancelled.</summary>
    public interface IOrderHistory
    {
        int CountNotCancelled(int customerId);
    }
}

namespace Acme.OrderDesk.Business
{
    /// <summary>One customer, by its id.</summary>
    public interface ICustomerLookup
    {
        Customer Find(int customerId);
    }
}

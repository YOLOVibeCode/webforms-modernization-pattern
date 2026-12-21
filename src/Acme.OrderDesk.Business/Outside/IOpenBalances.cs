namespace Acme.OrderDesk.Business
{
    /// <summary>A customer's open balance: the total of their orders whose status is one of <see cref="OrderStatus.Open"/>.</summary>
    public interface IOpenBalances
    {
        decimal OpenBalance(int customerId);
    }
}

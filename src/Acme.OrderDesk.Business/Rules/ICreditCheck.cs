namespace Acme.OrderDesk.Business
{
    /// <summary>ENTRY-13: whether an order puts a customer over the credit limit.</summary>
    public interface ICreditCheck
    {
        CreditDecision Check(int customerId, decimal creditLimit, decimal orderTotal);
    }
}

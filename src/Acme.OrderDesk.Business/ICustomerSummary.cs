namespace Acme.OrderDesk.Business
{
    /// <summary>ENTRY-3 and ENTRY-4: what the page shows when a customer is chosen.</summary>
    public interface ICustomerSummary
    {
        CustomerSummary For(int customerId);
    }
}

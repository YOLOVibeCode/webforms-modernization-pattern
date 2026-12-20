namespace Acme.OrderDesk.Business
{
    /// <summary>ENTRY-9, the tier discount: what a customer's tier takes off the merchandise that may be discounted.</summary>
    public interface ITierDiscounts
    {
        decimal For(string tier, decimal discountable);
    }
}

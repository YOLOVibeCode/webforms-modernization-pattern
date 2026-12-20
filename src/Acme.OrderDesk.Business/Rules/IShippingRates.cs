namespace Acme.OrderDesk.Business
{
    /// <summary>ENTRY-10: what shipping costs.</summary>
    public interface IShippingRates
    {
        decimal Charge(double weight, decimal net, bool freeShipping, bool rush, string state);
    }
}

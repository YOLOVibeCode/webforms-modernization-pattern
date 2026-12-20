namespace Acme.OrderDesk.Business
{
    /// <summary>The stock setting: below how many units a product is running low.</summary>
    public interface IStockSettings
    {
        int LowStockThreshold { get; }
    }
}

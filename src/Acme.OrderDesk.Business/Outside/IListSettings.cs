namespace Acme.OrderDesk.Business
{
    /// <summary>The order list's setting: after how many days a new order is stale.</summary>
    public interface IListSettings
    {
        int StaleAfterDays { get; }
    }
}

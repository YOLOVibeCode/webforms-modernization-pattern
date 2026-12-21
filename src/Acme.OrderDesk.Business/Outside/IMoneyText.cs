namespace Acme.OrderDesk.Business
{
    /// <summary>An amount written the way the site writes money.</summary>
    public interface IMoneyText
    {
        string Format(decimal amount);
    }
}

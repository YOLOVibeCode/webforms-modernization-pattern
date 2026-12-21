namespace Acme.OrderDesk.Business
{
    /// <summary>A percentage of an amount of money, in whole cents, the way Acme works it out.</summary>
    public interface IPercentages
    {
        decimal PercentOf(decimal amount, decimal percent);
    }
}

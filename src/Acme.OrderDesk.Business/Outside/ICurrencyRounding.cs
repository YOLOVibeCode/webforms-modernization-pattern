namespace Acme.OrderDesk.Business
{
    /// <summary>Rounds an amount of money to whole cents, the way Acme rounds money.</summary>
    public interface ICurrencyRounding
    {
        decimal RoundCurrency(decimal amount);
    }
}

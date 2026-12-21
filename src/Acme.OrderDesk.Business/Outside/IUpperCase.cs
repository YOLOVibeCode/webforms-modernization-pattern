namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// The site culture's upper case. Which letters have one is the platform's business, and
    /// .NET Framework and .NET 10 do not agree on it.
    /// </summary>
    public interface IUpperCase
    {
        string ToUpper(string text);
    }
}

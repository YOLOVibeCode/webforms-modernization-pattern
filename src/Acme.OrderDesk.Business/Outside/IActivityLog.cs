namespace Acme.OrderDesk.Business
{
    /// <summary>Records what was done, in the site's log.</summary>
    public interface IActivityLog
    {
        void Info(string message);
    }
}

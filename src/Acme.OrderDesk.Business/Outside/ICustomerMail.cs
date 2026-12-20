namespace Acme.OrderDesk.Business
{
    /// <summary>Sends a customer an HTML e-mail. A failure to send throws.</summary>
    public interface ICustomerMail
    {
        void Send(string to, string subject, string htmlBody);
    }
}

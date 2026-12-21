using Acme.Common;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>The site's mail, sent by <see cref="Mailer"/>, which also logs what it sent or skipped.</summary>
    public sealed class SiteMail : ICustomerMail
    {
        public void Send(string to, string subject, string htmlBody)
        {
            Mailer.Send(to, subject, htmlBody);
        }
    }
}

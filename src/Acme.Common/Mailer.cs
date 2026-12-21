using System.IO;
using System.Net.Mail;

namespace Acme.Common
{
    /// <summary>
    /// Sends HTML e-mail. When "Mail.PickupDirectory" is set the message is written there as an .eml
    /// file (how the mail server on the intranet picks it up); otherwise it goes to "Mail.Host".
    /// </summary>
    public static class Mailer
    {
        public static void Send(string to, string subject, string htmlBody)
        {
            if (!AppConfig.GetBool("Mail.Enabled", true))
            {
                Log.Info("Mail is disabled; skipped '" + subject + "' to " + to);
                return;
            }

            using (MailMessage message = new MailMessage(AppConfig.Get("Mail.From", "orders@acme-supply.example"), to))
            {
                message.Subject = subject;
                message.Body = htmlBody;
                message.IsBodyHtml = true;

                using (SmtpClient client = new SmtpClient())
                {
                    string pickup = AppConfig.Get("Mail.PickupDirectory", "");
                    if (pickup != "")
                    {
                        string directory = PathUtil.Resolve(pickup);
                        Directory.CreateDirectory(directory);
                        client.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
                        client.PickupDirectoryLocation = directory;
                    }
                    else
                    {
                        client.Host = AppConfig.Get("Mail.Host", "localhost");
                    }
#if NETFRAMEWORK
                    client.Send(message);
#else
                    PickupFile.Send(client, message);
#endif
                }
            }

            Log.Info("Mailed '" + subject + "' to " + to);
        }
    }
}

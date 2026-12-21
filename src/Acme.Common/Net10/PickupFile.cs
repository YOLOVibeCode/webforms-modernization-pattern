using System;
using System.IO;
using System.Net.Mail;
using System.Text;

namespace Acme.Common
{
    /// <summary>
    /// Writes a message to a pickup folder the way .NET Framework does. .NET Framework writes the
    /// message as SMTP sends it: a dot that starts a line is doubled (RFC 5321, 4.5.2), and a mail
    /// server takes the first dot off again. .NET 10 writes the message as it is, so it is doubled
    /// here, and both builds write the same file.
    /// </summary>
    internal static class PickupFile
    {
        /// <summary>
        /// Sends the message with the client. For a pickup folder it is written in a folder of its own
        /// inside it first and moved in when it is ready, so that a mail server watching the folder
        /// never sees a file whose dots are not doubled yet.
        /// </summary>
        public static void Send(SmtpClient client, MailMessage message)
        {
            if (client.DeliveryMethod != SmtpDeliveryMethod.SpecifiedPickupDirectory)
            {
                client.Send(message);
                return;
            }

            string pickup = client.PickupDirectoryLocation;
            string staging = Path.Combine(pickup, ".staging-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            try
            {
                client.PickupDirectoryLocation = staging;
                client.Send(message);
                foreach (string file in Directory.GetFiles(staging))
                {
                    string text = File.ReadAllText(file, Encoding.Latin1);
                    File.WriteAllText(file, text.Replace("\r\n.", "\r\n.."), Encoding.Latin1);
                    File.Move(file, Path.Combine(pickup, Path.GetFileName(file)));
                }
            }
            finally
            {
                Directory.Delete(staging, true);
            }
        }
    }
}

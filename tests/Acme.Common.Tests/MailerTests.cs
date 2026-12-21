using System;
using System.IO;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    public class MailerTests : IDisposable
    {
        private readonly TempFolder _pickup = new TempFolder();
        private readonly TempFolder _logs = new TempFolder();
        private readonly AppSettingScope _settings = new AppSettingScope();
        private readonly CultureScope _culture = new CultureScope("en-US");

        public MailerTests()
        {
            _settings.Set("Mail.PickupDirectory", _pickup.Path);
            _settings.Set("Log.Directory", _logs.Path);
        }

        public void Dispose()
        {
            _culture.Dispose();
            _settings.Dispose();
            _pickup.Dispose();
            _logs.Dispose();
        }

        // The one line of a message file that changes from run to run is the Date header.
        private string ReadTheOnlyMessage(string name)
        {
            string[] files = Directory.GetFiles(_pickup.Path);
            Assert.Single(files);
            Assert.Equal(".eml", Path.GetExtension(files[0]));
            string text = File.ReadAllText(files[0], Encoding.ASCII);
            Recorded.Save(name, text);
            return Regex.Replace(text, @"(?m)^Date: .*\r$", "Date: (when it was sent)\r");
        }

        private string LogText()
        {
            string[] files = Directory.GetFiles(_logs.Path);
            return files.Length == 0 ? "" : File.ReadAllText(files[0]);
        }

        // A message shaped like the order confirmation the site sends: long enough to be wrapped,
        // with attributes whose "=" has to be escaped.
        [Fact]
        public void Send_writes_the_message_to_the_pickup_folder_as_an_eml_file()
        {
            Mailer.Send("pat@customer.example", "Order SO-202612-0008 received",
                "<p>Hello Baker & Sons Hardware,</p><p>Thank you for order <b>SO-202612-0008</b>.</p>" +
                "<table border=\"1\" cellpadding=\"4\"><tr><th>Item</th><th>Qty</th><th>Line total</th></tr>" +
                "<tr><td>HW-1001 Hex Bolt 1/2 in (box of 100)</td><td>20</td><td>$237.50</td></tr></table>" +
                "<p>Total: <b>$278.33</b></p>");

            string expected =
                "X-Sender: orders@acme-supply.example\r\n" +
                "X-Receiver: pat@customer.example\r\n" +
                "MIME-Version: 1.0\r\n" +
                "From: orders@acme-supply.example\r\n" +
                "To: pat@customer.example\r\n" +
                "Date: (when it was sent)\r\n" +
                "Subject: Order SO-202612-0008 received\r\n" +
                "Content-Type: text/html; charset=us-ascii\r\n" +
                "Content-Transfer-Encoding: quoted-printable\r\n" +
                "\r\n" +
                "<p>Hello Baker & Sons Hardware,</p><p>Thank you for order <b>SO-2=\r\n" +
                "02612-0008</b>.</p><table border=3D\"1\" cellpadding=3D\"4\"><tr><th>=\r\n" +
                "Item</th><th>Qty</th><th>Line total</th></tr><tr><td>HW-1001 Hex =\r\n" +
                "Bolt 1/2 in (box of 100)</td><td>20</td><td>$237.50</td></tr></ta=\r\n" +
                "ble><p>Total: <b>$278.33</b></p>\r\n";
            Recorded.Equal(expected, ReadTheOnlyMessage("mail-plain.eml"), "mail-plain.masked.eml");
        }

        // The file holds the message the way SMTP sends it: a dot that starts a line is doubled
        // (RFC 5321, 4.5.2), and a mail server takes the first dot off again. .NET Framework does it as
        // it writes the file. .NET 10 does not, so Mailer does it there, and both write the same file.
        // A long line is wrapped after 65 characters, so whether a dot starts a line depends on
        // everything before it in the body, such as how long a time is.
        [Fact]
        public void A_dot_that_starts_a_line_is_doubled()
        {
            Mailer.Send("pat@customer.example", "A wrapped line", new string('x', 65) + ".99</td>");

            string message = ReadTheOnlyMessage("mail-dot.eml");
            string body = message.Substring(message.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);
            Assert.Equal(new string('x', 65) + "=\r\n..99</td>\r\n", body);
        }

        // On .NET 10 the message is written in a folder of its own first, so that no mail server sees
        // the file before its dots are doubled. Nothing of that is left behind.
        [Fact]
        public void Nothing_but_the_message_is_left_in_the_pickup_folder()
        {
            Mailer.Send("pat@customer.example", "Hello", "<p>Hello.</p>");

            Assert.Single(Directory.GetFiles(_pickup.Path, "*.eml"));
            Assert.Empty(Directory.GetDirectories(_pickup.Path));
        }

        [Fact]
        public void Send_encodes_text_that_is_not_ASCII()
        {
            Mailer.Send("pat@customer.example", "Caf\u00E9 Royale: order shipped",
                "<p>Shipped to Caf\u00E9 Royale. Balance: \u20AC0.</p>");

            string expected =
                "X-Sender: orders@acme-supply.example\r\n" +
                "X-Receiver: pat@customer.example\r\n" +
                "MIME-Version: 1.0\r\n" +
                "From: orders@acme-supply.example\r\n" +
                "To: pat@customer.example\r\n" +
                "Date: (when it was sent)\r\n" +
                "Subject: =?utf-8?B?Q2Fmw6kgUm95YWxlOiBvcmRlciBzaGlwcGVk?=\r\n" +
                "Content-Type: text/html; charset=utf-8\r\n" +
                "Content-Transfer-Encoding: base64\r\n" +
                "\r\n" +
                "PHA+U2hpcHBlZCB0byBDYWbDqSBSb3lhbGUuIEJhbGFuY2U6IOKCrDAuPC9wPg==\r\n";
            Recorded.Equal(expected, ReadTheOnlyMessage("mail-unicode.eml"), "mail-unicode.masked.eml");
        }

        [Fact]
        public void Send_uses_the_configured_sender()
        {
            _settings.Set("Mail.From", "billing@acme-supply.example");

            Mailer.Send("pat@customer.example", "Statement", "<p>Attached.</p>");

            string text = ReadTheOnlyMessage("mail-sender.eml");
            Assert.Contains("X-Sender: billing@acme-supply.example\r\n", text);
            Assert.Contains("From: billing@acme-supply.example\r\n", text);
        }

        [Fact]
        public void Send_notes_the_message_in_the_log()
        {
            Mailer.Send("pat@customer.example", "Order SO-202612-0008 received", "<p>Thank you.</p>");

            Assert.EndsWith(": Mailed 'Order SO-202612-0008 received' to pat@customer.example\r\n", LogText());
        }

        [Fact]
        public void Send_creates_the_pickup_folder_when_it_does_not_exist()
        {
            string nested = Path.Combine(_pickup.Path, "outbox");
            _settings.Set("Mail.PickupDirectory", nested);

            Mailer.Send("pat@customer.example", "Hello", "<p>Hello.</p>");

            Assert.Single(Directory.GetFiles(nested, "*.eml"));
        }

        [Fact]
        public void When_mail_is_turned_off_nothing_is_written_and_the_log_says_so()
        {
            _settings.Set("Mail.Enabled", "false");

            Mailer.Send("pat@customer.example", "Order SO-202612-0008 received", "<p>Thank you.</p>");

            Assert.Empty(Directory.GetFiles(_pickup.Path));
            Assert.EndsWith(": Mail is disabled; skipped 'Order SO-202612-0008 received' to pat@customer.example\r\n", LogText());
        }

        [Fact]
        public void An_address_that_is_not_an_address_is_refused()
        {
            Assert.Throws<FormatException>(() => Mailer.Send("not an address", "Hello", "<p>Hello.</p>"));
            Assert.Throws<ArgumentNullException>(() => Mailer.Send(null, "Hello", "<p>Hello.</p>"));
            Assert.Empty(Directory.GetFiles(_pickup.Path));
        }

        [Fact]
        public void Without_a_pickup_folder_the_message_goes_to_the_mail_host_and_a_failure_reaches_the_caller()
        {
            _settings.Set("Mail.PickupDirectory", "");
            _settings.Set("Mail.Host", "127.0.0.1");           // nothing listens for mail on this machine

            Assert.Throws<SmtpException>(() => Mailer.Send("pat@customer.example", "Hello", "<p>Hello.</p>"));
            Assert.DoesNotContain("Mailed", LogText());
        }
    }
}

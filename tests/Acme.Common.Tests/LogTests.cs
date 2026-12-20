using System;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Acme.Testing;
using Xunit;
#if NETFRAMEWORK
using System.Web;
using System.Web.SessionState;
#endif

namespace Acme.Common.Tests
{
    public class LogTests : IDisposable
    {
        private readonly TempFolder _folder = new TempFolder();
        private readonly AppSettingScope _settings = new AppSettingScope();
        private readonly CultureScope _culture = new CultureScope("en-US");

        public LogTests()
        {
            _settings.Set("Log.Directory", _folder.Path);
        }

        public void Dispose()
        {
            _culture.Dispose();
            _settings.Dispose();
            _folder.Dispose();
        }

        // The log reads the clock itself, so a test brackets the call and accepts either minute.
        private string[] Lines(DateTime before, DateTime after, string rest)
        {
            return new[]
            {
                before.ToString("M/d/yyyy h:mm tt", CultureInfo.InvariantCulture) + rest,
                after.ToString("M/d/yyyy h:mm tt", CultureInfo.InvariantCulture) + rest
            };
        }

        private string ReadTheOnlyFile(DateTime before, DateTime after)
        {
            string[] files = Directory.GetFiles(_folder.Path);
            Assert.Single(files);
            Assert.Contains(Path.GetFileName(files[0]), new[]
            {
                before.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log",
                after.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log"
            });
            return File.ReadAllText(files[0], Encoding.UTF8);
        }

        [Fact]
        public void Info_appends_one_line_to_a_file_named_for_today()
        {
            DateTime before = DateTime.Now;
            Log.Info("Order SO-202612-0008 saved");
            DateTime after = DateTime.Now;

            string text = ReadTheOnlyFile(before, after);
            Assert.Contains(text, Lines(before, after, " [INFO] " + Environment.UserName + ": Order SO-202612-0008 saved\r\n"));
        }

        [Fact]
        public void Warn_and_Error_write_their_own_level()
        {
            DateTime before = DateTime.Now;
            Log.Warn("Stock is low");
            Log.Error("Shipping e-mail failed", new InvalidOperationException("The mail server said no."));
            DateTime after = DateTime.Now;

            string user = Environment.UserName;
            string[] lines = ReadTheOnlyFile(before, after).Split(new[] { "\r\n" }, StringSplitOptions.None);
            Assert.Equal(3, lines.Length);
            Assert.Contains(lines[0], Lines(before, after, " [WARN] " + user + ": Stock is low"));
            Assert.Contains(lines[1], Lines(before, after,
                " [ERROR] " + user + ": Shipping e-mail failed :: System.InvalidOperationException: The mail server said no."));
            Assert.Equal("", lines[2]);
        }

#if NETFRAMEWORK
        [Fact]
        public void Error_writes_an_inner_exception_on_the_same_line_as_the_outer_one()
        {
            Exception inner = new ArgumentException("The address is empty.");

            DateTime before = DateTime.Now;
            Log.Error("Shipping e-mail failed", new InvalidOperationException("The mail could not be sent.", inner));
            DateTime after = DateTime.Now;

            Assert.Contains(ReadTheOnlyFile(before, after), Lines(before, after,
                " [ERROR] " + Environment.UserName + ": Shipping e-mail failed :: "
                + "System.InvalidOperationException: The mail could not be sent. ---> System.ArgumentException: The address is empty.\r\n"
                + "   --- End of inner exception stack trace ---\r\n"));
        }
#else
        // An approved difference (docs/modernization/behavior-changes.md, 1): on .NET 10 the log writes
        // an exception the way .NET 10 writes it, and .NET 10 starts a new line for an inner exception.
        [Fact]
        public void Error_writes_an_inner_exception_on_the_line_after_the_outer_one()
        {
            Exception inner = new ArgumentException("The address is empty.");

            DateTime before = DateTime.Now;
            Log.Error("Shipping e-mail failed", new InvalidOperationException("The mail could not be sent.", inner));
            DateTime after = DateTime.Now;

            Assert.Contains(ReadTheOnlyFile(before, after), Lines(before, after,
                " [ERROR] " + Environment.UserName + ": Shipping e-mail failed :: "
                + "System.InvalidOperationException: The mail could not be sent.\r\n"
                + " ---> System.ArgumentException: The address is empty.\r\n"
                + "   --- End of inner exception stack trace ---\r\n"));
        }
#endif

        [Fact]
        public void Error_writes_a_thrown_exception_with_where_it_was_thrown_on_the_next_line()
        {
            Exception thrown = null;
            try { Fail(); } catch (InvalidOperationException ex) { thrown = ex; }

            DateTime before = DateTime.Now;
            Log.Error("Shipping e-mail failed", thrown);
            DateTime after = DateTime.Now;

            string text = ReadTheOnlyFile(before, after);
            string[] starts = Lines(before, after,
                " [ERROR] " + Environment.UserName + ": Shipping e-mail failed :: System.InvalidOperationException: The mail server said no.\r\n"
                + "   at Acme.Common.Tests.LogTests.Fail()");
            Assert.True(text.StartsWith(starts[0], StringComparison.Ordinal) || text.StartsWith(starts[1], StringComparison.Ordinal), text);
            Assert.EndsWith("\r\n", text);
            Assert.DoesNotContain("\n", text.Replace("\r\n", ""));     // every line of the entry ends in CR LF
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Fail()
        {
            throw new InvalidOperationException("The mail server said no.");
        }

        // An exception that holds several others writes its own list of them. The two runtimes write
        // that list differently, and on .NET 10 the log shows .NET 10's (an approved difference:
        // docs/modernization/behavior-changes.md, 1).
        [Fact]
        public void Error_writes_an_exception_that_holds_several_others()
        {
            Exception several = new AggregateException(new InvalidOperationException("The mail server said no."), new ArgumentException("The address is empty."));

            DateTime before = DateTime.Now;
            Log.Error("Shipping e-mail failed", several);
            DateTime after = DateTime.Now;

            string text = ReadTheOnlyFile(before, after);
            string entry = text.Substring(text.IndexOf(" :: ", StringComparison.Ordinal) + 4);
#if NETFRAMEWORK
            // the message, the first one, then every one again, numbered from 0
            string expected =
                "System.AggregateException: One or more errors occurred. ---> System.InvalidOperationException: The mail server said no.\r\n"
                + "   --- End of inner exception stack trace ---\r\n"
                + "---> (Inner Exception #0) System.InvalidOperationException: The mail server said no.<---\r\n"
                + "\r\n"
                + "---> (Inner Exception #1) System.ArgumentException: The address is empty.<---\r\n"
                + "\r\n";
#else
            // the message with every inner message added to it, the first one, then the others, numbered from 1
            string expected =
                "System.AggregateException: One or more errors occurred. (The mail server said no.) (The address is empty.)\r\n"
                + " ---> System.InvalidOperationException: The mail server said no.\r\n"
                + "   --- End of inner exception stack trace ---\r\n"
                + " ---> (Inner Exception #1) System.ArgumentException: The address is empty.<---\r\n"
                + "\r\n";
#endif
            Recorded.Equal(expected, entry, "log.several-exceptions.txt");
        }

        [Fact]
        public void A_missing_message_or_exception_leaves_its_place_empty()
        {
            DateTime before = DateTime.Now;
            Log.Info(null);
            Log.Error("Something failed", null);
            DateTime after = DateTime.Now;

            string user = Environment.UserName;
            string[] lines = ReadTheOnlyFile(before, after).Split(new[] { "\r\n" }, StringSplitOptions.None);
            Assert.Contains(lines[0], Lines(before, after, " [INFO] " + user + ": "));
            Assert.Contains(lines[1], Lines(before, after, " [ERROR] " + user + ": Something failed :: "));
        }

        [Fact]
        public void The_file_is_UTF8_without_a_byte_order_mark()
        {
            Log.Info("Caf\u00E9");

            byte[] bytes = File.ReadAllBytes(Directory.GetFiles(_folder.Path)[0]);
            string tail = BitConverter.ToString(bytes, bytes.Length - 7);

            Assert.Equal("43-61-66-C3-A9-0D-0A", tail);        // C a f e-acute CR LF
            Assert.NotEqual(0xEF, bytes[0]);
        }

        [Fact]
        public void Directory_is_the_configured_folder()
        {
            Assert.Equal(_folder.Path, Log.Directory);
        }

        [Fact]
        public void Directory_defaults_to_App_Data_logs_under_the_program_folder()
        {
            _settings.Set("Log.Directory", null);

            Assert.Equal(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "logs"), Log.Directory);
        }

        [Fact]
        public void The_folder_is_created_when_it_does_not_exist()
        {
            string nested = Path.Combine(_folder.Path, "year", "month");
            _settings.Set("Log.Directory", nested);

            Log.Info("first line");

            Assert.Single(Directory.GetFiles(nested));
        }

        [Fact]
        public void A_log_that_cannot_be_written_does_not_fail_the_caller()
        {
            string blocker = _folder.File("not-a-folder");
            File.WriteAllText(blocker, "a file where the log folder should be");
            _settings.Set("Log.Directory", blocker);

            Log.Info("this line is lost");
            Log.Error("and so is this one", new Exception("ignored"));

            Assert.Equal("a file where the log folder should be", File.ReadAllText(blocker));
        }

#if NETFRAMEWORK
        [Fact]
        public void Inside_a_web_request_the_line_carries_the_role_from_the_session()
        {
            HttpContext saved = HttpContext.Current;
            try
            {
                HttpContext context = new HttpContext(
                    new HttpRequest("", "http://localhost/OrderEntry.aspx", ""),
                    new HttpResponse(new StringWriter()));
                SessionStateUtility.AddHttpSessionStateToContext(context, new HttpSessionStateContainer(
                    "session-1", new SessionStateItemCollection(), new HttpStaticObjectsCollection(), 30, true,
                    HttpCookieMode.UseCookies, SessionStateMode.InProc, false));
                context.Session["Role"] = "Manager";
                HttpContext.Current = context;

                DateTime before = DateTime.Now;
                Log.Info("Order SO-202612-0008 approved");
                DateTime after = DateTime.Now;

                Assert.Contains(ReadTheOnlyFile(before, after), Lines(before, after, " [INFO] Manager: Order SO-202612-0008 approved\r\n"));
            }
            finally
            {
                HttpContext.Current = saved;
            }
        }

        [Fact]
        public void Inside_a_web_request_without_a_role_the_line_carries_the_account_the_program_runs_as()
        {
            HttpContext saved = HttpContext.Current;
            try
            {
                HttpContext.Current = new HttpContext(
                    new HttpRequest("", "http://localhost/Default.aspx", ""),
                    new HttpResponse(new StringWriter()));

                DateTime before = DateTime.Now;
                Log.Info("OrderDesk started");
                DateTime after = DateTime.Now;

                Assert.Contains(ReadTheOnlyFile(before, after), Lines(before, after, " [INFO] " + Environment.UserName + ": OrderDesk started\r\n"));
            }
            finally
            {
                HttpContext.Current = saved;
            }
        }
#else
        // The same two facts on .NET 10, where the host tells the log who the request is for.
        private sealed class SignedIn : ICurrentUser
        {
            public SignedIn(string role) { Name = role; }
            public string Name { get; private set; }
        }

        [Fact]
        public void Inside_a_web_request_the_line_carries_the_role_from_the_session()
        {
            ICurrentUser saved = HostServices.CurrentUser;
            try
            {
                HostServices.CurrentUser = new SignedIn("Manager");

                DateTime before = DateTime.Now;
                Log.Info("Order SO-202612-0008 approved");
                DateTime after = DateTime.Now;

                Assert.Contains(ReadTheOnlyFile(before, after), Lines(before, after, " [INFO] Manager: Order SO-202612-0008 approved\r\n"));
            }
            finally
            {
                HostServices.CurrentUser = saved;
            }
        }

        [Fact]
        public void Inside_a_web_request_without_a_role_the_line_carries_the_account_the_program_runs_as()
        {
            ICurrentUser saved = HostServices.CurrentUser;
            try
            {
                HostServices.CurrentUser = new SignedIn(null);

                DateTime before = DateTime.Now;
                Log.Info("OrderDesk started");
                DateTime after = DateTime.Now;

                Assert.Contains(ReadTheOnlyFile(before, after), Lines(before, after, " [INFO] " + Environment.UserName + ": OrderDesk started\r\n"));
            }
            finally
            {
                HostServices.CurrentUser = saved;
            }
        }

        [Fact]
        public void Inside_a_web_application_the_default_folder_is_under_the_application_root()
        {
            IApplicationRoot saved = HostServices.ApplicationRoot;
            try
            {
                _settings.Set("Log.Directory", null);
                HostServices.ApplicationRoot = new Site(_folder.Path);

                Assert.Equal(Path.Combine(_folder.Path, "App_Data", "logs"), Log.Directory);
            }
            finally
            {
                HostServices.ApplicationRoot = saved;
            }
        }

        private sealed class Site : IApplicationRoot
        {
            public Site(string folder) { Path = folder; }
            public string Path { get; private set; }
        }
#endif
    }
}

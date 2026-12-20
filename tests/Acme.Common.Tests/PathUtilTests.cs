using System;
using System.IO;
using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    /// <summary>
    /// PathUtil outside a web request. Inside a request it asks the web server, which the smoke test
    /// covers: the site's log and mail folders are "~/" paths.
    /// </summary>
    public class PathUtilTests
    {
        private static readonly string Base = AppDomain.CurrentDomain.BaseDirectory;

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("logs")]
        [InlineData("some/relative/folder")]
        [InlineData("/var/log/acme")]
        [InlineData(@"C:\Logs\Acme")]
        [InlineData(@"\\server\share\logs")]
        [InlineData("a~b")]
        [InlineData("logs|archive")]                           // not looked at, so not refused either
        public void Resolve_leaves_a_path_that_does_not_start_with_a_tilde_alone(string path)
        {
            Assert.Equal(path, PathUtil.Resolve(path));
        }

        [Fact]
        public void Resolve_puts_a_tilde_path_under_the_folder_the_program_runs_from()
        {
            Assert.Equal(Path.Combine(Base, "App_Data", "logs"), PathUtil.Resolve("~/App_Data/logs"));
            Assert.Equal(Path.Combine(Base, "logs"), PathUtil.Resolve("~/logs"));
        }

        [Fact]
        public void Resolve_accepts_a_tilde_without_a_slash()
        {
            Assert.Equal(Path.Combine(Base, "logs"), PathUtil.Resolve("~logs"));
            Assert.Equal(Path.Combine(Base, "logs"), PathUtil.Resolve("~~//logs"));
        }

        [Fact]
        public void Resolve_returns_the_program_folder_for_a_bare_tilde()
        {
            Assert.Equal(Base, PathUtil.Resolve("~"));
            Assert.Equal(Base, PathUtil.Resolve("~/"));
        }

        // "Starts with" follows the culture's rules for comparing text, and to those rules some
        // characters are not there at all: a soft hyphen is one, a zero-width space is not.
        [Fact]
        public void Resolve_looks_past_a_soft_hyphen_before_the_tilde_but_not_past_a_zero_width_space()
        {
            using (new CultureScope("en-US"))
            {
                Assert.Equal(Path.Combine(Base, "\u00AD~", "logs"), PathUtil.Resolve("\u00AD~/logs"));
                Assert.Equal("\u200B~/logs", PathUtil.Resolve("\u200B~/logs"));
            }
        }

        // Combining the path with the program folder refuses the characters Windows does not allow in
        // a path: the double quote, the angle brackets, the bar and the control characters.
        [Theory]
        [InlineData("~/a|b")]
        [InlineData("~/a<b")]
        [InlineData("~/a>b")]
        [InlineData("~/a\"b")]
        [InlineData("~/a\tb")]
        [InlineData("~/a\u0001b")]
        [InlineData("~/a\u001Fb")]
        [InlineData("~/a\0b")]
        public void Resolve_refuses_a_tilde_path_that_holds_a_character_a_path_may_not_hold(string path)
        {
            ArgumentException refused = Assert.Throws<ArgumentException>(() => PathUtil.Resolve(path));

            Assert.Equal("Illegal characters in path.", refused.Message);
            Assert.Null(refused.ParamName);
        }

        // The wildcards and a colon are not among them. (A colon as the second character would make
        // the rest a path of its own on Windows, "a:b" being drive A.)
        [Theory]
        [InlineData("~/ab*c", "ab*c")]
        [InlineData("~/ab?c", "ab?c")]
        [InlineData("~/ab:c", "ab:c")]
        [InlineData("~/ab c.", "ab c.")]
        [InlineData("~/ab\u007Fc", "ab\u007Fc")]
        public void Resolve_lets_every_other_character_through(string path, string name)
        {
            Assert.Equal(Base + name, PathUtil.Resolve(path));
        }

        [Fact]
        public void Resolve_does_not_tidy_the_path()
        {
            Assert.Equal(Path.Combine(Base, "a", "..", "b"), PathUtil.Resolve("~/a/../b"));
        }

        [Fact]
        public void The_program_folder_ends_with_a_separator()
        {
            Assert.EndsWith(Path.DirectorySeparatorChar.ToString(), Base);
        }

#if !NETFRAMEWORK
        // .NET 10 has no web server to ask: the host names the folder "~" stands for.
        private sealed class Site : IApplicationRoot
        {
            public Site(string folder) { Path = folder; }
            public string Path { get; private set; }
        }

        [Theory]
        [InlineData("~/App_Data/logs", "App_Data", "logs")]
        [InlineData("~/App_Data/mail", "App_Data", "mail")]
        [InlineData("~logs", "logs", "")]
        [InlineData("~", "", "")]
        public void Inside_a_web_application_a_tilde_path_is_under_the_folder_the_host_names(string path, string first, string second)
        {
            IApplicationRoot saved = HostServices.ApplicationRoot;
            try
            {
                using (TempFolder site = new TempFolder())
                {
                    HostServices.ApplicationRoot = new Site(site.Path);

                    Assert.Equal(Path.Combine(site.Path, first, second), PathUtil.Resolve(path));
                }
            }
            finally
            {
                HostServices.ApplicationRoot = saved;
            }
        }

        [Fact]
        public void Inside_a_web_application_a_path_without_a_tilde_is_still_left_alone()
        {
            IApplicationRoot saved = HostServices.ApplicationRoot;
            try
            {
                HostServices.ApplicationRoot = new Site(Path.GetTempPath());

                Assert.Equal("logs", PathUtil.Resolve("logs"));
                Assert.Null(PathUtil.Resolve(null));
            }
            finally
            {
                HostServices.ApplicationRoot = saved;
            }
        }
#endif
    }
}

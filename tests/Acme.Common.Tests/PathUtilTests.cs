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
    }
}

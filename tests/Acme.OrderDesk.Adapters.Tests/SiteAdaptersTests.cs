using System;
using System.IO;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class SiteAdaptersTests : SeededDatabase
    {
        [Fact]
        public void The_clock_is_the_server_s()
        {
            DateTime before = DateTime.Now;
            DateTime now = ((IClock)new SystemClock()).Now;

            Assert.InRange(now, before, DateTime.Now);
            Assert.Equal(DateTimeKind.Local, now.Kind);
        }

        [Fact]
        public void The_stale_limit_is_3_days_unless_set()
        {
            IListSettings settings = new ListSettings();
            Assert.Equal(3, settings.StaleAfterDays);

            Settings.Set("Orders.StaleAfterDays", "5");
            Assert.Equal(5, settings.StaleAfterDays);

            Settings.Set("Orders.StaleAfterDays", "five");
            Assert.Equal(3, settings.StaleAfterDays);
        }

        [Fact]
        public void A_failure_goes_to_the_site_s_log_with_its_exception()
        {
            ((IFailureLog)new SiteLog()).Error("Order search failed", new InvalidOperationException("boom"));

            string log = File.ReadAllText(Path.Combine(Folder.File("logs"), DateTime.Now.ToString("yyyyMMdd") + ".log"));
            Assert.Contains("[ERROR] ", log);
            Assert.Contains(": Order search failed :: System.InvalidOperationException: boom", log);
        }
    }
}

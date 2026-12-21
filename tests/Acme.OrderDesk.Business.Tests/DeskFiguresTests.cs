using System;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>DASH-1 to DASH-3. The examples are golden cases in dashboard.json, from the clock they kept.</summary>
    public class DeskFiguresTests
    {
        private readonly DashboardInMemory _store = new DashboardInMemory();
        private readonly FixedClock _clock = new FixedClock(new DateTime(2026, 12, 20, 23, 2, 40));

        private DeskFigures Read()
        {
            return new DeskFiguresReader(_store, _clock).Read();
        }

        [Fact]
        public void The_dashboard()
        {
            DeskFigures figures = Read();

            Assert.Equal(3, figures.OpenOrders);
            Assert.Equal(1, figures.OnHold);
            Assert.Equal(2402.75m, figures.MonthToDate);
            Assert.Equal(830.22m, figures.LastMonth);   // the cancelled order of November does not count
            Assert.Equal(189, Math.Round(figures.Change));   // "+189% vs last month"
        }

        [Fact]
        public void After_an_order_goes_on_credit_hold()
        {
            _store.Orders.Add(DashboardInMemory.Figure("HOLD", 20.45m, "2026-12-20 23:02:38"));

            DeskFigures figures = Read();

            Assert.Equal(3, figures.OpenOrders);
            Assert.Equal(2, figures.OnHold);
            Assert.Equal(2423.20m, figures.MonthToDate);
            Assert.Equal(192, Math.Round(figures.Change));
        }

        [Fact]
        public void After_approving_shipping_and_cancelling()
        {
            _store.Orders[4].Status = "APPROVED";
            _store.Orders[3].Status = "SHIPPED";
            _store.Orders[6].Status = "CANCELLED";

            DeskFigures figures = Read();

            Assert.Equal(2, figures.OpenOrders);
            Assert.Equal(0, figures.OnHold);
            Assert.Equal(1121.10m, figures.MonthToDate);
            Assert.Equal(35, Math.Round(figures.Change));
        }

        // The month boundaries and the trend, written from the code: a CI run cannot choose its date.
        [Fact]
        public void This_month_starts_at_midnight_on_the_first_and_last_month_is_the_calendar_month_before()
        {
            _store.Orders.Clear();
            _store.Orders.Add(DashboardInMemory.Figure("NEW", 1m, "2026-12-01 00:00:00"));
            _store.Orders.Add(DashboardInMemory.Figure("NEW", 10m, "2026-11-30 23:59:59"));
            _store.Orders.Add(DashboardInMemory.Figure("NEW", 100m, "2026-11-01 00:00:00"));
            _store.Orders.Add(DashboardInMemory.Figure("NEW", 1000m, "2026-10-31 23:59:59"));

            DeskFigures figures = Read();

            Assert.Equal(1m, figures.MonthToDate);
            Assert.Equal(110m, figures.LastMonth);
            Assert.Equal(4, figures.OpenOrders);   // the counts do not look at the date
        }

        [Fact]
        public void In_January_last_month_is_December_of_the_year_before()
        {
            _clock.Now = new DateTime(2027, 1, 5, 9, 0, 0);

            DeskFigures figures = Read();

            Assert.Equal(0m, figures.MonthToDate);
            Assert.Equal(2402.75m, figures.LastMonth);
            Assert.Equal(-100d, figures.Change);
        }

        [Fact]
        public void No_sales_last_month_gives_no_change()
        {
            _clock.Now = new DateTime(2027, 3, 5, 9, 0, 0);

            DeskFigures figures = Read();

            Assert.Equal(0m, figures.LastMonth);
            Assert.Equal(0d, figures.Change);
        }

        [Fact]
        public void Orders_in_the_future_count_in_this_month()
        {
            _store.Orders.Add(DashboardInMemory.Figure("NEW", 5m, "2027-02-01 00:00:00"));

            Assert.Equal(2407.75m, Read().MonthToDate);
        }
    }
}

using System;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>ENTRY-12.</summary>
    public class ShipDatesTests
    {
        private readonly IShipDates _dates = new ShipDates();

        private static DateTime At(int month, int day, int hour, int minute)
        {
            return new DateTime(2026, month, day, hour, minute, 34);
        }

        [Theory]
        // Captured by the golden cases, from the "clock" the HTTP suite keeps: the seeded orders and
        // the dates OrderDetail promised for them (order-detail.json, "Each seeded order").
        [InlineData(12, 11, 23, 2, false, 12, 14)]   // order 4, a Friday evening: Monday
        [InlineData(12, 14, 23, 2, false, 12, 15)]   // order 5, a Monday evening: Tuesday
        [InlineData(12, 18, 23, 2, false, 12, 21)]   // order 6, a Friday evening: Monday
        [InlineData(12, 19, 23, 2, false, 12, 21)]   // order 7, a Saturday: Monday
        // Calculate, the e-mail and OrderDetail all gave Monday, December 21 for an order of
        // Sunday 12/20/2026 11:02 PM, with and without rush (order-entry.json, "A complete
        // order, and what it changes elsewhere" and "When an order ships, with and without rush").
        [InlineData(12, 20, 23, 2, false, 12, 21)]
        [InlineData(12, 20, 23, 2, true, 12, 21)]
        public void The_dates_the_site_gave(int month, int day, int hour, int minute, bool rush, int shipMonth, int shipDay)
        {
            Assert.Equal(new DateTime(2026, shipMonth, shipDay), _dates.Promised(At(month, day, hour, minute), rush));
        }

        // The cutoffs, written from the code: a CI run happens at whatever time it happens, so the
        // HTTP suite cannot pin 2 PM or 4 PM. Monday 12/14/2026.
        [Theory]
        [InlineData(13, 59, false, 14)]
        [InlineData(14, 0, false, 15)]
        [InlineData(15, 59, true, 14)]
        [InlineData(16, 0, true, 15)]
        [InlineData(0, 0, false, 14)]
        public void Same_day_before_2_PM_or_4_PM_with_rush(int hour, int minute, bool rush, int shipDay)
        {
            Assert.Equal(new DateTime(2026, 12, shipDay), _dates.Promised(At(12, 14, hour, minute), rush));
        }

        [Theory]
        [InlineData(18, 14, 0, false, 21)]   // Friday after the cutoff
        [InlineData(19, 10, 0, false, 21)]   // Saturday morning
        [InlineData(20, 10, 0, true, 21)]    // Sunday morning, rush
        [InlineData(18, 13, 0, false, 18)]   // Friday before the cutoff
        public void Never_on_a_weekend(int day, int hour, int minute, bool rush, int shipDay)
        {
            Assert.Equal(new DateTime(2026, 12, shipDay), _dates.Promised(At(12, day, hour, minute), rush));
        }

        [Fact]
        public void The_date_has_no_time_of_day()
        {
            Assert.Equal(TimeSpan.Zero, _dates.Promised(At(12, 14, 9, 30), false).TimeOfDay);
        }
    }
}

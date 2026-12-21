using System;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>DETAIL-1 and DETAIL-2. The examples are golden cases in order-detail.json, from the clock they kept.</summary>
    public class OrderDetailsTests
    {
        private readonly RecordsInMemory _records = new RecordsInMemory();
        private readonly FixedClock _clock = new FixedClock(new DateTime(2026, 12, 20, 23, 2, 40));

        private OrderDetails Find(int orderId)
        {
            return new OrderDetailsReader(_records, new ShipDates(), _clock).Find(orderId);
        }

        [Fact]
        public void An_order_that_is_not_there()
        {
            Assert.Null(Find(999));
            Assert.Equal(new[] { "order 999" }, _records.Asked.ToArray());
        }

        [Fact]
        public void A_shipped_order_says_when_it_shipped()
        {
            OrderDetails details = Find(1);

            Assert.Equal(ShippingNote.Shipped, details.Note);
            Assert.Equal(new DateTime(2026, 11, 12, 23, 2, 34), details.ShippedDate);
            Assert.Equal("Clerk", details.Order.ApprovedBy);
        }

        [Fact]
        public void A_cancelled_order_says_so()
        {
            Assert.Equal(ShippingNote.Cancelled, Find(2).Note);
        }

        [Theory]
        // "Each seeded order": the dates the page promised, LATE once today was past them.
        [InlineData(4, 12, 14, true)]
        [InlineData(5, 12, 15, true)]
        [InlineData(6, 12, 21, false)]
        [InlineData(7, 12, 21, false)]
        public void Any_other_order_shows_the_date_it_was_promised(int orderId, int month, int day, bool late)
        {
            OrderDetails details = Find(orderId);

            Assert.Equal(ShippingNote.Promised, details.Note);
            Assert.Equal(new DateTime(2026, month, day), details.Promised);
            Assert.Equal(late, details.Late);
        }

        [Fact]
        public void An_order_is_late_from_the_day_after_its_promised_date()
        {
            // Written from the code: the promised day itself is not late, whatever the hour.
            _clock.Now = new DateTime(2026, 12, 21, 23, 59, 59);
            Assert.False(Find(6).Late);

            _clock.Now = new DateTime(2026, 12, 22, 0, 0, 0);
            Assert.True(Find(6).Late);
        }

        [Fact]
        public void Rush_moves_the_cutoff()
        {
            // Written from the code: placed at 3 PM on a Monday, rush ships that day.
            _records.Orders.Add(RecordsInMemory.Order(8, "NEW", "2026-12-14 15:00:00", 10m));
            _records.Orders[_records.Orders.Count - 1].Rush = true;

            Assert.Equal(new DateTime(2026, 12, 14), Find(8).Promised);
        }

        [Fact]
        public void The_lines_come_with_the_order()
        {
            OrderDetails details = Find(6);

            Assert.Equal(2, details.Lines.Count);
            Assert.Equal("SF-3001", details.Lines[1].Sku);
            Assert.Equal(205.20m, details.Lines[1].LineTotal);
            Assert.Equal(new[] { "order 6", "lines 6" }, _records.Asked.ToArray());
        }
    }
}

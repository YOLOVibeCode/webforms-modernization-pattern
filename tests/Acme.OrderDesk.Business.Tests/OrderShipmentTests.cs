using System;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>DETAIL-4. The examples are golden cases in order-detail.json, from the clock they kept.</summary>
    public class OrderShipmentTests
    {
        private readonly Journal _journal = new Journal();
        private readonly ActionsInMemory _orders;
        private readonly RecordingActivityLog _activity;
        private readonly RecordingFailureLog _failures = new RecordingFailureLog();
        private readonly RecordingMail _mail;
        private readonly FixedClock _clock = new FixedClock(new DateTime(2026, 12, 20, 23, 2, 40));

        public OrderShipmentTests()
        {
            _orders = new ActionsInMemory(_journal);
            _activity = new RecordingActivityLog(_journal);
            _mail = new RecordingMail(_journal);
        }

        private OrderActionResult Ship(int orderId)
        {
            return new OrderShipment(_orders, _activity, _failures, _mail, new SiteTextEnUs(), _clock).Ship(orderId);
        }

        [Fact]
        public void Shipping_an_approved_order()
        {
            OrderActionResult result = Ship(4);

            Assert.True(result.Found);
            Assert.Null(result.Error);
            Assert.Equal(
                new[] { "find 4", "ship 4 at 2026-12-20 23:02:40", "log", "mail sean@obrienbuilders.example" },
                _journal.Entries.ToArray());
            Assert.Equal(new[] { "Order SO-202612-0004 shipped" }, _activity.Lines.ToArray());
            Assert.Equal("Order SO-202612-0004 shipped", _mail.Sent[0].Subject);

            // System.Net.Mail ends a 7-bit body with a line break
            Assert.Equal(
                "<p>Hello O'Brien Builders,</p><p>Order <b>SO-202612-0004</b> left our warehouse 12/20/2026 11:02 PM.</p><p>Acme Supply Co.</p>\r\n",
                _mail.Sent[0].Body + "\r\n");
            Assert.Empty(_failures.Errors);
        }

        [Theory]
        [InlineData(5)]
        [InlineData(7)]
        [InlineData(1)]
        [InlineData(2)]
        public void Only_approved_orders_can_be_shipped(int orderId)
        {
            OrderActionResult result = Ship(orderId);

            Assert.True(result.Found);
            Assert.Equal("Only approved orders can be shipped.", result.Error);
            Assert.Equal(new[] { "find " + orderId }, _journal.Entries.ToArray());
        }

        [Fact]
        public void A_mail_that_fails_is_logged_and_the_order_stays_shipped()
        {
            // Written from the code: no golden case makes the mail fail.
            var failure = new InvalidOperationException("no mail server");
            _mail.Failure = failure;

            OrderActionResult result = Ship(4);

            Assert.Null(result.Error);
            Assert.Contains("ship 4 at 2026-12-20 23:02:40", _journal.Entries);
            var error = Assert.Single(_failures.Errors);
            Assert.Equal("Shipping e-mail failed for SO-202612-0004", error.Key);
            Assert.Same(failure, error.Value);
        }

        [Fact]
        public void An_order_that_is_not_there()
        {
            OrderActionResult result = Ship(999);

            Assert.False(result.Found);
            Assert.Equal(new[] { "find 999" }, _journal.Entries.ToArray());
        }
    }
}

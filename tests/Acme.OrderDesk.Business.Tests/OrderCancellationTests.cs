using System.Globalization;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>DETAIL-5. The examples are golden cases in order-detail.json.</summary>
    public class OrderCancellationTests
    {
        private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");

        private readonly Journal _journal = new Journal();
        private readonly ActionsInMemory _orders;
        private readonly RecordingActivityLog _activity;

        public OrderCancellationTests()
        {
            _orders = new ActionsInMemory(_journal);
            _activity = new RecordingActivityLog(_journal);
        }

        private OrderActionResult Cancel(int orderId)
        {
            return new OrderCancellation(_orders, new CentsOfPercent(), new SiteTextEnUs(), _activity).Cancel(orderId);
        }

        private static string Message(OrderActionResult result)
        {
            // what the page writes when the order is cancelled
            return result.Fee > 0
                ? "Order cancelled. A restocking fee of " + result.Fee.ToString("C", EnUs) + " applies."
                : "Order cancelled.";
        }

        [Theory]
        [InlineData(5, "SO-202612-0005", "0", "Order cancelled.")]                                   // a new order costs nothing
        [InlineData(4, "SO-202612-0004", "31.35", "Order cancelled. A restocking fee of $31.35 applies.")]  // 10% of $313.50
        [InlineData(7, "SO-202612-0007", "0", "Order cancelled.")]                                   // a held order costs nothing
        public void Cancelled(int orderId, string orderNumber, string fee, string message)
        {
            OrderActionResult result = Cancel(orderId);

            Assert.True(result.Found);
            Assert.Null(result.Error);
            Assert.Equal(message, Message(result));
            Assert.Equal(
                new[] { "find " + orderId, "stock back " + orderId, "cancel " + orderId + " fee " + fee, "log" },
                _journal.Entries.ToArray());
            Assert.Equal(
                new[] { "Order " + orderNumber + " cancelled, fee " + decimal.Parse(fee, CultureInfo.InvariantCulture).ToString("C", EnUs) },
                _activity.Lines.ToArray());
        }

        [Fact]
        public void The_restocking_fee_is_at_least_5_dollars()
        {
            _orders.Orders[8] = ActionsInMemory.Snapshot("SO-202612-0008", "APPROVED", 8.50m, 17.16m, 1);

            OrderActionResult result = Cancel(8);

            Assert.Equal("Order cancelled. A restocking fee of $5.00 applies.", Message(result));
            Assert.Equal(new[] { "Order SO-202612-0008 cancelled, fee $5.00" }, _activity.Lines.ToArray());
        }

        [Theory]
        // Written from the code: the fee is 10% from $50.00 of merchandise up.
        [InlineData("49.99", "5")]
        [InlineData("50.00", "5.00")]
        [InlineData("50.10", "5.01")]
        public void Ten_percent_or_5_dollars(string merchandise, string fee)
        {
            _orders.Orders[8] = ActionsInMemory.Snapshot("SO-202612-0008", "APPROVED", decimal.Parse(merchandise, CultureInfo.InvariantCulture), 0m, 1);

            Assert.Equal(decimal.Parse(fee, CultureInfo.InvariantCulture), Cancel(8).Fee);
        }

        [Theory]
        [InlineData(1, "Shipped orders cannot be cancelled. Enter a return instead.")]
        [InlineData(2, "This order is already cancelled.")]
        public void Shipped_and_cancelled_orders_cannot_be_cancelled(int orderId, string error)
        {
            OrderActionResult result = Cancel(orderId);

            Assert.True(result.Found);
            Assert.Equal(error, result.Error);
            Assert.Equal(new[] { "find " + orderId }, _journal.Entries.ToArray());
        }

        [Fact]
        public void An_order_that_is_not_there()
        {
            OrderActionResult result = Cancel(999);

            Assert.False(result.Found);
            Assert.Equal(new[] { "find 999" }, _journal.Entries.ToArray());
        }
    }
}

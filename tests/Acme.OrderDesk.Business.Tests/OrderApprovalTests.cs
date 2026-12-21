using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>DETAIL-3. The examples are golden cases in order-detail.json.</summary>
    public class OrderApprovalTests
    {
        private readonly Journal _journal = new Journal();
        private readonly ActionsInMemory _orders;
        private readonly RecordingActivityLog _activity;

        public OrderApprovalTests()
        {
            _orders = new ActionsInMemory(_journal);
            _activity = new RecordingActivityLog(_journal);
        }

        private OrderActionResult Approve(int orderId, string role)
        {
            return new OrderApproval(_orders, _activity).Approve(orderId, role);
        }

        [Theory]
        [InlineData(5, "Clerk", "SO-202612-0005")]     // A clerk approves a new order
        [InlineData(7, "Manager", "SO-202612-0007")]   // Releasing a credit hold takes a manager
        public void Approved(int orderId, string role, string orderNumber)
        {
            OrderActionResult result = Approve(orderId, role);

            Assert.True(result.Found);
            Assert.Null(result.Error);
            Assert.Equal(new[] { "find " + orderId, "approve " + orderId + " by " + role, "log" }, _journal.Entries.ToArray());
            Assert.Equal(new[] { "Order " + orderNumber + " approved" }, _activity.Lines.ToArray());
        }

        [Theory]
        [InlineData(7, "Clerk", "Only a manager can release a credit hold.")]
        [InlineData(4, "Clerk", "Only new or held orders can be approved.")]
        [InlineData(1, "Clerk", "Only new or held orders can be approved.")]
        [InlineData(2, "Clerk", "Only new or held orders can be approved.")]
        public void Refused(int orderId, string role, string error)
        {
            OrderActionResult result = Approve(orderId, role);

            Assert.True(result.Found);
            Assert.Equal(error, result.Error);
            Assert.Equal(new[] { "find " + orderId }, _journal.Entries.ToArray());
        }

        [Fact]
        public void Orders_over_5000_dollars_need_a_manager()
        {
            _orders.Orders[8] = ActionsInMemory.Snapshot("SO-202612-0008", "NEW", 5401.98m, 5239.92m, 5);

            Assert.Equal("Orders over $5,000.00 need a manager's approval.", Approve(8, "Clerk").Error);
            Assert.Null(Approve(8, "Manager").Error);
            Assert.Equal(new[] { "Order SO-202612-0008 approved" }, _activity.Lines.ToArray());
        }

        [Fact]
        public void An_order_of_exactly_5000_dollars_needs_no_manager()
        {
            // Written from the code.
            _orders.Orders[8] = ActionsInMemory.Snapshot("SO-202612-0008", "NEW", 5000m, 5000m, 5);

            Assert.Null(Approve(8, "Clerk").Error);
        }

        [Fact]
        public void A_manager_cannot_approve_an_order_that_is_not_new_or_held()
        {
            // Written from the code.
            Assert.Equal("Only new or held orders can be approved.", Approve(4, "Manager").Error);
        }

        [Fact]
        public void A_held_order_over_5000_dollars_asks_a_clerk_for_a_manager_for_the_hold()
        {
            // Written from the code: the hold is checked first.
            _orders.Orders[8] = ActionsInMemory.Snapshot("SO-202612-0008", "HOLD", 6000m, 6000m, 7);

            Assert.Equal("Only a manager can release a credit hold.", Approve(8, "Clerk").Error);
        }

        [Fact]
        public void An_order_that_is_not_there()
        {
            OrderActionResult result = Approve(999, "Manager");

            Assert.False(result.Found);
            Assert.Equal(new[] { "find 999" }, _journal.Entries.ToArray());
        }
    }
}

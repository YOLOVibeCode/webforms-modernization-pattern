using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class OrderHistoryTests : SeededDatabase
    {
        private readonly IOrderHistory _history = new OrderHistory();

        [Theory]
        [InlineData(1, 2)]   // two shipped orders
        [InlineData(7, 2)]   // an approved order and a held one
        [InlineData(3, 1)]   // a new order
        [InlineData(5, 0)]   // one cancelled order
        [InlineData(4, 0)]   // no orders
        public void Counts_the_orders_that_were_not_cancelled(int customerId, int count)
        {
            Assert.Equal(count, _history.CountNotCancelled(customerId));
        }
    }
}

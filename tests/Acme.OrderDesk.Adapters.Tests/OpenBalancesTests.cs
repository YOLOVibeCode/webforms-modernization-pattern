using Acme.Data;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class OpenBalancesTests : SeededDatabase
    {
        private readonly IOpenBalances _balances = new OpenBalances();

        [Theory]
        [InlineData(2, 511.82)]    // one approved order
        [InlineData(3, 280.83)]    // one new order
        [InlineData(7, 1610.10)]   // an approved order and a held one
        [InlineData(1, 0)]         // two shipped orders
        [InlineData(5, 0)]         // one cancelled order
        [InlineData(4, 0)]         // no orders
        public void Totals_the_orders_that_are_new_on_hold_or_approved(int customerId, double balance)
        {
            Assert.Equal((decimal)balance, _balances.OpenBalance(customerId));
        }

        [Fact]
        public void Each_open_status_counts()
        {
            Database.Execute("UPDATE Orders SET Status = 'NEW' WHERE Id = 4");

            Assert.Equal(1610.10m, _balances.OpenBalance(7));
        }
    }
}

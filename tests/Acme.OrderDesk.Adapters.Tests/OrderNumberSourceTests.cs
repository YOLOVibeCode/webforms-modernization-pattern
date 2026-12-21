using Acme.Data;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class OrderNumberSourceTests : SeededDatabase
    {
        private readonly IOrderNumberSource _source = new OrderNumberSource();

        public OrderNumberSourceTests()
        {
            // The seed numbers its orders by the date it runs; these do not depend on it.
            Database.Execute("UPDATE Orders SET OrderNumber = 'SO-209901-0003' WHERE Id = 1");
            Database.Execute("UPDATE Orders SET OrderNumber = 'SO-209901-0012' WHERE Id = 2");
            Database.Execute("UPDATE Orders SET OrderNumber = 'SO-209902-0099' WHERE Id = 3");
        }

        [Fact]
        public void The_highest_sequence_of_the_prefix_as_a_number()
        {
            Assert.Equal(12, _source.HighestSequence("SO-209901-"));
            Assert.Equal(99, _source.HighestSequence("SO-209902-"));
        }

        [Fact]
        public void Zero_when_no_order_has_the_prefix()
        {
            Assert.Equal(0, _source.HighestSequence("SO-209903-"));
        }
    }
}

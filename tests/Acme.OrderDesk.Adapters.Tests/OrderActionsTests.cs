using System;
using System.Data;
using Acme.Data;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class OrderActionsTests : SeededDatabase
    {
        private static DataRow Order(int id)
        {
            return Database.Query("SELECT * FROM Orders WHERE Id = " + id).Rows[0];
        }

        [Fact]
        public void An_order_as_the_actions_see_it()
        {
            OrderSnapshot order = new Approvals().Find(5);

            Assert.EndsWith("-0005", order.OrderNumber);
            Assert.Equal("NEW", order.Status);
            Assert.Equal(249.99m, order.Merchandise);
            Assert.Equal(280.83m, order.Total);
            Assert.Equal("Oak-Ridge Tools", order.CustomerName);
            Assert.Equal("ap@oak-ridge-tools.example", order.Email);
            Assert.Null(new Approvals().Find(999));
        }

        [Fact]
        public void Approving_records_the_role()
        {
            new Approvals().MarkApproved(7, "Manager");

            Assert.Equal("APPROVED", Order(7)["Status"]);
            Assert.Equal("Manager", Order(7)["ApprovedBy"]);
        }
    }
}

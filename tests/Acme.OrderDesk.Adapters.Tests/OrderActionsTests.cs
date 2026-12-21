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

        [Fact]
        public void Shipping_records_the_time()
        {
            Assert.Equal("APPROVED", new Shipments().Find(4).Status);

            new Shipments().MarkShipped(4, new DateTime(2026, 12, 20, 23, 2, 40));

            Assert.Equal("SHIPPED", Order(4)["Status"]);
            Assert.Equal("2026-12-20 23:02:40", Order(4)["ShippedDate"]);
        }

        [Fact]
        public void Cancelling_puts_the_stock_back_and_records_the_fee()
        {
            var cancellations = new Cancellations();
            Assert.Equal("HOLD", cancellations.Find(7).Status);

            cancellations.PutStockBack(7);
            cancellations.MarkCancelled(7, 0m);
            new Cancellations().MarkCancelled(4, 31.35m);

            // the golden case "Cancelling a held order costs nothing"
            Assert.Equal(360, Convert.ToInt32(Database.Scalar("SELECT UnitsInStock FROM Products WHERE Id = 2")));
            Assert.Equal(160, Convert.ToInt32(Database.Scalar("SELECT UnitsInStock FROM Products WHERE Id = 4")));
            Assert.Equal("CANCELLED", Order(7)["Status"]);
            Assert.Equal(0m, Convert.ToDecimal(Order(7)["CancelFee"]));
            Assert.Equal(31.35m, Convert.ToDecimal(Order(4)["CancelFee"]));
        }
    }
}

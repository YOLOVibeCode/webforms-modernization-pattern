using System;
using Acme.Data;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class OrderRecordsTests : SeededDatabase
    {
        private readonly IOrderRecords _records = new OrderRecords();

        [Fact]
        public void An_order_that_is_not_there_is_null()
        {
            Assert.Null(_records.Find(999));
        }

        [Fact]
        public void An_order_as_the_database_keeps_it()
        {
            OrderRecord order = _records.Find(5);

            Assert.Equal(5, order.Id);
            Assert.StartsWith("SO-", order.OrderNumber);
            Assert.Equal("Oak-Ridge Tools", order.CustomerName);
            Assert.Equal("BRONZE", order.Tier);
            Assert.Equal("ap@oak-ridge-tools.example", order.Email);
            Assert.Equal(DateTime.Now.Date.AddDays(-6), order.Placed.Date);
            Assert.Equal("NEW", order.Status);
            Assert.Equal("", order.ApprovedBy);
            Assert.Equal("NY", order.ShipState);
            Assert.False(order.Rush);
            Assert.Equal("", order.PromoCode);
            Assert.Equal("Leave at loading dock B.\r\nCall Dana before delivery.", order.Notes);
            Assert.Equal(249.99m, order.Merchandise);
            Assert.Equal(0m, order.Discount);
            Assert.Equal(7.95m, order.Shipping);
            Assert.Equal(22.89m, order.Tax);
            Assert.Equal(280.83m, order.Total);
            Assert.Equal("", order.ShippedDate);
            Assert.Equal(0m, order.CancelFee);
        }

        [Fact]
        public void A_shipped_order_keeps_its_time_as_text()
        {
            OrderRecord order = _records.Find(1);

            Assert.Equal("Clerk", order.ApprovedBy);
            Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}$", order.ShippedDate);
        }

        [Fact]
        public void Rush_and_a_promo_code()
        {
            Database.Execute("UPDATE Orders SET Rush = 1, PromoCode = 'SAVE10', CancelFee = 31.35 WHERE Id = 4");

            OrderRecord order = _records.Find(4);

            Assert.True(order.Rush);
            Assert.Equal("SAVE10", order.PromoCode);
            Assert.Equal(31.35m, order.CancelFee);
        }

        [Fact]
        public void The_lines_in_the_order_they_were_saved()
        {
            var lines = _records.Lines(6);

            Assert.Equal(2, lines.Count);
            Assert.Equal("TL-2001", lines[0].Sku);
            Assert.Equal("Cordless Drill 18V", lines[0].Name);
            Assert.Equal(2, lines[0].Quantity);
            Assert.Equal(129m, lines[0].UnitPrice);
            Assert.Equal(0m, lines[0].DiscountPct);
            Assert.Equal(258m, lines[0].LineTotal);
            Assert.Equal(5m, lines[1].DiscountPct);
            Assert.Equal(205.2m, lines[1].LineTotal);
            Assert.Empty(_records.Lines(999));
        }
    }
}

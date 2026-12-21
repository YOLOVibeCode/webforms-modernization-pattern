using System;
using System.Linq;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class OrderSearchTests : SeededDatabase
    {
        private readonly IOrderSearch _search = new OrderSearch();

        [Fact]
        public void Every_order_newest_first()
        {
            Assert.Equal(new[] { 7, 6, 5, 4, 3, 2, 1 }, _search.Find("", "").Select(o => o.Id).ToArray());
        }

        [Fact]
        public void By_status_and_by_part_of_the_name()
        {
            Assert.Equal(new[] { 6, 4 }, _search.Find("APPROVED", "").Select(o => o.Id).ToArray());
            Assert.Equal(new[] { 5 }, _search.Find("", " Oak ").Select(o => o.Id).ToArray());
            Assert.Equal(new[] { 4 }, _search.Find("APPROVED", "Brien").Select(o => o.Id).ToArray());
        }

        [Fact]
        public void A_row_as_the_database_has_it()
        {
            OrderRow order = _search.Find("NEW", "").Single();

            Assert.Equal(5, order.Id);
            Assert.StartsWith("SO-", order.OrderNumber);
            Assert.Equal(DateTime.Now.AddDays(-6).ToString("yyyy-MM-dd"), order.OrderDate.Substring(0, 10));
            Assert.Equal("Oak-Ridge Tools", order.Customer);
            Assert.Equal("NEW", order.Status);
            Assert.Equal(280.83m, order.Total);
            Assert.Equal("Leave at loading dock B.\r\nCall Dana before delivery.", order.Notes);
        }

        [Fact]
        public void No_notes_read_as_empty()
        {
            Assert.Equal("", _search.Find("", "").Single(o => o.Id == 1).Notes);
        }

        [Fact]
        public void A_name_with_an_apostrophe_finds_its_orders()
        {
            Assert.Equal(new[] { 7, 4 }, _search.Find("", "O'Brien").Select(o => o.Id).ToArray());
        }

        [Fact]
        public void Search_text_cannot_change_the_statement()
        {
            Assert.Empty(_search.Find("", "zz' OR 'a' LIKE 'a"));
            Assert.Empty(_search.Find("SHIPPED' OR '1' = '1", ""));
        }

        [Fact]
        public void Percent_and_underscore_still_match_any_characters()
        {
            Assert.Equal(7, _search.Find("", "%").Count);
            Assert.Equal(7, _search.Find("", "_").Count);
            Assert.Equal(new[] { 5 }, _search.Find("", "Oak_Ridge").Select(o => o.Id).ToArray());
        }
    }
}

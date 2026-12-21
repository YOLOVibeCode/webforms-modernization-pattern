using System;
using System.Linq;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>LIST-1 to LIST-4. The examples are golden cases in order-list.json.</summary>
    public class OrderListTests
    {
        private static readonly DateTime WhenTheCasesRan = new DateTime(2026, 12, 20, 23, 2, 40);

        private readonly OrdersInMemory _orders = new OrdersInMemory();
        private readonly FixedListSettings _settings = new FixedListSettings();
        private readonly FixedClock _clock = new FixedClock(WhenTheCasesRan);
        private readonly RecordingFailureLog _log = new RecordingFailureLog();

        private IOrderList List()
        {
            return new OrderList(_orders, _orders, _settings, _clock, new FixedCulture(), _log);
        }

        private static Exception TheDatabaseRefuses()
        {
            return new InvalidOperationException("SQL logic error\r\nnear \"Brien\": syntax error");
        }

        [Fact]
        public void Every_order_with_the_flags_the_desk_saw()
        {
            OrderListResult result = List().Find("", "");

            Assert.Null(result.Error);
            Assert.Equal(new[] { 7, 6, 5, 4, 3, 2, 1 }, result.Rows.Select(r => r.Id).ToArray());
            Assert.Equal(
                new[] { OrderFlag.CreditHold, OrderFlag.None, OrderFlag.Stale, OrderFlag.LateToShip, OrderFlag.None, OrderFlag.Cancelled, OrderFlag.None },
                result.Rows.Select(r => r.Flag).ToArray());
            Assert.Equal(6, result.Rows[2].AgeDays);            // "STALE 6 days"
            Assert.Equal(2402.75m, result.NotYetShipped);        // "7 order(s), $2,402.75 not yet shipped"
        }

        [Fact]
        public void The_order_date_is_read_in_the_site_s_culture()
        {
            // Written from the code (findings.md): the order details read the same text with the
            // invariant culture. Under th-TH the year is a Buddhist one, and 2026 is 1483.
            var list = new OrderList(_orders, _orders, _settings, _clock, new FixedCulture("th-TH"), _log);

            OrderListRow row = list.Find("", "").Rows[2];

            Assert.Equal(new DateTime(2026, 12, 14, 23, 2, 34, new System.Globalization.ThaiBuddhistCalendar()), row.Placed);
            Assert.Equal(1483, row.Placed.Year);
        }

        [Fact]
        public void A_row_carries_the_order_as_found()
        {
            OrderListRow row = List().Find("", "").Rows[2];

            Assert.Equal("SO-202612-0005", row.OrderNumber);
            Assert.Equal(new DateTime(2026, 12, 14, 23, 2, 34), row.Placed);
            Assert.Equal("Oak-Ridge Tools", row.Customer);
            Assert.Equal("NEW", row.Status);
            Assert.Equal(280.83m, row.Total);
            Assert.Equal("Leave at loading dock B.\r\nCall Dana before delivery.", row.Notes);
        }

        [Theory]
        // "By status"
        [InlineData("NEW", 1, "280.83")]
        [InlineData("HOLD", 1, "1281.65")]
        [InlineData("APPROVED", 2, "840.27")]
        [InlineData("SHIPPED", 2, "0")]
        [InlineData("CANCELLED", 1, "0")]
        public void Only_new_held_and_approved_orders_count_as_not_yet_shipped(string status, int count, string notYetShipped)
        {
            OrderListResult result = List().Find(status, "");

            Assert.Equal(count, result.Rows.Count);
            Assert.Equal(decimal.Parse(notYetShipped, System.Globalization.CultureInfo.InvariantCulture), result.NotYetShipped);
        }

        [Fact]
        public void The_status_and_the_text_go_to_the_search_as_they_came()
        {
            List().Find("APPROVED", " Brien ");
            List().Export("", "Oak");

            Assert.Equal(new[] { "find [APPROVED] [ Brien ]", "export [] [Oak]" }, _orders.Asked.ToArray());
        }

        [Fact]
        public void A_search_that_fails_gives_the_database_s_message_and_is_logged()
        {
            // "A name with an apostrophe"
            Exception failure = TheDatabaseRefuses();
            _orders.Failure = failure;

            OrderListResult result = List().Find("", "O'Brien");

            Assert.Null(result.Rows);
            Assert.Equal("SQL logic error\r\nnear \"Brien\": syntax error", result.Error);
            var logged = Assert.Single(_log.Errors);
            Assert.Equal("Order search failed", logged.Key);
            Assert.Same(failure, logged.Value);
        }

        [Fact]
        public void Export_gives_the_file_of_the_search()
        {
            CsvResult csv = List().Export("NEW", "");

            Assert.Null(csv.Error);
            Assert.Same(_orders.File, csv.Bytes);
            Assert.Empty(_log.Errors);
        }

        [Fact]
        public void An_export_whose_search_fails_gives_the_database_s_message_and_is_logged()
        {
            // "Exporting a search that fails"
            _orders.Failure = TheDatabaseRefuses();

            CsvResult csv = List().Export("", "O'Brien");

            Assert.Null(csv.Bytes);
            Assert.Equal("SQL logic error\r\nnear \"Brien\": syntax error", csv.Error);
            Assert.Equal("Order search failed", Assert.Single(_log.Errors).Key);
        }

        // The boundaries, written from the code: the seeded orders are whole days old.
        [Theory]
        [InlineData("NEW", 0, OrderFlag.None, 3)]
        [InlineData("NEW", 1, OrderFlag.Stale, 3)]
        [InlineData("APPROVED", 0, OrderFlag.None, 6)]
        [InlineData("APPROVED", 1, OrderFlag.LateToShip, 6)]
        public void A_new_order_is_stale_after_the_limit_and_an_approved_one_late_after_twice_the_limit(string status, int extraSeconds, OrderFlag flag, int days)
        {
            DateTime placed = new DateTime(2026, 12, 10, 9, 0, 0);
            _orders.Orders = _orders.Orders.Take(1).ToList();
            _orders.Orders[0].Status = status;
            _orders.Orders[0].OrderDate = "2026-12-10 09:00:00";
            _clock.Now = placed.AddDays(days).AddSeconds(extraSeconds);

            OrderListRow row = List().Find("", "").Rows[0];

            Assert.Equal(flag, row.Flag);
            Assert.Equal(days, row.AgeDays);
        }

        [Fact]
        public void The_limit_comes_from_the_settings()
        {
            _settings.StaleAfterDays = 1;

            OrderListResult result = List().Find("", "");

            Assert.Equal(OrderFlag.LateToShip, result.Rows.Single(r => r.Id == 6).Flag);   // approved 2 days ago
        }

        [Fact]
        public void A_held_order_is_flagged_whatever_its_age()
        {
            _orders.Orders[0].OrderDate = "2026-12-20 23:00:00";

            Assert.Equal(OrderFlag.CreditHold, List().Find("HOLD", "").Rows[0].Flag);
        }
    }
}

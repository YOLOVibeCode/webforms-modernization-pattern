using System;
using System.Globalization;
using System.Linq;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>
    /// ENTRY-14 and ENTRY-16. The examples are the submits the golden cases in order-entry.json made,
    /// on Sunday 12/20/2026 at 11:02 PM, when the month's highest order number was SO-202612-0007.
    /// </summary>
    public class OrderSubmissionTests
    {
        private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");

        private readonly Journal _journal = new Journal();
        private readonly StockInMemory _stock;
        private readonly NewOrdersInMemory _orders;
        private readonly RecordingActivityLog _activity;
        private readonly RecordingFailureLog _failures = new RecordingFailureLog();
        private readonly RecordingMail _mail;
        private readonly SequencesInMemory _sequences = new SequencesInMemory();
        private readonly FixedClock _clock = new FixedClock(new DateTime(2026, 12, 20, 23, 2, 40));
        private Cart _cart;

        public OrderSubmissionTests()
        {
            _stock = new StockInMemory(_journal);
            _orders = new NewOrdersInMemory(_journal);
            _activity = new RecordingActivityLog(_journal);
            _mail = new RecordingMail(_journal);
            _sequences.Highest["SO-202612-"] = 7;
        }

        private SubmitResult Submit(int? customer, string lines, string shipState, bool rush = false, string promo = "", string notes = "")
        {
            var percentages = new CentsOfPercent();
            var culture = new FixedCulture();
            var text = new SiteTextEnUs();
            var submission = new OrderSubmission(
                new CustomersInMemory(),
                _stock,
                new SavedOrderPricing(new TierDiscounts(percentages), percentages, new HistoryInMemory(), new ShippingRates(), new TaxRates(), new CultureUpperCase()),
                new CreditCheck(new BalancesInMemory()),
                new OrderNumbers(_sequences, culture),
                _orders,
                _activity,
                _failures,
                _mail,
                text,
                text,
                new ShipDates(),
                _clock,
                culture);

            _cart = lines == "" ? new Cart() : Carts.Of(lines);
            return submission.Submit(new OrderDraft
            {
                Request = new OrderRequest { CustomerId = customer, Cart = _cart, ShipState = shipState, Rush = rush, PromoCode = promo },
                Notes = notes,
            });
        }

        private static string Confirmation(SubmitResult result)
        {
            // what the page writes when the order is saved
            return "Order " + result.OrderNumber + " saved. Total " + result.Total.ToString("C", EnUs) + ". Status: " + result.Status + ".";
        }

        private static decimal Stored(string value)
        {
            return decimal.Parse(value, CultureInfo.InvariantCulture);
        }

        [Theory]
        [InlineData("SAVE10 beats the gold tier, typed in lower case with spaces", 1, "3x1", "TX", false, " save10 ", "", "NEW", "SAVE10", "129", "12.9", "14.95", "10.81", "141.86", "", "Order SO-202612-0008 saved. Total $141.86. Status: NEW.", "Order SO-202612-0008 saved for customer 1: $141.86, NEW", "orders@bakerandsons.example", "Order SO-202612-0008 received")]
        [InlineData("FREESHIP", 3, "2x1", "NY", false, "FREESHIP", "", "NEW", "FREESHIP", "24.99", "0", "0", "2.22", "27.21", "", "Order SO-202612-0008 saved. Total $27.21. Status: NEW.", "Order SO-202612-0008 saved for customer 3: $27.21, NEW", "ap@oak-ridge-tools.example", "Order SO-202612-0008 received")]
        [InlineData("WELCOME25 on a first order of exactly $200.00", 4, "1x14,8x5", "FL", false, "WELCOME25", "", "NEW", "WELCOME25", "200", "25", "205", "10.5", "390.5", "", "Order SO-202612-0008 saved. Total $390.50. Status: NEW.", "Order SO-202612-0008 saved for customer 4: $390.50, NEW", "office@oakridgefasteners.example", "Order SO-202612-0008 received")]
        [InlineData("WELCOME25 under $200.00", 4, "1x14,8x4", "FL", false, "WELCOME25", "", "NEW", "WELCOME25", "193.25", "0", "169", "11.6", "373.85", "", "Order SO-202612-0008 saved. Total $373.85. Status: NEW.", "Order SO-202612-0008 saved for customer 4: $373.85, NEW", "office@oakridgefasteners.example", "Order SO-202612-0008 received")]
        [InlineData("WELCOME25 when the only earlier order was cancelled", 5, "3x2", "TX", false, "WELCOME25", "", "NEW", "WELCOME25", "258", "32.74", "14.95", "0", "240.21", "", "Order SO-202612-0008 saved. Total $240.21. Status: NEW.", "Order SO-202612-0008 saved for customer 5: $240.21, NEW", "facilities@stmarys-isd.example", "Order SO-202612-0008 received")]
        [InlineData("WELCOME25 for a customer with earlier orders", 1, "3x2", "TX", false, "WELCOME25", "", "NEW", "WELCOME25", "258", "18.06", "14.95", "21.03", "275.92", "", "Order SO-202612-0008 saved. Total $275.92. Status: NEW.", "Order SO-202612-0008 saved for customer 1: $275.92, NEW", "orders@bakerandsons.example", "Order SO-202612-0008 received")]
        [InlineData("SPRING5 after May 2026", 3, "3x1", "NY", false, "SPRING5", "", "NEW", "SPRING5", "129", "0", "14.95", "12.78", "156.73", "", "Order SO-202612-0008 saved. Total $156.73. Status: NEW.", "Order SO-202612-0008 saved for customer 3: $156.73, NEW", "ap@oak-ridge-tools.example", "Order SO-202612-0008 received")]
        [InlineData("A promo code nobody knows", 3, "3x1", "NY", false, "BOGUS", "", "NEW", "BOGUS", "129", "0", "14.95", "12.78", "156.73", "", "Order SO-202612-0008 saved. Total $156.73. Status: NEW.", "Order SO-202612-0008 saved for customer 3: $156.73, NEW", "ap@oak-ridge-tools.example", "Order SO-202612-0008 received")]
        [InlineData("Free shipping from exactly $500.00 net", 3, "1x26,7x50", "NY", false, "", "", "NEW", null, "500", "0", "0", "44.38", "544.38", "", "Order SO-202612-0008 saved. Total $544.38. Status: NEW.", "Order SO-202612-0008 saved for customer 3: $544.38, NEW", "ap@oak-ridge-tools.example", "Order SO-202612-0008 received")]
        [InlineData("Rush and Alaska add to shipping", 6, "1x1", "AK", true, "", "", "NEW", null, "12.5", "0.88", "47.95", "0", "59.57", "", "Order SO-202612-0008 saved. Total $59.57. Status: NEW.", "Order SO-202612-0008 saved for customer 6: $59.57, NEW", "gear@kodiak-outfitters.example", "Order SO-202612-0008 received")]
        [InlineData("Safety gear on a discounted order in Texas", 1, "5x5,1x4", "TX", false, "", "", "NEW", null, "140", "9.8", "29.95", "5.79", "165.94", "", "Order SO-202612-0008 saved. Total $165.94. Status: NEW.", "Order SO-202612-0008 saved for customer 1: $165.94, NEW", "orders@bakerandsons.example", "Order SO-202612-0008 received")]
        [InlineData("A tax-exempt customer", 5, "1x1", "TX", false, "", "", "NEW", null, "12.5", "0.38", "7.95", "0", "20.07", "", "Order SO-202612-0008 saved. Total $20.07. Status: NEW.", "Order SO-202612-0008 saved for customer 5: $20.07, NEW", "facilities@stmarys-isd.example", "Order SO-202612-0008 received")]
        [InlineData("The quote and the saved order can differ by a cent", 4, "7x3", "FL", false, "", "", "NEW", null, "12.75", "0", "7.95", "0.76", "21.46", "", "Order SO-202612-0008 saved. Total $21.46. Status: NEW.", "Order SO-202612-0008 saved for customer 4: $21.46, NEW", "office@oakridgefasteners.example", "Order SO-202612-0008 received")]
        [InlineData("A customer already over the credit limit", 7, "1x1", "OR", false, "", "", "HOLD", null, "12.5", "0", "7.95", "0", "20.45", "", "Order SO-202612-0008 saved. Total $20.45. Status: HOLD.", "Order SO-202612-0008 saved for customer 7: $20.45, HOLD", "sean@obrienbuilders.example", "Order SO-202612-0008 received - on credit hold")]
        [InlineData("An order that takes a customer over the credit limit", 3, "3x17", "NY", false, "", "", "HOLD", null, "2083.35", "0", "0", "184.9", "2268.25", "", "Order SO-202612-0008 saved. Total $2,268.25. Status: HOLD.", "Order SO-202612-0008 saved for customer 3: $2,268.25, HOLD", "ap@oak-ridge-tools.example", "Order SO-202612-0008 received - on credit hold")]
        [InlineData("An order that stays under the credit limit", 3, "3x15", "NY", false, "", "", "NEW", null, "1838.25", "0", "0", "163.14", "2001.39", "", "Order SO-202612-0008 saved. Total $2,001.39. Status: NEW.", "Order SO-202612-0008 saved for customer 3: $2,001.39, NEW", "ap@oak-ridge-tools.example", "Order SO-202612-0008 received")]
        [InlineData("Stock sold in another browser before submit", 3, "9x1", "NY", false, "", "", "NEW", null, "249.99", "0", "7.95", "22.89", "280.83", "", "Order SO-202612-0008 saved. Total $280.83. Status: NEW.", "Order SO-202612-0008 saved for customer 3: $280.83, NEW", "ap@oak-ridge-tools.example", "Order SO-202612-0008 received")]
        [InlineData("A complete order, and what it changes elsewhere", 2, "3x2,5x12", "CA", false, "", "Deliver to the back door.\r\nRing twice.", "NEW", null, "463.2", "13.9", "29.95", "32.57", "511.82", "Deliver to the back door.\r\nRing twice.", "Order SO-202612-0008 saved. Total $511.82. Status: NEW.", "Order SO-202612-0008 saved for customer 2: $511.82, NEW", "purchasing@caferoyale.example", "Order SO-202612-0008 received")]
        [InlineData("Order numbers count up within the month", 3, "1x1", "NY", false, "", "", "NEW", null, "12.5", "0", "7.95", "1.81", "22.26", "", "Order SO-202612-0008 saved. Total $22.26. Status: NEW.", "Order SO-202612-0008 saved for customer 3: $22.26, NEW", "ap@oak-ridge-tools.example", "Order SO-202612-0008 received")]
        public void What_Submit_saved_logged_and_mailed(
            string goldenCase, int customer, string lines, string shipState, bool rush, string promo, string notes,
            string status, string savedPromo, string merchandise, string discount, string shipping, string tax, string total, string savedNotes,
            string confirmation, string logged, string mailTo, string subject)
        {
            SubmitResult result = Submit(customer, lines, shipState, rush, promo, notes);

            Assert.NotNull(goldenCase);
            Assert.Null(result.Error);
            Assert.Equal(confirmation, Confirmation(result));
            Assert.Equal(8, result.OrderId);

            // the row the golden case found added to Orders
            NewOrder saved = Assert.Single(_orders.Saved);
            Assert.Equal("SO-202612-0008", saved.OrderNumber);
            Assert.Equal(customer, saved.CustomerId);
            Assert.Equal(_clock.Now, saved.Placed);
            Assert.Equal(status, saved.Status);
            Assert.Equal(shipState, saved.ShipState);
            Assert.Equal(savedPromo, saved.PromoCode);
            Assert.Equal(rush, saved.Rush);
            Assert.Equal(Stored(merchandise), saved.Merchandise);
            Assert.Equal(Stored(discount), saved.Discount);
            Assert.Equal(Stored(shipping), saved.Shipping);
            Assert.Equal(Stored(tax), saved.Tax);
            Assert.Equal(Stored(total), saved.Total);
            Assert.Equal(savedNotes, saved.Notes);
            Assert.Same(_cart.Lines, saved.Lines);

            // the site's log line after its stamp, level and user, and the mail
            Assert.Equal(new[] { logged }, _activity.Lines.ToArray());
            RecordingMail.Mail mail = Assert.Single(_mail.Sent);
            Assert.Equal(mailTo, mail.To);
            Assert.Equal(subject, mail.Subject);
            Assert.Empty(_failures.Errors);
        }

        [Fact]
        public void The_stock_is_checked_then_the_order_saved_then_logged_then_mailed()
        {
            Submit(2, "3x2,5x12", "CA");

            Assert.Equal(new[] { "stock 3", "stock 5", "save SO-202612-0008", "log", "mail purchasing@caferoyale.example" }, _journal.Entries.ToArray());
        }

        [Fact]
        public void The_mail_for_an_order_that_will_ship()
        {
            Submit(2, "3x2,5x12", "CA", notes: "Deliver to the back door.\r\nRing twice.");

            Assert.Equal(
                "<p>Hello Caf\u00e9 Royale Supply,</p><p>Thank you for order <b>SO-202612-0008</b>, placed 12/20/2026 11:02 PM.</p><table border=\"1\" cellpadding=\"4\"><tr><th>Item</th><th>Qty</th><th>Line total</th></tr><tr><td>TL-2001 Cordless Drill 18V</td><td>2</td><td>$258.00</td></tr><tr><td>SF-3001 Safety Glasses (12 pack)</td><td>12</td><td>$205.20</td></tr></table><p>Merchandise $463.20<br />Discount $13.90<br />Shipping $29.95<br />Tax $32.57<br /><b>Total $511.82</b></p><p>It ships Monday, December 21.</p><p>Acme Supply Co.</p>",
                _mail.Sent[0].Body);
        }

        [Fact]
        public void The_mail_for_an_order_on_credit_hold()
        {
            Submit(7, "1x1", "OR");

            // System.Net.Mail ends a 7-bit body with a line break; the UTF-8 body above is encoded and keeps none
            Assert.Equal(
                "<p>Hello O'Brien Builders,</p><p>Thank you for order <b>SO-202612-0008</b>, placed 12/20/2026 11:02 PM.</p><table border=\"1\" cellpadding=\"4\"><tr><th>Item</th><th>Qty</th><th>Line total</th></tr><tr><td>HW-1001 Hex Bolt 1/2 in (box of 100)</td><td>1</td><td>$12.50</td></tr></table><p>Merchandise $12.50<br />Discount $0.00<br />Shipping $7.95<br />Tax $0.00<br /><b>Total $20.45</b></p><p>Your order is on credit hold. Our credit desk will call you within one business day.</p><p>Acme Supply Co.</p>\r\n",
                _mail.Sent[0].Body + "\r\n");
        }

        [Fact]
        public void The_mail_gives_the_date_a_rush_order_ships()
        {
            // Written from the code: placed at 3:30 PM on a Monday, rush ships that day and plain orders the next.
            _clock.Now = new DateTime(2026, 12, 14, 15, 30, 0);

            Submit(3, "1x1", "NY", rush: true);
            Submit(3, "1x1", "NY");

            Assert.Contains("<p>It ships Monday, December 14.</p>", _mail.Sent[0].Body);
            Assert.Contains("<p>It ships Tuesday, December 15.</p>", _mail.Sent[1].Body);
        }

        [Theory]
        [InlineData(null, "1x1", "Select a customer first.")]
        [InlineData(1, "", "Add at least one line.")]
        public void Submit_needs_a_customer_and_a_line(int? customer, string lines, string error)
        {
            Assert.Equal(error, Submit(customer, lines, "TX").Error);
            Assert.Empty(_journal.Entries);
        }

        [Fact]
        public void Notes_of_500_characters_are_saved()
        {
            string notes = new string('n', 500);

            Assert.Equal("Order SO-202612-0008 saved. Total $22.26. Status: NEW.", Confirmation(Submit(3, "1x1", "NY", notes: notes)));
            Assert.Equal(notes, _orders.Saved[0].Notes);
        }

        [Fact]
        public void Notes_of_501_characters_are_refused_before_the_stock_is_checked()
        {
            Assert.Equal("Notes are limited to 500 characters.", Submit(3, "1x1", "NY", notes: new string('n', 501)).Error);
            Assert.Empty(_journal.Entries);
        }

        [Fact]
        public void Notes_are_measured_before_their_spaces_are_trimmed()
        {
            string notes = " " + new string('n', 499) + "  ";

            Assert.Equal(502, notes.Length);
            Assert.Equal("Notes are limited to 500 characters.", Submit(3, "1x1", "NY", notes: notes).Error);
        }

        [Fact]
        public void Notes_are_saved_trimmed()
        {
            // Written from the code.
            Submit(3, "1x1", "NY", notes: "  Ring twice.\r\n");

            Assert.Equal("Ring twice.", _orders.Saved[0].Notes);
        }

        [Fact]
        public void Stock_sold_since_the_line_was_added()
        {
            _stock.Units[9] = 5;

            SubmitResult result = Submit(1, "9x6", "TX");

            Assert.Equal("TL-2003 is short: only 5 left. Remove the line and add it again.", result.Error);
            Assert.Equal(new[] { "stock 9" }, _journal.Entries.ToArray());
        }

        [Fact]
        public void All_the_stock_that_is_left_can_be_ordered()
        {
            // The golden case's second order took SO-202612-0009; the first was another browser's.
            _stock.Units[9] = 5;

            SubmitResult result = Submit(1, "9x5", "TX");

            Assert.Equal("Total $1,258.35. Status: NEW.", Confirmation(result).Substring("Order SO-202612-0008 saved. ".Length));
        }

        [Fact]
        public void A_mail_that_fails_is_logged_and_the_order_stands()
        {
            // Written from the code: no golden case makes the mail fail.
            var failure = new InvalidOperationException("no mail server");
            _mail.Failure = failure;

            SubmitResult result = Submit(3, "1x1", "NY");

            Assert.Equal("Order SO-202612-0008 saved. Total $22.26. Status: NEW.", Confirmation(result));
            Assert.Single(_orders.Saved);
            Assert.Equal(new[] { "Order SO-202612-0008 saved for customer 3: $22.26, NEW" }, _activity.Lines.ToArray());
            var error = Assert.Single(_failures.Errors);
            Assert.Equal("Confirmation e-mail failed for SO-202612-0008", error.Key);
            Assert.Same(failure, error.Value);
        }
    }
}

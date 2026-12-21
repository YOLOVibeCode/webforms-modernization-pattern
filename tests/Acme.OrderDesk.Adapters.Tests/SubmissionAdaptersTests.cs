using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using Acme.Data;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class SubmissionAdaptersTests : SeededDatabase
    {
        [Fact]
        public void The_units_in_stock_now()
        {
            IStockCheck stock = new StockCheck();
            Assert.Equal(6, stock.UnitsInStock(9));

            Database.Execute("UPDATE Products SET UnitsInStock = 5 WHERE Id = 9");
            Assert.Equal(5, stock.UnitsInStock(9));
        }

        [Fact]
        public void A_new_order_its_lines_and_the_stock_they_take()
        {
            var lines = new List<CartLine>
            {
                new CartLine { ProductId = 3, Sku = "TL-2001", Name = "Cordless Drill 18V", Quantity = 2, UnitPrice = 129m, DiscountPct = 0m, LineTotal = 258m },
                new CartLine { ProductId = 5, Sku = "SF-3001", Name = "Safety Glasses (12 pack)", Quantity = 12, UnitPrice = 18m, DiscountPct = 5m, LineTotal = 205.2m },
            };

            long id = new NewOrders().Save(new NewOrder
            {
                OrderNumber = "SO-202612-0008",
                CustomerId = 2,
                Placed = new DateTime(2026, 12, 20, 23, 2, 40),
                Status = "NEW",
                ShipState = "CA",
                PromoCode = null,
                Rush = false,
                Merchandise = 463.2m,
                Discount = 13.9m,
                Shipping = 29.95m,
                Tax = 32.57m,
                Total = 511.82m,
                Notes = "Deliver to the back door.\r\nRing twice.",
                Lines = lines,
            });

            Assert.Equal(8, id);
            DataRow order = Database.Query("SELECT * FROM Orders WHERE Id = 8").Rows[0];
            Assert.Equal("SO-202612-0008", order["OrderNumber"]);
            Assert.Equal(2L, Convert.ToInt64(order["CustomerId"]));
            Assert.Equal("2026-12-20 23:02:40", order["OrderDate"]);
            Assert.Equal("NEW", order["Status"]);
            Assert.Equal("CA", order["ShipState"]);
            Assert.Equal(DBNull.Value, order["PromoCode"]);
            Assert.Equal(0L, Convert.ToInt64(order["Rush"]));
            Assert.Equal(511.82m, Convert.ToDecimal(order["Total"]));
            Assert.Equal("Deliver to the back door.\r\nRing twice.", order["Notes"]);
            Assert.Equal(DBNull.Value, order["ApprovedBy"]);

            DataTable saved = Database.Query("SELECT ProductId, Quantity, UnitPrice, DiscountPct, LineTotal FROM OrderLines WHERE OrderId = 8 ORDER BY Id");
            Assert.Equal(2, saved.Rows.Count);
            Assert.Equal(5L, Convert.ToInt64(saved.Rows[1]["ProductId"]));
            Assert.Equal(12L, Convert.ToInt64(saved.Rows[1]["Quantity"]));
            Assert.Equal(5m, Convert.ToDecimal(saved.Rows[1]["DiscountPct"]));
            Assert.Equal(205.2m, Convert.ToDecimal(saved.Rows[1]["LineTotal"]));

            Assert.Equal(40 - 2, Convert.ToInt32(Database.Scalar("SELECT UnitsInStock FROM Products WHERE Id = 3")));
        }

        [Fact]
        public void A_rush_order_with_a_promo_code()
        {
            long id = new NewOrders().Save(new NewOrder
            {
                OrderNumber = "SO-202612-0008", CustomerId = 3, Placed = new DateTime(2026, 12, 20, 9, 5, 0), Status = "HOLD", ShipState = "NY",
                PromoCode = "SAVE10", Rush = true, Notes = "", Lines = new List<CartLine>(),
            });

            DataRow order = Database.Query("SELECT * FROM Orders WHERE Id = " + id).Rows[0];
            Assert.Equal("SAVE10", order["PromoCode"]);
            Assert.Equal(1L, Convert.ToInt64(order["Rush"]));
            Assert.Equal("2026-12-20 09:05:00", order["OrderDate"]);
            Assert.Equal("HOLD", order["Status"]);
        }

        [Fact]
        public void Nothing_in_the_database_keeps_order_numbers_unique()
        {
            var order = new NewOrder
            {
                OrderNumber = "SO-202612-0008", CustomerId = 3, Placed = new DateTime(2026, 12, 20, 23, 2, 40), Status = "NEW", ShipState = "NY",
                Notes = "", Lines = new List<CartLine>(),
            };

            new NewOrders().Save(order);
            new NewOrders().Save(order);

            Assert.Equal(2L, Convert.ToInt64(Database.Scalar("SELECT COUNT(*) FROM Orders WHERE OrderNumber = 'SO-202612-0008'")));
        }

        [Fact]
        public void Money_and_times_as_the_site_writes_them()
        {
            var text = new SiteText();

            Assert.Equal("$1,258.35", ((IMoneyText)text).Format(1258.35m));
            Assert.Equal("12/20/2026 11:02 PM", ((IStampText)text).Stamp(new DateTime(2026, 12, 20, 23, 2, 40)));
        }

        [Fact]
        public void What_was_done_goes_to_the_site_s_log()
        {
            ((IActivityLog)new SiteLog()).Info("Order SO-202612-0008 saved for customer 3: $22.26, NEW");

            string log = File.ReadAllText(Path.Combine(Folder.File("logs"), DateTime.Now.ToString("yyyyMMdd") + ".log"));
            Assert.Contains("[INFO] ", log);
            Assert.Contains(": Order SO-202612-0008 saved for customer 3: $22.26, NEW", log);
        }

        [Fact]
        public void Mail_goes_through_the_site_s_mailer()
        {
            Settings.Set("Mail.Enabled", "false");

            ((ICustomerMail)new SiteMail()).Send("ap@oak-ridge-tools.example", "Order SO-202612-0008 received", "<p>Hello</p>");

            string log = File.ReadAllText(Path.Combine(Folder.File("logs"), DateTime.Now.ToString("yyyyMMdd") + ".log"));
            Assert.Contains(": Mail is disabled; skipped 'Order SO-202612-0008 received' to ap@oak-ridge-tools.example", log);
        }
    }
}

using System.Collections.Generic;
using System.Data;
using System.Linq;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>DASH-4.</summary>
    public class CreditWatchTests
    {
        private readonly DashboardInMemory _store = new DashboardInMemory();

        private IList<CreditWatchRow> Rows()
        {
            return new CreditWatch(_store).Rows();
        }

        private static CustomerExposure Exposure(string name, decimal limit, decimal balance)
        {
            return new CustomerExposure { Name = name, CreditLimit = limit, OpenBalance = balance };
        }

        [Fact]
        public void The_credit_watch_the_dashboard_showed()
        {
            // The golden case "The dashboard".
            IList<CreditWatchRow> rows = Rows();

            Assert.Equal(new[] { "O'Brien Builders", "Oak-Ridge Tools", "Caf\u00e9 Royale Supply" }, rows.Select(r => r.Name).ToArray());
            Assert.Equal(new[] { 107.3m, 11.2m, 10.2m }, rows.Select(r => r.Used).ToArray());
            Assert.Equal(new[] { CreditFlag.OverLimit, CreditFlag.None, CreditFlag.None }, rows.Select(r => r.Flag).ToArray());
            Assert.Equal(1500m, rows[0].CreditLimit);
            Assert.Equal(1610.10m, rows[0].OpenBalance);
        }

        // The shares and flags at their edges, written from the code. Math.Round on a decimal
        // rounds a half to the even digit.
        [Theory]
        [InlineData("799.99", "80.0", CreditFlag.NearLimit)]
        [InlineData("799.49", "79.9", CreditFlag.None)]
        [InlineData("799.50", "80.0", CreditFlag.NearLimit)]
        [InlineData("1000.00", "100.0", CreditFlag.NearLimit)]
        [InlineData("1000.50", "100.0", CreditFlag.NearLimit)]
        [InlineData("1000.51", "100.1", CreditFlag.OverLimit)]
        [InlineData("1001.50", "100.2", CreditFlag.OverLimit)]
        public void The_share_is_rounded_to_a_tenth_before_it_is_flagged(string balance, string used, CreditFlag flag)
        {
            _store.Customers = new List<CustomerExposure> { Exposure("A", 1000m, decimal.Parse(balance, System.Globalization.CultureInfo.InvariantCulture)) };

            CreditWatchRow row = Rows().Single();

            Assert.Equal(used, row.Used.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal(flag, row.Flag);
        }

        [Fact]
        public void A_limit_of_zero_shows_no_share_and_no_flag()
        {
            // "Seen while reading": whatever the balance.
            _store.Customers = new List<CustomerExposure> { Exposure("Zero", 0m, 500m) };

            CreditWatchRow row = Rows().Single();

            Assert.Equal(0m, row.Used);
            Assert.Equal(CreditFlag.None, row.Flag);
        }

        [Fact]
        public void The_rows_in_the_order_a_DataView_gives()
        {
            // The page worked out every row, then filtered and sorted them with a DataView: equal
            // shares keep the database's order. The table here holds the same rows in the same
            // order, with the shares worked out the way the page did.
            _store.Customers = new List<CustomerExposure>
            {
                Exposure("A", 100m, 50m), Exposure("B", 100m, 0m), Exposure("C", 200m, 100m), Exposure("D", 100m, 90m),
                Exposure("E", 0m, 10m), Exposure("F", 100m, 50m), Exposure("G", 100m, -5m), Exposure("H", 300m, 150m),
            };
            var table = new DataTable();
            table.Columns.Add("Name", typeof(string));
            table.Columns.Add("OpenBalance", typeof(decimal));
            table.Columns.Add("Used", typeof(decimal));
            foreach (CustomerExposure c in _store.Customers)
                table.Rows.Add(c.Name, c.OpenBalance, c.CreditLimit == 0 ? 0 : System.Math.Round(c.OpenBalance / c.CreditLimit * 100, 1));
            var view = new DataView(table) { RowFilter = "OpenBalance > 0", Sort = "Used DESC" };

            string[] byTheDataView = view.Cast<DataRowView>().Select(r => (string)r["Name"]).ToArray();

            Assert.Equal(new[] { "D", "A", "C", "F", "H", "E" }, byTheDataView);
            Assert.Equal(byTheDataView, Rows().Select(r => r.Name).ToArray());
        }
    }
}

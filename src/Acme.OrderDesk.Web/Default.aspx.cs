using System;
using System.Data;
using Acme.Common;
using Acme.Data;

namespace Acme.OrderDesk.Web
{
    public partial class Default : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            DateTime monthStart = new DateTime(now.Year, now.Month, 1);
            DateTime lastMonthStart = monthStart.AddMonths(-1);

            int open = 0;
            int onHold = 0;
            decimal monthToDate = 0;
            decimal lastMonth = 0;

            DataTable orders = Database.Query("SELECT Status, Total, OrderDate FROM Orders");
            foreach (DataRow order in orders.Rows)
            {
                string status = order.Str("Status");
                if (status == "NEW" || status == "APPROVED") open++;
                if (status == "HOLD") onHold++;
                if (status == "CANCELLED") continue;

                DateTime placed = order.Date("OrderDate");
                if (placed >= monthStart) monthToDate += order.Dec("Total");
                else if (placed >= lastMonthStart) lastMonth += order.Dec("Total");
            }

            lblOpenOrders.Text = open.ToString();
            lblOnHold.Text = onHold.ToString();
            lblMonthToDate.Text = Money.Format(monthToDate);

            if (lastMonth == 0)
            {
                lblTrend.Text = "no sales last month";
            }
            else
            {
                double change = (double)((monthToDate - lastMonth) / lastMonth) * 100;
                lblTrend.Text = (change > 0 ? "+" : "") + Math.Round(change).ToString() + "% vs last month";
            }

            // credit watch: who is close to, or over, their limit
            DataTable credit = Database.Query(
                "SELECT c.Name, c.CreditLimit, IFNULL(SUM(o.Total), 0.0) AS OpenBalance " +
                "FROM Customers c LEFT JOIN Orders o ON o.CustomerId = c.Id AND o.Status IN ('NEW','HOLD','APPROVED') " +
                "WHERE c.IsActive = 1 GROUP BY c.Id, c.Name, c.CreditLimit");
            credit.Columns.Add("Used", typeof(decimal));
            credit.Columns.Add("Flag", typeof(string));
            foreach (DataRow row in credit.Rows)
            {
                decimal limit = row.Dec("CreditLimit");
                decimal balance = row.Dec("OpenBalance");
                decimal used = limit == 0 ? 0 : Math.Round(balance / limit * 100, 1);
                row["Used"] = used;
                row["Flag"] = used > 100 ? "OVER LIMIT" : (used >= 80 ? "NEAR LIMIT" : "");
            }
            DataView watch = new DataView(credit);
            watch.RowFilter = "OpenBalance > 0";
            watch.Sort = "Used DESC";
            gvCredit.DataSource = watch;
            gvCredit.DataBind();

            // low stock: anything under the threshold, with a suggested reorder up to three times the threshold
            int threshold = AppConfig.GetInt("Inventory.LowStockThreshold", 10);
            DataTable lowStock = Database.Query(
                "SELECT Sku, Name, UnitsInStock FROM Products WHERE Discontinued = 0 AND UnitsInStock < " + threshold +
                " ORDER BY UnitsInStock, Sku");
            lowStock.Columns.Add("Reorder", typeof(int));
            foreach (DataRow row in lowStock.Rows)
                row["Reorder"] = threshold * 3 - row.Int("UnitsInStock");
            gvLowStock.DataSource = lowStock;
            gvLowStock.DataBind();
        }
    }
}

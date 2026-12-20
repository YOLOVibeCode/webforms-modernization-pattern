using System;
using System.Data;
using System.Web.UI.WebControls;
using Acme.Common;
using Acme.Data;

namespace Acme.OrderDesk.Web
{
    public partial class Orders : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
                BindOrders();
        }

        protected void btnFilter_Click(object sender, EventArgs e)
        {
            BindOrders();
        }

        protected void btnExport_Click(object sender, EventArgs e)
        {
            DataTable orders = LoadOrders();
            if (orders == null) return;

            Response.Clear();
            Response.ContentType = "text/csv";
            Response.AddHeader("Content-Disposition", "attachment; filename=orders.csv");
            Response.BinaryWrite(CsvExport.ToBytes(orders));
            Response.End();
        }

        private DataTable LoadOrders()
        {
            string sql =
                "SELECT o.Id, o.OrderNumber, o.OrderDate, c.Name AS Customer, o.Status, o.Total, o.Notes " +
                "FROM Orders o INNER JOIN Customers c ON c.Id = o.CustomerId WHERE 1 = 1";
            if (ddlStatus.SelectedValue != "")
                sql += " AND o.Status = '" + ddlStatus.SelectedValue + "'";
            if (txtSearch.Text.Trim() != "")
                sql += " AND c.Name LIKE '%" + txtSearch.Text.Trim() + "%'";
            sql += " ORDER BY o.OrderDate DESC, o.Id DESC";

            try
            {
                return Database.Query(sql);
            }
            catch (Exception ex)
            {
                Log.Error("Order search failed", ex);
                lblError.Text = "Search failed: " + ex.Message;
                return null;
            }
        }

        private void BindOrders()
        {
            DataTable orders = LoadOrders();
            gvOrders.DataSource = orders;
            gvOrders.DataBind();

            if (orders == null)
            {
                lblCount.Text = "";
                return;
            }

            decimal openValue = 0;
            foreach (DataRow order in orders.Rows)
            {
                string status = order.Str("Status");
                if (status == "NEW" || status == "HOLD" || status == "APPROVED")
                    openValue += order.Dec("Total");
            }
            lblCount.Text = orders.Rows.Count + " order(s), " + Money.Format(openValue) + " not yet shipped";
        }

        protected void gvOrders_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;

            DataRowView row = (DataRowView)e.Row.DataItem;
            string status = Convert.ToString(row["Status"]);
            DateTime placed = DateTime.Parse(Convert.ToString(row["OrderDate"]));

            ((Label)e.Row.FindControl("lblPlaced")).Text = TextUtil.Stamp(placed);
            ((Label)e.Row.FindControl("lblRowTotal")).Text = Money.Format(Convert.ToDecimal(row["Total"]));
            ((Label)e.Row.FindControl("lblNotes")).Text =
                Server.HtmlEncode(TextUtil.Truncate(TextUtil.FirstLine(Convert.ToString(row["Notes"])), 40));

            // flags the desk works from every morning
            Label flag = (Label)e.Row.FindControl("lblFlag");
            int staleAfter = AppConfig.GetInt("Orders.StaleAfterDays", 3);
            double age = (DateTime.Now - placed).TotalDays;
            if (status == "HOLD")
            {
                e.Row.CssClass = "row-hold";
                flag.Text = "CREDIT HOLD";
            }
            else if (status == "NEW" && age > staleAfter)
            {
                e.Row.CssClass = "row-stale";
                flag.Text = "STALE " + (int)age + " days";
            }
            else if (status == "APPROVED" && age > staleAfter * 2)
            {
                e.Row.CssClass = "row-stale";
                flag.Text = "LATE TO SHIP";
            }
            else if (status == "CANCELLED")
            {
                e.Row.CssClass = "row-cancelled";
            }
        }
    }
}

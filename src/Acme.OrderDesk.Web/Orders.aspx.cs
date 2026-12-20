using System;
using System.Web.UI.WebControls;
using Acme.Common;
using Acme.OrderDesk.Business;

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
            CsvResult csv = Services.OrderList.Export(ddlStatus.SelectedValue, txtSearch.Text);
            if (csv.Error != null)
            {
                lblError.Text = "Search failed: " + csv.Error;
                return;
            }

            Response.Clear();
            Response.ContentType = "text/csv";
            Response.AddHeader("Content-Disposition", "attachment; filename=orders.csv");
            Response.BinaryWrite(csv.Bytes);
            Response.End();
        }

        private void BindOrders()
        {
            OrderListResult result = Services.OrderList.Find(ddlStatus.SelectedValue, txtSearch.Text);
            if (result.Error != null)
                lblError.Text = "Search failed: " + result.Error;

            gvOrders.DataSource = result.Rows;
            gvOrders.DataBind();

            if (result.Rows == null)
            {
                lblCount.Text = "";
                return;
            }

            lblCount.Text = result.Rows.Count + " order(s), " + Money.Format(result.NotYetShipped) + " not yet shipped";
        }

        protected void gvOrders_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;

            OrderListRow row = (OrderListRow)e.Row.DataItem;

            ((Label)e.Row.FindControl("lblPlaced")).Text = TextUtil.Stamp(row.Placed);
            ((Label)e.Row.FindControl("lblRowTotal")).Text = Money.Format(row.Total);
            ((Label)e.Row.FindControl("lblNotes")).Text =
                Server.HtmlEncode(TextUtil.Truncate(TextUtil.FirstLine(row.Notes), 40));

            // flags the desk works from every morning
            Label flag = (Label)e.Row.FindControl("lblFlag");
            switch (row.Flag)
            {
                case OrderFlag.CreditHold:
                    e.Row.CssClass = "row-hold";
                    flag.Text = "CREDIT HOLD";
                    break;
                case OrderFlag.Stale:
                    e.Row.CssClass = "row-stale";
                    flag.Text = "STALE " + row.AgeDays + " days";
                    break;
                case OrderFlag.LateToShip:
                    e.Row.CssClass = "row-stale";
                    flag.Text = "LATE TO SHIP";
                    break;
                case OrderFlag.Cancelled:
                    e.Row.CssClass = "row-cancelled";
                    break;
            }
        }
    }
}

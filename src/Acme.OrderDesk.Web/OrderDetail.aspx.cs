using System;
using System.Data;
using Acme.Common;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Web
{
    public partial class OrderDetail : System.Web.UI.Page
    {
        private int OrderId
        {
            get
            {
                int id;
                return int.TryParse(Request.QueryString["id"], out id) ? id : 0;
            }
        }

        private string Role
        {
            get { return Session["Role"] == null ? "Clerk" : (string)Session["Role"]; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
                LoadOrder();
        }

        private DataRow GetOrder()
        {
            DataTable orders = Database.Query(
                "SELECT o.*, c.Name AS CustomerName, c.Tier, c.Email FROM Orders o " +
                "INNER JOIN Customers c ON c.Id = o.CustomerId WHERE o.Id = @p0", OrderId);
            return orders.Rows.Count == 0 ? null : orders.Rows[0];
        }

        private void LoadOrder()
        {
            OrderDetails details = Services.OrderDetails.Find(OrderId);
            if (details == null)
            {
                pnlOrder.Visible = false;
                lblAction.Text = "Order not found.";
                return;
            }

            OrderRecord order = details.Order;
            lblOrderNumber.Text = order.OrderNumber;
            lblCustomer.Text = Server.HtmlEncode(order.CustomerName) + " (" + order.Tier + ")";
            lblPlaced.Text = TextUtil.Stamp(order.Placed);
            lblStatus.Text = order.Status + (order.ApprovedBy == "" ? "" : " (approved by " + order.ApprovedBy + ")");
            lblShipTo.Text = order.ShipState + (order.Rush ? " - RUSH" : "");
            lblPromo.Text = order.PromoCode == "" ? "none" : order.PromoCode;
            lblNotes.Text = Server.HtmlEncode(order.Notes).Replace("\n", "<br />");

            lblMerchandise.Text = Money.Format(order.Merchandise);
            lblDiscount.Text = Money.Format(order.Discount);
            lblShipping.Text = order.Shipping == 0 ? "FREE" : Money.Format(order.Shipping);
            lblTax.Text = Money.Format(order.Tax);
            lblTotal.Text = Money.Format(order.Total);

            switch (details.Note)
            {
                case ShippingNote.Shipped:
                    lblShipDate.Text = "Shipped " + TextUtil.Stamp(details.ShippedDate);
                    break;
                case ShippingNote.Cancelled:
                    lblShipDate.Text = "Cancelled" + (order.CancelFee > 0 ? ", restocking fee " + Money.Format(order.CancelFee) : "");
                    break;
                default:
                    lblShipDate.Text = "Promised " + details.Promised.ToString("dddd, MMMM d") + (details.Late ? " - LATE" : "");
                    break;
            }

            gvLines.DataSource = details.Lines;
            gvLines.DataBind();
        }

        protected void btnApprove_Click(object sender, EventArgs e)
        {
            DataRow order = GetOrder();
            if (order == null) return;

            string status = order.Str("Status");
            if (status != "NEW" && status != "HOLD")
            {
                lblAction.Text = "Only new or held orders can be approved.";
                return;
            }
            if (status == "HOLD" && Role != "Manager")
            {
                lblAction.Text = "Only a manager can release a credit hold.";
                return;
            }
            if (order.Dec("Total") > 5000 && Role != "Manager")
            {
                lblAction.Text = "Orders over $5,000.00 need a manager's approval.";
                return;
            }

            Database.Execute("UPDATE Orders SET Status = 'APPROVED', ApprovedBy = '" + Role + "' WHERE Id = " + OrderId);
            Log.Info("Order " + order.Str("OrderNumber") + " approved");
            lblAction.Text = "Order approved.";
            LoadOrder();
        }

        protected void btnShip_Click(object sender, EventArgs e)
        {
            DataRow order = GetOrder();
            if (order == null) return;

            if (order.Str("Status") != "APPROVED")
            {
                lblAction.Text = "Only approved orders can be shipped.";
                return;
            }

            DateTime now = DateTime.Now;
            Database.Execute("UPDATE Orders SET Status = 'SHIPPED', ShippedDate = '" + now.ToString("yyyy-MM-dd HH:mm:ss") + "' WHERE Id = " + OrderId);
            Log.Info("Order " + order.Str("OrderNumber") + " shipped");

            try
            {
                Mailer.Send(order.Str("Email"), "Order " + order.Str("OrderNumber") + " shipped",
                    "<p>Hello " + order.Str("CustomerName") + ",</p><p>Order <b>" + order.Str("OrderNumber") + "</b> left our warehouse "
                    + TextUtil.Stamp(now) + ".</p><p>Acme Supply Co.</p>");
            }
            catch (Exception ex)
            {
                Log.Error("Shipping e-mail failed for " + order.Str("OrderNumber"), ex);
            }

            lblAction.Text = "Order marked as shipped.";
            LoadOrder();
        }

        protected void btnCancel_Click(object sender, EventArgs e)
        {
            DataRow order = GetOrder();
            if (order == null) return;

            string status = order.Str("Status");
            if (status == "SHIPPED")
            {
                lblAction.Text = "Shipped orders cannot be cancelled. Enter a return instead.";
                return;
            }
            if (status == "CANCELLED")
            {
                lblAction.Text = "This order is already cancelled.";
                return;
            }

            // once the warehouse has picked an approved order, cancelling costs 10% of the merchandise, $5.00 at least
            decimal fee = 0;
            if (status == "APPROVED")
            {
                fee = Money.PercentOf(order.Dec("Merchandise"), 10);
                if (fee < 5) fee = 5;
            }

            // put the stock back
            DataTable lines = Database.Query("SELECT ProductId, Quantity FROM OrderLines WHERE OrderId = " + OrderId);
            foreach (DataRow line in lines.Rows)
                Database.Execute("UPDATE Products SET UnitsInStock = UnitsInStock + " + line["Quantity"] + " WHERE Id = " + line["ProductId"]);

            Database.Execute("UPDATE Orders SET Status = 'CANCELLED', CancelFee = " + fee + " WHERE Id = " + OrderId);
            Log.Info("Order " + order.Str("OrderNumber") + " cancelled, fee " + Money.Format(fee));
            lblAction.Text = fee > 0
                ? "Order cancelled. A restocking fee of " + Money.Format(fee) + " applies."
                : "Order cancelled.";
            LoadOrder();
        }
    }
}

using System;
using Acme.Common;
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
            OrderActionResult result = Services.OrderApproval.Approve(OrderId, Role);
            if (!result.Found) return;
            if (result.Error != null)
            {
                lblAction.Text = result.Error;
                return;
            }

            lblAction.Text = "Order approved.";
            LoadOrder();
        }

        protected void btnShip_Click(object sender, EventArgs e)
        {
            OrderActionResult result = Services.OrderShipment.Ship(OrderId);
            if (!result.Found) return;
            if (result.Error != null)
            {
                lblAction.Text = result.Error;
                return;
            }

            lblAction.Text = "Order marked as shipped.";
            LoadOrder();
        }

        protected void btnCancel_Click(object sender, EventArgs e)
        {
            OrderActionResult result = Services.OrderCancellation.Cancel(OrderId);
            if (!result.Found) return;
            if (result.Error != null)
            {
                lblAction.Text = result.Error;
                return;
            }

            lblAction.Text = result.Fee > 0
                ? "Order cancelled. A restocking fee of " + Money.Format(result.Fee) + " applies."
                : "Order cancelled.";
            LoadOrder();
        }
    }
}

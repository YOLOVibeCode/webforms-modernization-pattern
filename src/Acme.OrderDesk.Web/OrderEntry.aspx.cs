using System;
using System.Web.UI.WebControls;
using Acme.Common;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Web
{
    public partial class OrderEntry : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            ddlCustomer.DataSource = Services.OrderEntryChoices.Customers();
            ddlCustomer.DataValueField = "Id";
            ddlCustomer.DataTextField = "Name";
            ddlCustomer.DataBind();
            ddlCustomer.Items.Insert(0, new ListItem("-- select a customer --", ""));

            foreach (Product product in Services.OrderEntryChoices.Products())
            {
                string label = product.Sku + " - " + product.Name + " (" + Money.Format(product.UnitPrice) + ")";
                ddlProduct.Items.Add(new ListItem(label, Convert.ToString(product.Id)));
            }
            ddlProduct.Items.Insert(0, new ListItem("-- select a product --", ""));

            foreach (string state in Services.OrderEntryChoices.ShipStates())
                ddlShipState.Items.Add(state);

            Session["Cart"] = NewCart();
            BindCart();
        }

        private static Cart NewCart()
        {
            return new Cart();
        }

        private Cart Cart
        {
            get
            {
                if (Session["Cart"] == null)
                    Session["Cart"] = NewCart();
                return (Cart)Session["Cart"];
            }
        }

        private void BindCart()
        {
            Cart cart = Cart;
            gvCart.DataSource = cart.Lines;
            gvCart.DataBind();

            lblWeight.Text = cart.Count == 0
                ? ""
                : cart.Count + " line(s), shipping weight " + Units.FormatWeight(cart.Weight);
        }

        protected void ddlCustomer_SelectedIndexChanged(object sender, EventArgs e)
        {
            pnlTotals.Visible = false;
            if (ddlCustomer.SelectedValue == "")
            {
                lblCustomerInfo.Text = "";
                return;
            }

            CustomerSummary summary = Services.CustomerSummary.For(Convert.ToInt32(ddlCustomer.SelectedValue));

            lblCustomerInfo.Text = summary.Tier + " tier | credit limit " + Money.Format(summary.CreditLimit)
                + " | open balance " + Money.Format(summary.OpenBalance)
                + (summary.TaxExempt ? " | TAX EXEMPT" : "");

            if (summary.ShipState != null)
                ddlShipState.SelectedValue = summary.ShipState;
        }

        protected void btnAdd_Click(object sender, EventArgs e)
        {
            pnlTotals.Visible = false;

            CartChange change = Services.CartEditor.Add(Cart, ddlProduct.SelectedValue, txtQuantity.Text);
            if (change.Error != null)
            {
                lblError.Text = change.Error;
                return;
            }

            Session["Cart"] = change.Cart;
            txtQuantity.Text = "1";
            BindCart();
        }

        protected void gvCart_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "RemoveLine") return;

            Session["Cart"] = Services.CartEditor.Remove(Cart, Convert.ToInt32(e.CommandArgument));
            pnlTotals.Visible = false;
            BindCart();
        }

        /// <summary>The order as the form has it.</summary>
        private OrderRequest OrderFromTheForm()
        {
            return new OrderRequest
            {
                CustomerId = ddlCustomer.SelectedValue == "" ? (int?)null : Convert.ToInt32(ddlCustomer.SelectedValue),
                Cart = Cart,
                ShipState = ddlShipState.SelectedValue,
                Rush = chkRush.Checked,
                PromoCode = txtPromo.Text,
            };
        }

        protected void btnCalculate_Click(object sender, EventArgs e)
        {
            pnlTotals.Visible = false;
            lblPromoMessage.Text = "";

            OrderQuote quote = Services.OrderQuotes.Quote(OrderFromTheForm());
            if (quote.Error != null)
            {
                lblError.Text = quote.Error;
                return;
            }

            lblPromoMessage.Text = quote.PromoMessage;
            lblMerchandise.Text = Money.Format(quote.Merchandise);
            lblDiscount.Text = Money.Format(quote.Discount);
            lblShipping.Text = quote.Shipping == 0 ? "FREE" : Money.Format(quote.Shipping);
            lblTax.Text = quote.TaxExempt ? "exempt" : Money.Format(quote.Tax) + " (" + quote.Rate + "%)";
            lblTotal.Text = Money.Format(quote.Total);
            lblShipDate.Text = "Ships " + quote.ShipDate.ToString("dddd, MMMM d");

            CreditDecision credit = quote.Credit;
            if (credit.OverLimit)
                lblCredit.Text = "This order will go on CREDIT HOLD: open balance " + Money.Format(credit.OpenBalance)
                    + " plus this order is over the " + Money.Format(credit.CreditLimit) + " limit.";
            else
                lblCredit.Text = "";

            pnlTotals.Visible = true;
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            pnlTotals.Visible = false;

            SubmitResult result = Services.OrderSubmission.Submit(new OrderDraft { Request = OrderFromTheForm(), Notes = txtNotes.Text });
            if (result.Error != null)
            {
                lblError.Text = result.Error;
                return;
            }

            Session["Cart"] = NewCart();
            pnlEntry.Visible = false;
            pnlConfirmation.Visible = true;
            lblConfirmation.Text = "Order " + result.OrderNumber + " saved. Total " + Money.Format(result.Total) + ". Status: " + result.Status + ".";
            lnkOrder.NavigateUrl = "OrderDetail.aspx?id=" + result.OrderId;
        }
    }
}

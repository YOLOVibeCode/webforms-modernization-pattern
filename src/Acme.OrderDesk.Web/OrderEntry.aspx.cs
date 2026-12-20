using System;
using System.Data;
using System.Text;
using System.Web.UI.WebControls;
using Acme.Common;
using Acme.Data;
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

            if (ddlCustomer.SelectedValue == "")
            {
                lblError.Text = "Select a customer first.";
                return;
            }
            Cart cart = Cart;
            if (cart.Count == 0)
            {
                lblError.Text = "Add at least one line.";
                return;
            }
            if (txtNotes.Text.Length > 500)
            {
                lblError.Text = "Notes are limited to 500 characters.";
                return;
            }

            // stock may have moved since the lines were added
            foreach (CartLine line in cart.Lines)
            {
                int inStock = Convert.ToInt32(Database.Scalar("SELECT UnitsInStock FROM Products WHERE Id = " + line.ProductId));
                if (line.Quantity > inStock)
                {
                    lblError.Text = line.Sku + " is short: only " + inStock + " left. Remove the line and add it again.";
                    return;
                }
            }

            Customer customer = Services.Customers.Find(Convert.ToInt32(ddlCustomer.SelectedValue));
            string state = ddlShipState.SelectedValue;

            // the figures the order is saved with
            OrderPricing pricing = Services.SavedOrderPricing.Price(new OrderRequest
            {
                CustomerId = customer.Id,
                Cart = cart,
                ShipState = state,
                Rush = chkRush.Checked,
                PromoCode = txtPromo.Text,
            }, customer);
            string promo = pricing.PromoCode;
            decimal merchandise = pricing.Merchandise;
            decimal discount = pricing.Discount;
            decimal shipping = pricing.Shipping;
            decimal tax = pricing.Tax;
            decimal total = pricing.Total;

            // credit check: over the limit goes on hold for the credit desk
            CreditDecision credit = Services.CreditCheck.Check(
                Convert.ToInt32(ddlCustomer.SelectedValue), customer.CreditLimit, total);
            string status = credit.OverLimit ? OrderStatus.Hold : OrderStatus.New;

            // next order number for the month
            DateTime now = DateTime.Now;
            string orderNumber = Services.OrderNumbers.Next(now);

            long orderId = Database.Insert(
                "INSERT INTO Orders (OrderNumber, CustomerId, OrderDate, Status, ShipState, PromoCode, Rush, Merchandise, Discount, Shipping, Tax, Total, Notes) " +
                "VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12)",
                orderNumber, Convert.ToInt32(ddlCustomer.SelectedValue), now.ToString("yyyy-MM-dd HH:mm:ss"), status, state,
                promo == "" ? null : promo, chkRush.Checked ? 1 : 0,
                merchandise, discount, shipping, tax, total, txtNotes.Text.Trim());

            foreach (CartLine line in cart.Lines)
            {
                Database.Execute(string.Format(
                    "INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice, DiscountPct, LineTotal) VALUES ({0}, {1}, {2}, {3}, {4}, {5})",
                    orderId, line.ProductId, line.Quantity, line.UnitPrice, line.DiscountPct, line.LineTotal));
                Database.Execute("UPDATE Products SET UnitsInStock = UnitsInStock - " + line.Quantity + " WHERE Id = " + line.ProductId);
            }

            Log.Info("Order " + orderNumber + " saved for customer " + ddlCustomer.SelectedValue + ": " + Money.Format(total) + ", " + status);

            // confirmation e-mail
            try
            {
                DateTime shipDate = Services.ShipDates.Promised(now, chkRush.Checked);

                StringBuilder body = new StringBuilder();
                body.Append("<p>Hello " + customer.Name + ",</p>");
                body.Append("<p>Thank you for order <b>" + orderNumber + "</b>, placed " + TextUtil.Stamp(now) + ".</p>");
                body.Append("<table border=\"1\" cellpadding=\"4\"><tr><th>Item</th><th>Qty</th><th>Line total</th></tr>");
                foreach (CartLine line in cart.Lines)
                {
                    body.Append("<tr><td>" + line.Sku + " " + line.Name + "</td><td>" + line.Quantity + "</td><td>"
                        + Money.Format(line.LineTotal) + "</td></tr>");
                }
                body.Append("</table>");
                body.Append("<p>Merchandise " + Money.Format(merchandise) + "<br />Discount " + Money.Format(discount)
                    + "<br />Shipping " + (shipping == 0 ? "FREE" : Money.Format(shipping))
                    + "<br />Tax " + Money.Format(tax) + "<br /><b>Total " + Money.Format(total) + "</b></p>");
                if (status == "HOLD")
                    body.Append("<p>Your order is on credit hold. Our credit desk will call you within one business day.</p>");
                else
                    body.Append("<p>It ships " + shipDate.ToString("dddd, MMMM d") + ".</p>");
                body.Append("<p>Acme Supply Co.</p>");

                string subject = "Order " + orderNumber + (status == "HOLD" ? " received - on credit hold" : " received");
                Mailer.Send(customer.Email, subject, body.ToString());
            }
            catch (Exception ex)
            {
                Log.Error("Confirmation e-mail failed for " + orderNumber, ex);
            }

            Session["Cart"] = NewCart();
            pnlEntry.Visible = false;
            pnlConfirmation.Visible = true;
            lblConfirmation.Text = "Order " + orderNumber + " saved. Total " + Money.Format(total) + ". Status: " + status + ".";
            lnkOrder.NavigateUrl = "OrderDetail.aspx?id=" + orderId;
        }
    }
}

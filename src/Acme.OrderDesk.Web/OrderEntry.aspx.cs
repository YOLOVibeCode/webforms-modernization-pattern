using System;
using System.Data;
using System.Text;
using System.Web.UI.WebControls;
using Acme.Common;
using Acme.Data;

namespace Acme.OrderDesk.Web
{
    public partial class OrderEntry : System.Web.UI.Page
    {
        private static readonly string[] ShipStates = { "AK", "AZ", "CA", "CO", "FL", "HI", "NY", "OR", "TX", "WA" };

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            DataTable customers = Database.Query("SELECT Id, Name FROM Customers WHERE IsActive = 1");
            DataView byName = new DataView(customers);
            byName.Sort = "Name ASC";
            ddlCustomer.DataSource = byName;
            ddlCustomer.DataValueField = "Id";
            ddlCustomer.DataTextField = "Name";
            ddlCustomer.DataBind();
            ddlCustomer.Items.Insert(0, new ListItem("-- select a customer --", ""));

            DataTable products = Database.Query("SELECT Id, Sku, Name, UnitPrice FROM Products WHERE Discontinued = 0 ORDER BY Sku");
            foreach (DataRow product in products.Rows)
            {
                string label = product["Sku"] + " - " + product["Name"] + " (" + Money.Format(Convert.ToDecimal(product["UnitPrice"])) + ")";
                ddlProduct.Items.Add(new ListItem(label, Convert.ToString(product["Id"])));
            }
            ddlProduct.Items.Insert(0, new ListItem("-- select a product --", ""));

            foreach (string state in ShipStates)
                ddlShipState.Items.Add(state);

            Session["Cart"] = NewCart();
            BindCart();
        }

        private static DataTable NewCart()
        {
            DataTable cart = new DataTable("Cart");
            cart.Columns.Add("ProductId", typeof(int));
            cart.Columns.Add("Sku", typeof(string));
            cart.Columns.Add("Name", typeof(string));
            cart.Columns.Add("Category", typeof(string));
            cart.Columns.Add("Quantity", typeof(int));
            cart.Columns.Add("UnitPrice", typeof(decimal));
            cart.Columns.Add("WeightLbs", typeof(double));
            cart.Columns.Add("DiscountPct", typeof(decimal));
            cart.Columns.Add("LineTotal", typeof(decimal));
            return cart;
        }

        private DataTable Cart
        {
            get
            {
                if (Session["Cart"] == null)
                    Session["Cart"] = NewCart();
                return (DataTable)Session["Cart"];
            }
        }

        private void BindCart()
        {
            DataTable cart = Cart;
            gvCart.DataSource = cart;
            gvCart.DataBind();

            double weight = 0;
            foreach (DataRow line in cart.Rows)
                weight += (int)line["Quantity"] * (double)line["WeightLbs"];
            lblWeight.Text = cart.Rows.Count == 0
                ? ""
                : cart.Rows.Count + " line(s), shipping weight " + Units.FormatWeight(weight);
        }

        protected void ddlCustomer_SelectedIndexChanged(object sender, EventArgs e)
        {
            pnlTotals.Visible = false;
            if (ddlCustomer.SelectedValue == "")
            {
                lblCustomerInfo.Text = "";
                return;
            }

            DataRow customer = Database.Query("SELECT * FROM Customers WHERE Id = " + ddlCustomer.SelectedValue).Rows[0];
            decimal openBalance = Convert.ToDecimal(Database.Scalar(
                "SELECT IFNULL(SUM(Total), 0) FROM Orders WHERE CustomerId = " + ddlCustomer.SelectedValue +
                " AND Status IN ('NEW','HOLD','APPROVED')"));

            lblCustomerInfo.Text = customer["Tier"] + " tier | credit limit " + Money.Format(Convert.ToDecimal(customer["CreditLimit"]))
                + " | open balance " + Money.Format(openBalance)
                + (Convert.ToInt32(customer["TaxExempt"]) == 1 ? " | TAX EXEMPT" : "");

            ListItem home = ddlShipState.Items.FindByValue(Convert.ToString(customer["State"]));
            if (home != null)
                ddlShipState.SelectedValue = home.Value;
        }

        protected void btnAdd_Click(object sender, EventArgs e)
        {
            pnlTotals.Visible = false;

            if (ddlProduct.SelectedValue == "")
            {
                lblError.Text = "Select a product.";
                return;
            }
            int quantity;
            if (!int.TryParse(txtQuantity.Text.Trim(), out quantity) || quantity < 1)
            {
                lblError.Text = "Quantity must be a whole number of 1 or more.";
                return;
            }

            DataRow product = Database.Query("SELECT * FROM Products WHERE Id = " + ddlProduct.SelectedValue).Rows[0];

            // work on a copy so a rejected line never leaves a half-edited cart in the session
            DataTable cart = ObjectCopier.DeepClone(Cart);

            DataRow line = null;
            foreach (DataRow existing in cart.Rows)
            {
                if ((int)existing["ProductId"] == Convert.ToInt32(product["Id"]))
                    line = existing;
            }

            int newQuantity = quantity + (line == null ? 0 : (int)line["Quantity"]);
            if (newQuantity > 999)
            {
                lblError.Text = "No more than 999 of one item per order. Call the warehouse for pallet quantities.";
                return;
            }
            if (newQuantity > Convert.ToInt32(product["UnitsInStock"]))
            {
                lblError.Text = "Only " + product["UnitsInStock"] + " of " + product["Sku"] + " in stock.";
                return;
            }

            if (line == null)
            {
                if (cart.Rows.Count >= 8)
                {
                    lblError.Text = "An order can have at most 8 lines.";
                    return;
                }
                line = cart.NewRow();
                line["ProductId"] = Convert.ToInt32(product["Id"]);
                line["Sku"] = Convert.ToString(product["Sku"]);
                line["Name"] = Convert.ToString(product["Name"]);
                line["Category"] = Convert.ToString(product["Category"]);
                line["UnitPrice"] = Convert.ToDecimal(product["UnitPrice"]);
                line["WeightLbs"] = Convert.ToDouble(product["WeightLbs"]);
                cart.Rows.Add(line);
            }
            line["Quantity"] = newQuantity;

            // quantity breaks; clearance items never get one
            decimal breakPct = 0;
            if ((string)line["Category"] != "CLEARANCE")
            {
                if (newQuantity >= 100) breakPct = 15;
                else if (newQuantity >= 50) breakPct = 10;
                else if (newQuantity >= 10) breakPct = 5;
            }
            line["DiscountPct"] = breakPct;
            line["LineTotal"] = Money.RoundCurrency(newQuantity * (decimal)line["UnitPrice"] * (100 - breakPct) / 100);

            Session["Cart"] = cart;
            txtQuantity.Text = "1";
            BindCart();
        }

        protected void gvCart_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "RemoveLine") return;

            DataTable cart = Cart;
            int index = Convert.ToInt32(e.CommandArgument);
            if (index >= 0 && index < cart.Rows.Count)
                cart.Rows.RemoveAt(index);
            Session["Cart"] = cart;
            pnlTotals.Visible = false;
            BindCart();
        }

        protected void btnCalculate_Click(object sender, EventArgs e)
        {
            pnlTotals.Visible = false;
            lblPromoMessage.Text = "";

            if (ddlCustomer.SelectedValue == "")
            {
                lblError.Text = "Select a customer first.";
                return;
            }
            DataTable cart = Cart;
            if (cart.Rows.Count == 0)
            {
                lblError.Text = "Add at least one line.";
                return;
            }

            DataRow customer = Database.Query("SELECT * FROM Customers WHERE Id = " + ddlCustomer.SelectedValue).Rows[0];
            string tier = Convert.ToString(customer["Tier"]);
            string state = ddlShipState.SelectedValue;
            bool exempt = Convert.ToInt32(customer["TaxExempt"]) == 1;

            // merchandise
            decimal merchandise = 0;
            decimal clearance = 0;
            decimal safety = 0;
            double weight = 0;
            foreach (DataRow line in cart.Rows)
            {
                decimal lineTotal = (decimal)line["LineTotal"];
                merchandise += lineTotal;
                if ((string)line["Category"] == "CLEARANCE") clearance += lineTotal;
                if ((string)line["Category"] == "SAFETY") safety += lineTotal;
                weight += (int)line["Quantity"] * (double)line["WeightLbs"];
            }

            // discount: the customer's tier or a promo code, whichever is better. Clearance never discounts.
            decimal discountable = merchandise - clearance;
            decimal discount = 0;
            if (tier == "GOLD") discount = Money.PercentOf(discountable, 7);
            else if (tier == "SILVER") discount = Money.PercentOf(discountable, 3);

            bool freeShipping = false;
            string promo = txtPromo.Text.Trim().ToUpper();
            if (promo == "SAVE10")
            {
                decimal promoDiscount = Money.PercentOf(discountable, 10);
                if (promoDiscount > discount)
                {
                    discount = promoDiscount;
                    lblPromoMessage.Text = "SAVE10 applied: 10% off.";
                }
                else
                {
                    lblPromoMessage.Text = "SAVE10 not applied: the tier discount is better.";
                }
            }
            else if (promo == "FREESHIP")
            {
                freeShipping = true;
                lblPromoMessage.Text = "FREESHIP applied.";
            }
            else if (promo == "WELCOME25")
            {
                int earlier = Convert.ToInt32(Database.Scalar(
                    "SELECT COUNT(*) FROM Orders WHERE CustomerId = " + ddlCustomer.SelectedValue + " AND Status <> 'CANCELLED'"));
                if (earlier > 0)
                {
                    lblPromoMessage.Text = "WELCOME25 is for a customer's first order.";
                }
                else if (merchandise < 200)
                {
                    lblPromoMessage.Text = "WELCOME25 needs $200.00 of merchandise.";
                }
                else
                {
                    discount += 25;
                    lblPromoMessage.Text = "WELCOME25 applied: $25.00 off.";
                }
            }
            else if (promo == "SPRING5")
            {
                if (DateTime.Now > new DateTime(2026, 5, 31, 23, 59, 59))
                {
                    lblPromoMessage.Text = "SPRING5 ended May 31.";
                }
                else
                {
                    discount += Money.PercentOf(discountable, 5);
                    lblPromoMessage.Text = "SPRING5 applied: 5% off.";
                }
            }
            else if (promo != "")
            {
                lblPromoMessage.Text = "Promo code not recognized.";
            }
            if (discount > merchandise) discount = merchandise;
            decimal net = merchandise - discount;

            // shipping by weight
            decimal shipping;
            if (weight <= 5) shipping = 7.95m;
            else if (weight <= 20) shipping = 14.95m;
            else if (weight <= 70) shipping = 29.95m;
            else shipping = 29.95m + 0.45m * (decimal)Math.Ceiling(weight - 70);
            if (net >= 500 || freeShipping) shipping = 0;
            if (chkRush.Checked) shipping += 15;
            if (state == "AK" || state == "HI") shipping += 25;

            // sales tax
            decimal rate;
            switch (state)
            {
                case "TX": rate = 8.25m; break;
                case "CA": rate = 7.25m; break;
                case "NY": rate = 8.875m; break;
                case "FL": rate = 6m; break;
                case "WA": rate = 6.5m; break;
                case "AZ": rate = 5.6m; break;
                case "HI": rate = 4m; break;
                case "CO": rate = 2.9m; break;
                default: rate = 0; break;   // AK and OR have no sales tax
            }
            decimal taxable = net;
            if (state == "TX" || state == "FL") taxable -= safety;      // safety gear is exempt in TX and FL
            if (state == "TX" || state == "NY") taxable += shipping;    // freight is taxable in TX and NY
            if (taxable < 0) taxable = 0;
            decimal tax = exempt ? 0 : Money.RoundCurrency(taxable * rate / 100);

            decimal total = net + shipping + tax;

            lblMerchandise.Text = Money.Format(merchandise);
            lblDiscount.Text = Money.Format(discount);
            lblShipping.Text = shipping == 0 ? "FREE" : Money.Format(shipping);
            lblTax.Text = exempt ? "exempt" : Money.Format(tax) + " (" + rate + "%)";
            lblTotal.Text = Money.Format(total);

            // when it will ship: same day before the 2 PM cutoff (4 PM for rush), never on a weekend
            DateTime now = DateTime.Now;
            int cutoff = chkRush.Checked ? 16 : 14;
            DateTime shipDate = now.Hour < cutoff ? now.Date : now.Date.AddDays(1);
            while (shipDate.DayOfWeek == DayOfWeek.Saturday || shipDate.DayOfWeek == DayOfWeek.Sunday)
                shipDate = shipDate.AddDays(1);
            lblShipDate.Text = "Ships " + shipDate.ToString("dddd, MMMM d");

            // credit check preview
            decimal openBalance = Convert.ToDecimal(Database.Scalar(
                "SELECT IFNULL(SUM(Total), 0) FROM Orders WHERE CustomerId = " + ddlCustomer.SelectedValue +
                " AND Status IN ('NEW','HOLD','APPROVED')"));
            decimal limit = Convert.ToDecimal(customer["CreditLimit"]);
            if (openBalance + total > limit)
                lblCredit.Text = "This order will go on CREDIT HOLD: open balance " + Money.Format(openBalance)
                    + " plus this order is over the " + Money.Format(limit) + " limit.";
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
            DataTable cart = Cart;
            if (cart.Rows.Count == 0)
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
            foreach (DataRow line in cart.Rows)
            {
                int inStock = Convert.ToInt32(Database.Scalar("SELECT UnitsInStock FROM Products WHERE Id = " + line["ProductId"]));
                if ((int)line["Quantity"] > inStock)
                {
                    lblError.Text = line["Sku"] + " is short: only " + inStock + " left. Remove the line and add it again.";
                    return;
                }
            }

            DataRow customer = Database.Query("SELECT * FROM Customers WHERE Id = " + ddlCustomer.SelectedValue).Rows[0];
            string tier = Convert.ToString(customer["Tier"]);
            string state = ddlShipState.SelectedValue;
            bool exempt = Convert.ToInt32(customer["TaxExempt"]) == 1;

            // merchandise
            decimal merchandise = 0;
            decimal clearance = 0;
            decimal safety = 0;
            double weight = 0;
            foreach (DataRow line in cart.Rows)
            {
                decimal lineTotal = (decimal)line["LineTotal"];
                merchandise += lineTotal;
                if ((string)line["Category"] == "CLEARANCE") clearance += lineTotal;
                if ((string)line["Category"] == "SAFETY") safety += lineTotal;
                weight += (int)line["Quantity"] * (double)line["WeightLbs"];
            }

            // discount
            decimal discountable = merchandise - clearance;
            decimal discount = 0;
            if (tier == "GOLD") discount = Money.PercentOf(discountable, 7);
            else if (tier == "SILVER") discount = Money.PercentOf(discountable, 3);

            bool freeShipping = false;
            string promo = txtPromo.Text.Trim().ToUpper();
            if (promo == "SAVE10")
            {
                decimal promoDiscount = Money.PercentOf(discountable, 10);
                if (promoDiscount > discount) discount = promoDiscount;
            }
            else if (promo == "FREESHIP")
            {
                freeShipping = true;
            }
            else if (promo == "WELCOME25")
            {
                int earlier = Convert.ToInt32(Database.Scalar(
                    "SELECT COUNT(*) FROM Orders WHERE CustomerId = " + ddlCustomer.SelectedValue + " AND Status <> 'CANCELLED'"));
                if (earlier == 0 && merchandise >= 200) discount += 25;
            }
            if (discount > merchandise) discount = merchandise;
            decimal net = merchandise - discount;

            // shipping
            decimal shipping;
            if (weight <= 5) shipping = 7.95m;
            else if (weight <= 20) shipping = 14.95m;
            else if (weight <= 70) shipping = 29.95m;
            else shipping = 29.95m + 0.45m * (decimal)Math.Ceiling(weight - 70);
            if (net >= 500 || freeShipping) shipping = 0;
            if (chkRush.Checked) shipping += 15;
            if (state == "AK" || state == "HI") shipping += 25;

            // tax
            decimal rate;
            switch (state)
            {
                case "TX": rate = 8.25m; break;
                case "CA": rate = 7.25m; break;
                case "NY": rate = 8.875m; break;
                case "FL": rate = 6m; break;
                case "WA": rate = 6.5m; break;
                case "AZ": rate = 5.6m; break;
                case "HI": rate = 4m; break;
                case "CO": rate = 2.9m; break;
                default: rate = 0; break;
            }
            decimal taxable = net;
            if (state == "TX" || state == "FL") taxable -= safety;
            if (state == "TX" || state == "NY") taxable += shipping;
            if (taxable < 0) taxable = 0;
            decimal tax = exempt ? 0 : Math.Round(taxable * rate / 100, 2);

            decimal total = net + shipping + tax;

            // credit check: over the limit goes on hold for the credit desk
            decimal openBalance = Convert.ToDecimal(Database.Scalar(
                "SELECT IFNULL(SUM(Total), 0) FROM Orders WHERE CustomerId = " + ddlCustomer.SelectedValue +
                " AND Status IN ('NEW','HOLD','APPROVED')"));
            string status = openBalance + total > Convert.ToDecimal(customer["CreditLimit"]) ? "HOLD" : "NEW";

            // next order number for the month: SO-yyyyMM-nnnn
            DateTime now = DateTime.Now;
            string prefix = "SO-" + now.ToString("yyyyMM") + "-";
            int next = Convert.ToInt32(Database.Scalar(
                "SELECT IFNULL(MAX(CAST(SUBSTR(OrderNumber, 11) AS INTEGER)), 0) FROM Orders WHERE OrderNumber LIKE '" + prefix + "%'")) + 1;
            string orderNumber = prefix + next.ToString("0000");

            long orderId = Database.Insert(
                "INSERT INTO Orders (OrderNumber, CustomerId, OrderDate, Status, ShipState, PromoCode, Rush, Merchandise, Discount, Shipping, Tax, Total, Notes) " +
                "VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12)",
                orderNumber, Convert.ToInt32(ddlCustomer.SelectedValue), now.ToString("yyyy-MM-dd HH:mm:ss"), status, state,
                promo == "" ? null : promo, chkRush.Checked ? 1 : 0,
                merchandise, discount, shipping, tax, total, txtNotes.Text.Trim());

            foreach (DataRow line in cart.Rows)
            {
                Database.Execute(string.Format(
                    "INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice, DiscountPct, LineTotal) VALUES ({0}, {1}, {2}, {3}, {4}, {5})",
                    orderId, line["ProductId"], line["Quantity"], line["UnitPrice"], line["DiscountPct"], line["LineTotal"]));
                Database.Execute("UPDATE Products SET UnitsInStock = UnitsInStock - " + line["Quantity"] + " WHERE Id = " + line["ProductId"]);
            }

            Log.Info("Order " + orderNumber + " saved for customer " + ddlCustomer.SelectedValue + ": " + Money.Format(total) + ", " + status);

            // confirmation e-mail
            try
            {
                int cutoff = chkRush.Checked ? 16 : 14;
                DateTime shipDate = now.Hour < cutoff ? now.Date : now.Date.AddDays(1);
                while (shipDate.DayOfWeek == DayOfWeek.Saturday || shipDate.DayOfWeek == DayOfWeek.Sunday)
                    shipDate = shipDate.AddDays(1);

                StringBuilder body = new StringBuilder();
                body.Append("<p>Hello " + customer["Name"] + ",</p>");
                body.Append("<p>Thank you for order <b>" + orderNumber + "</b>, placed " + TextUtil.Stamp(now) + ".</p>");
                body.Append("<table border=\"1\" cellpadding=\"4\"><tr><th>Item</th><th>Qty</th><th>Line total</th></tr>");
                foreach (DataRow line in cart.Rows)
                {
                    body.Append("<tr><td>" + line["Sku"] + " " + line["Name"] + "</td><td>" + line["Quantity"] + "</td><td>"
                        + Money.Format((decimal)line["LineTotal"]) + "</td></tr>");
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
                Mailer.Send(Convert.ToString(customer["Email"]), subject, body.ToString());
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

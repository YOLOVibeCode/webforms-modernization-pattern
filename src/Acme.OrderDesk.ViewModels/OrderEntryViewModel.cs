namespace Acme.OrderDesk.ViewModels;

/// <summary>
/// OrderEntry.aspx: a new order. Choose the customer, add and remove lines, set shipping, a promo
/// code and notes, see the totals, and submit it.
/// </summary>
/// <remarks>
/// What the page kept in the session, the order being entered, is in <see cref="IOrderEntryCart"/>:
/// one for each connection, made new each time the page opens, as each GET made it new. Each action
/// clears <see cref="Error"/> first and hides the totals, as each postback did.
/// </remarks>
public sealed partial class OrderEntryViewModel(
    IOrderEntryChoices choices,
    ICustomerSummary customers,
    ICartEditor editor,
    IOrderQuotes quotes,
    IOrderSubmission submission,
    IOrderEntryCart cart,
    IMoneyText money,
    INumberText numbers,
    IDayText days,
    IWeightText weights) : ObservableObject
{
    private string customerId = "";

    /// <summary>Why the last action was refused.</summary>
    [ObservableProperty]
    public partial string Error { get; private set; } = "";

    /// <summary>The customers to choose from, after "-- select a customer --".</summary>
    [ObservableProperty]
    public partial IReadOnlyList<Choice> Customers { get; private set; } = [];

    /// <summary>The products to choose from, after "-- select a product --", each as "SKU - name (price)".</summary>
    [ObservableProperty]
    public partial IReadOnlyList<Choice> Products { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<string> ShipStates { get; private set; } = [];

    /// <summary>
    /// The customer chosen, or "" for none. Choosing posted the page back, which cleared the error
    /// whether or not the customer changed; a change shows the customer's terms. A customer the
    /// list did not offer is refused, and so is the choice while a field holds markup.
    /// </summary>
    public string CustomerId
    {
        get => customerId;
        set
        {
            Posted.Offered(value, Customers.Select(customer => customer.Value), "customer");
            RefuseMarkup();
            Error = "";
            if (SetProperty(ref customerId, value)) ShowCustomer(value);
        }
    }

    /// <summary>The customer's tier, credit limit, open balance and whether they pay tax.</summary>
    [ObservableProperty]
    public partial string CustomerInfo { get; private set; } = "";

    [ObservableProperty]
    public partial string ProductId { get; set; } = "";

    /// <summary>The quantity to add, as typed. It goes back to 1 when a line is added.</summary>
    [ObservableProperty]
    public partial string Quantity { get; set; } = "1";

    [ObservableProperty]
    public partial IReadOnlyList<CartLineText> CartLines { get; private set; } = [];

    /// <summary>How many lines and their shipping weight; "" when there are none.</summary>
    [ObservableProperty]
    public partial string Weight { get; private set; } = "";

    [ObservableProperty]
    public partial string ShipState { get; set; } = "";

    [ObservableProperty]
    public partial bool Rush { get; set; }

    [ObservableProperty]
    public partial string Promo { get; set; } = "";

    [ObservableProperty]
    public partial string Notes { get; set; } = "";

    /// <summary>Whether the totals show: after a calculation, until the next action.</summary>
    [ObservableProperty]
    public partial bool TotalsVisible { get; private set; }

    [ObservableProperty]
    public partial string Merchandise { get; private set; } = "";

    [ObservableProperty]
    public partial string Discount { get; private set; } = "";

    [ObservableProperty]
    public partial string Shipping { get; private set; } = "";

    [ObservableProperty]
    public partial string Tax { get; private set; } = "";

    [ObservableProperty]
    public partial string Total { get; private set; } = "";

    [ObservableProperty]
    public partial string PromoMessage { get; private set; } = "";

    [ObservableProperty]
    public partial string ShipDate { get; private set; } = "";

    /// <summary>The warning that the order will go on credit hold, or "".</summary>
    [ObservableProperty]
    public partial string Credit { get; private set; } = "";

    /// <summary>Whether the order was saved: the form then gives way to the confirmation.</summary>
    [ObservableProperty]
    public partial bool Submitted { get; private set; }

    [ObservableProperty]
    public partial string Confirmation { get; private set; } = "";

    /// <summary>Where the saved order is: OrderDetail.aspx?id=8.</summary>
    [ObservableProperty]
    public partial string OrderLink { get; private set; } = "";

    /// <summary>A new order: the choices, the first state, and no lines.</summary>
    public void Load()
    {
        Customers = [new Choice("", "-- select a customer --"), .. choices.Customers().Select(c => new Choice(numbers.Number(c.Id), c.Name))];
        Products =
        [
            new Choice("", "-- select a product --"),
            .. choices.Products().Select(p => new Choice(numbers.Number(p.Id), p.Sku + " - " + p.Name + " (" + money.Format(p.UnitPrice) + ")")),
        ];
        ShipStates = [.. choices.ShipStates()];
        ShipState = ShipStates.Count > 0 ? ShipStates[0] : "";

        cart.Cart = new Cart();
        ShowCart();
    }

    [RelayCommand]
    private void AddLine()
    {
        RefuseMarkup();
        Error = "";
        TotalsVisible = false;

        CartChange change = editor.Add(cart.Cart, ProductId, Quantity);
        if (change.Error != null)
        {
            Error = change.Error;
            return;
        }

        cart.Cart = change.Cart;
        Quantity = "1";
        ShowCart();
    }

    /// <param name="line">The line, counted from 0.</param>
    [RelayCommand]
    private void RemoveLine(int line)
    {
        RefuseMarkup();
        Error = "";
        cart.Cart = editor.Remove(cart.Cart, line);
        TotalsVisible = false;
        ShowCart();
    }

    [RelayCommand]
    private void Calculate()
    {
        RefuseMarkup();
        Error = "";
        TotalsVisible = false;
        PromoMessage = "";

        OrderQuote quote = quotes.Quote(Request());
        if (quote.Error != null)
        {
            Error = quote.Error;
            return;
        }

        PromoMessage = quote.PromoMessage ?? "";
        Merchandise = money.Format(quote.Merchandise);
        Discount = money.Format(quote.Discount);
        Shipping = quote.Shipping == 0 ? "FREE" : money.Format(quote.Shipping);
        Tax = quote.TaxExempt ? "exempt" : money.Format(quote.Tax) + " (" + numbers.Number(quote.Rate) + "%)";
        Total = money.Format(quote.Total);
        ShipDate = "Ships " + days.Day(quote.ShipDate);

        CreditDecision credit = quote.Credit;
        Credit = credit.OverLimit
            ? "This order will go on CREDIT HOLD: open balance " + money.Format(credit.OpenBalance)
                + " plus this order is over the " + money.Format(credit.CreditLimit) + " limit."
            : "";

        TotalsVisible = true;
    }

    [RelayCommand]
    private void Submit()
    {
        RefuseMarkup();
        Error = "";
        TotalsVisible = false;

        SubmitResult result = submission.Submit(new OrderDraft { Request = Request(), Notes = AsPosted(Notes) });
        if (result.Error != null)
        {
            Error = result.Error;
            return;
        }

        cart.Cart = new Cart();
        Submitted = true;
        Confirmation = "Order " + result.OrderNumber + " saved. Total " + money.Format(result.Total) + ". Status: " + result.Status + ".";
        OrderLink = "OrderDetail.aspx?id=" + result.OrderId;
    }

    partial void OnProductIdChanging(string value) => Posted.Offered(value, Products.Select(product => product.Value), "product");

    partial void OnShipStateChanging(string value) => Posted.Offered(value, ShipStates, "ship-to state");

    // Every postback carried every field of the form, and ASP.NET checked each of them.
    private void RefuseMarkup()
    {
        Posted.Text(Quantity, "quantity");
        Posted.Text(Promo, "promo code");
        Posted.Text(Notes, "notes");
    }

    private void ShowCustomer(string id)
    {
        TotalsVisible = false;
        if (id == "")
        {
            CustomerInfo = "";
            return;
        }

        CustomerSummary summary = customers.For(Convert.ToInt32(id));
        CustomerInfo = summary.Tier + " tier | credit limit " + money.Format(summary.CreditLimit)
            + " | open balance " + money.Format(summary.OpenBalance)
            + (summary.TaxExempt ? " | TAX EXEMPT" : "");

        if (summary.ShipState != null)
            ShipState = summary.ShipState;
    }

    private void ShowCart()
    {
        Cart current = cart.Cart;
        CartLines = current.Lines.Select(line => new CartLineText(
            line.Sku,
            line.Name,
            numbers.Number(line.Quantity),
            money.Format(line.UnitPrice),
            numbers.Number(line.DiscountPct),
            money.Format(line.LineTotal))).ToList();
        Weight = current.Count == 0
            ? ""
            : numbers.Number(current.Count) + " line(s), shipping weight " + weights.Pounds(current.Weight);
    }

    /// <summary>The order as the form has it.</summary>
    private OrderRequest Request() => new()
    {
        CustomerId = CustomerId == "" ? null : Convert.ToInt32(CustomerId),
        Cart = cart.Cart,
        ShipState = ShipState,
        Rush = Rush,
        PromoCode = Promo,
    };

    // A browser posting a form sends every line break in a text area as CR LF, so the Web Forms page
    // stored notes so. A page that hands over what the text area holds has LF alone, or what was pasted.
    private static string AsPosted(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
}

/// <summary>An entry in a list to choose from: what is chosen and what is shown.</summary>
public sealed record Choice(string Value, string Text);

/// <summary>One line of the order being entered, as the page shows it.</summary>
public sealed record CartLineText(string Sku, string Name, string Quantity, string UnitPrice, string DiscountPct, string LineTotal);

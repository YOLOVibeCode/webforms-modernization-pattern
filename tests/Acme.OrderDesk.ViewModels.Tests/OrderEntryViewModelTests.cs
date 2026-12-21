using Acme.OrderDesk.ViewModels.Tests.Fakes;

namespace Acme.OrderDesk.ViewModels.Tests;

/// <summary>OrderEntry.aspx. The expected text is what the page showed in tests/golden/order-entry.json.</summary>
public class OrderEntryViewModelTests
{
    private readonly OrderEntryFakes _business = new();
    private readonly OrderEntryCart _cart = new();

    private OrderEntryViewModel Entry()
    {
        var text = new EnUsText();
        return new OrderEntryViewModel(_business, _business, _business, _business, _business, _cart, text, text, text, text);
    }

    private OrderEntryViewModel Loaded()
    {
        OrderEntryViewModel entry = Entry();
        entry.Load();
        return entry;
    }

    [Fact]
    public void What_a_new_order_offers()
    {
        OrderEntryViewModel entry = Loaded();

        Assert.Equal(
            [
                new Choice("", "-- select a customer --"), new Choice("1", "Baker & Sons Hardware"), new Choice("2", "Caf\u00e9 Royale Supply"),
                new Choice("6", "Kodiak Outfitters"), new Choice("4", "Oakridge Fasteners"), new Choice("3", "Oak-Ridge Tools"),
                new Choice("7", "O'Brien Builders"), new Choice("5", "St. Mary's School District"),
            ],
            entry.Customers);
        Assert.Equal(
            [
                new Choice("", "-- select a product --"),
                new Choice("10", "CL-9001 - Paint Tray Set (clearance) ($3.33)"),
                new Choice("11", "CL-9002 - Work Gloves, last season (clearance) ($5.00)"),
                new Choice("1", "HW-1001 - Hex Bolt 1/2 in (box of 100) ($12.50)"),
                new Choice("2", "HW-1002 - Deck Screw #8 (5 lb pail) ($24.99)"),
                new Choice("7", "HW-1003 - Washer Assortment ($4.25)"),
                new Choice("8", "HW-1004 - Concrete Mix 80 lb ($6.75)"),
                new Choice("5", "SF-3001 - Safety Glasses (12 pack) ($18.00)"),
                new Choice("6", "SF-3002 - Hard Hat Type II ($27.50)"),
                new Choice("3", "TL-2001 - Cordless Drill 18V ($129.00)"),
                new Choice("4", "TL-2002 - Framing Hammer 22 oz ($34.95)"),
                new Choice("9", "TL-2003 - Laser Level ($249.99)"),
            ],
            entry.Products);
        Assert.Equal(["AK", "AZ", "CA", "CO", "FL", "HI", "NY", "OR", "TX", "WA"], entry.ShipStates);
        Assert.Equal(("", "", "1", "AK", false, "", ""), (entry.CustomerId, entry.ProductId, entry.Quantity, entry.ShipState, entry.Rush, entry.Promo, entry.Notes));
        Assert.Empty(entry.CartLines);
        Assert.Equal(("", "", ""), (entry.Error, entry.CustomerInfo, entry.Weight));
        Assert.False(entry.TotalsVisible);
        Assert.False(entry.Submitted);
    }

    [Fact]
    public void Opening_the_page_starts_a_new_order()
    {
        Cart before = OrderEntryFakes.CartWith(OrderEntryFakes.Drill());
        _cart.Cart = before;

        Loaded();

        Assert.NotSame(before, _cart.Cart);
        Assert.Equal(0, _cart.Cart.Count);
    }

    [Fact]
    public void Choosing_a_customer_shows_their_terms_and_selects_their_home_state()
    {
        OrderEntryViewModel entry = Loaded();

        entry.CustomerId = "5";

        Assert.Equal([5], _business.SummariesAsked);
        Assert.Equal("SILVER tier | credit limit $20,000.00 | open balance $0.00 | TAX EXEMPT", entry.CustomerInfo);
        Assert.Equal("TX", entry.ShipState);
    }

    [Fact]
    public void A_customer_who_pays_tax_and_has_no_home_state()
    {
        _business.Summary = new CustomerSummary { Tier = "BRONZE", CreditLimit = 3000m, OpenBalance = 1610.10m, TaxExempt = false, ShipState = null! };
        OrderEntryViewModel entry = Loaded();
        entry.ShipState = "CA";

        entry.CustomerId = "4";

        Assert.Equal("BRONZE tier | credit limit $3,000.00 | open balance $1,610.10", entry.CustomerInfo);
        Assert.Equal("CA", entry.ShipState);
    }

    [Fact]
    public void Choosing_no_customer_clears_their_terms()
    {
        OrderEntryViewModel entry = Loaded();
        entry.CustomerId = "5";

        entry.CustomerId = "";

        Assert.Equal("", entry.CustomerInfo);
        Assert.Equal([5], _business.SummariesAsked);
    }

    [Fact]
    public void Choosing_another_customer_hides_the_totals()
    {
        OrderEntryViewModel entry = Loaded();
        entry.CustomerId = "5";
        entry.CalculateCommand.Execute(null);

        entry.CustomerId = "4";

        Assert.False(entry.TotalsVisible);
    }

    // Choosing a customer posted the page back, which cleared the error, changed or not.
    [Fact]
    public void Choosing_the_same_customer_again_clears_the_error()
    {
        OrderEntryViewModel entry = Loaded();
        entry.CustomerId = "5";
        _business.AddAnswer = CartChange.Refused("Select a product.");
        entry.AddLineCommand.Execute(null);

        entry.CustomerId = "5";

        Assert.Equal("", entry.Error);
        Assert.Equal([5], _business.SummariesAsked);
    }

    [Fact]
    public void Choosing_the_same_customer_again_leaves_the_totals()
    {
        OrderEntryViewModel entry = Loaded();
        entry.CustomerId = "5";
        entry.CalculateCommand.Execute(null);

        entry.CustomerId = "5";

        Assert.True(entry.TotalsVisible);
        Assert.Equal([5], _business.SummariesAsked);
    }

    [Fact]
    public void Adding_a_line()
    {
        OrderEntryViewModel entry = Loaded();
        Cart empty = _cart.Cart;
        entry.ProductId = "3";
        entry.Quantity = "2";

        entry.AddLineCommand.Execute(null);

        (Cart cart, string productId, string quantity) = Assert.Single(_business.Adds);
        Assert.Same(empty, cart);
        Assert.Equal(("3", "2"), (productId, quantity));
        Assert.Equal(1, _cart.Cart.Count);
        Assert.Equal([new CartLineText("TL-2001", "Cordless Drill 18V", "2", "$129.00", "0", "$258.00")], entry.CartLines);
        Assert.Equal("1 line(s), shipping weight 11 lb", entry.Weight);
        Assert.Equal("1", entry.Quantity);
        Assert.Equal("3", entry.ProductId);
        Assert.Equal("", entry.Error);
    }

    [Fact]
    public void A_line_that_is_refused_says_why_and_keeps_what_was_typed()
    {
        OrderEntryViewModel entry = Loaded();
        entry.CustomerId = "5";
        entry.CalculateCommand.Execute(null);
        Cart before = _cart.Cart;
        _business.AddAnswer = CartChange.Refused("Quantity must be a whole number of 1 or more.");
        entry.ProductId = "1";
        entry.Quantity = "1.5";

        entry.AddLineCommand.Execute(null);

        Assert.Equal("Quantity must be a whole number of 1 or more.", entry.Error);
        Assert.Equal("1.5", entry.Quantity);
        Assert.Same(before, _cart.Cart);
        Assert.False(entry.TotalsVisible);
    }

    [Fact]
    public void Removing_a_line()
    {
        OrderEntryViewModel entry = Loaded();
        entry.AddLineCommand.Execute(null);
        entry.AddLineCommand.Execute(null);
        entry.CustomerId = "5";
        entry.CalculateCommand.Execute(null);
        Cart two = _cart.Cart;

        entry.RemoveLineCommand.Execute(0);

        Assert.Equal((two, 0), Assert.Single(_business.Removes));
        Assert.Single(entry.CartLines);
        Assert.Equal("1 line(s), shipping weight 11 lb", entry.Weight);
        Assert.False(entry.TotalsVisible);
    }

    [Fact]
    public void Removing_the_last_line()
    {
        OrderEntryViewModel entry = Loaded();
        entry.AddLineCommand.Execute(null);

        entry.RemoveLineCommand.Execute(0);

        Assert.Empty(entry.CartLines);
        Assert.Equal("", entry.Weight);
    }

    [Fact]
    public void Calculating()
    {
        OrderEntryViewModel entry = Loaded();
        entry.CustomerId = "4";
        entry.AddLineCommand.Execute(null);
        entry.ShipState = "FL";
        entry.Rush = true;
        entry.Promo = " save10 ";

        entry.CalculateCommand.Execute(null);

        OrderRequest request = Assert.Single(_business.Quotes);
        Assert.Equal((4, "FL", true, " save10 "), (request.CustomerId, request.ShipState, request.Rush, request.PromoCode));
        Assert.Same(_cart.Cart, request.Cart);
        Assert.True(entry.TotalsVisible);
        Assert.Equal(
            ("$438.03", "$0.00", "$59.20", "$26.28 (6%)", "$523.51", "", "Ships Monday, December 21", ""),
            (entry.Merchandise, entry.Discount, entry.Shipping, entry.Tax, entry.Total, entry.PromoMessage, entry.ShipDate, entry.Credit));
    }

    [Fact]
    public void Free_shipping_a_tax_exempt_customer_a_promo_and_a_credit_hold()
    {
        _business.QuoteAnswer = new OrderQuote
        {
            Merchandise = 12.50m,
            Shipping = 0m,
            TaxExempt = true,
            Total = 12.50m,
            PromoMessage = "FREESHIP: shipping is free.",
            ShipDate = new DateTime(2026, 12, 22),
            Credit = new CreditDecision(1610.10m, 1500m, true),
        };
        OrderEntryViewModel entry = Loaded();

        entry.CalculateCommand.Execute(null);

        Assert.Equal(("FREE", "exempt", "FREESHIP: shipping is free.", "Ships Tuesday, December 22"), (entry.Shipping, entry.Tax, entry.PromoMessage, entry.ShipDate));
        Assert.Equal("This order will go on CREDIT HOLD: open balance $1,610.10 plus this order is over the $1,500.00 limit.", entry.Credit);
    }

    [Fact]
    public void A_refused_quote_says_why_and_hides_the_totals()
    {
        OrderEntryViewModel entry = Loaded();
        entry.CalculateCommand.Execute(null);
        _business.QuoteAnswer = OrderQuote.Refused("Select a customer.");

        entry.CalculateCommand.Execute(null);

        Assert.Equal("Select a customer.", entry.Error);
        Assert.False(entry.TotalsVisible);
        Assert.Equal("", entry.PromoMessage);
    }

    [Fact]
    public void Without_a_customer_the_order_names_none()
    {
        OrderEntryViewModel entry = Loaded();

        entry.CalculateCommand.Execute(null);
        entry.SubmitCommand.Execute(null);

        Assert.Null(Assert.Single(_business.Quotes).CustomerId);
        Assert.Null(Assert.Single(_business.Drafts).Request.CustomerId);
    }

    [Fact]
    public void Submitting()
    {
        OrderEntryViewModel entry = Loaded();
        entry.CustomerId = "1";
        entry.AddLineCommand.Execute(null);
        entry.CalculateCommand.Execute(null);
        Cart cart = _cart.Cart;
        entry.Notes = "Deliver to the back door.\r\nRing twice.";

        entry.SubmitCommand.Execute(null);

        OrderDraft draft = Assert.Single(_business.Drafts);
        Assert.Same(cart, draft.Request.Cart);
        Assert.Equal((1, "Deliver to the back door.\r\nRing twice."), (draft.Request.CustomerId, draft.Notes));
        Assert.True(entry.Submitted);
        Assert.False(entry.TotalsVisible);
        Assert.Equal("Order SO-202612-0008 saved. Total $141.86. Status: NEW.", entry.Confirmation);
        Assert.Equal("OrderDetail.aspx?id=8", entry.OrderLink);
        Assert.Equal(0, _cart.Cart.Count);
    }

    [Fact]
    public void A_refused_order_says_why_and_stays_on_the_form()
    {
        _business.SubmitAnswer = SubmitResult.Refused("Notes can be at most 500 characters.");
        OrderEntryViewModel entry = Loaded();
        entry.AddLineCommand.Execute(null);
        Cart cart = _cart.Cart;

        entry.SubmitCommand.Execute(null);

        Assert.Equal("Notes can be at most 500 characters.", entry.Error);
        Assert.False(entry.Submitted);
        Assert.Same(cart, _cart.Cart);
    }

    // A browser posting the Web Forms page sent every line break of a text area as CR LF, whatever
    // the text area held; a page in the browser now hands over what the text area holds, LF.
    [Fact]
    public void Notes_go_with_their_line_breaks_as_a_browser_posted_them()
    {
        OrderEntryViewModel entry = Loaded();
        entry.Notes = "one\ntwo\rthree\r\nfour";

        entry.SubmitCommand.Execute(null);

        Assert.Equal("one\r\ntwo\r\nthree\r\nfour", Assert.Single(_business.Drafts).Notes);
    }

    [Fact]
    public void A_customer_the_list_did_not_offer_is_refused()
    {
        OrderEntryViewModel entry = Loaded();

        Assert.Throws<RefusedValueException>(() => entry.CustomerId = "8");

        Assert.Equal("", entry.CustomerId);
        Assert.Empty(_business.SummariesAsked);
    }

    [Fact]
    public void A_product_or_a_state_the_list_did_not_offer_is_refused()
    {
        OrderEntryViewModel entry = Loaded();

        Assert.Throws<RefusedValueException>(() => entry.ProductId = "12");
        Assert.Throws<RefusedValueException>(() => entry.ShipState = "ZZ");

        Assert.Equal(("", "AK"), (entry.ProductId, entry.ShipState));
    }

    [Fact]
    public void Text_that_looks_like_markup_is_refused_before_anything_is_done()
    {
        OrderEntryViewModel entry = Loaded();
        entry.Promo = "<b>SAVE10</b>";

        Assert.Throws<RefusedValueException>(() => entry.CalculateCommand.Execute(null));
        Assert.Throws<RefusedValueException>(() => entry.SubmitCommand.Execute(null));
        Assert.Throws<RefusedValueException>(() => entry.AddLineCommand.Execute(null));
        Assert.Throws<RefusedValueException>(() => entry.CustomerId = "1");

        Assert.Equal("", entry.CustomerId);
        Assert.Empty(_business.Quotes);
        Assert.Empty(_business.Drafts);
        Assert.Empty(_business.Adds);
        Assert.Empty(_business.SummariesAsked);
    }

    [Theory]
    [InlineData("quantity", "&#49;")]
    [InlineData("notes", "Call <Dana> first.")]
    public void Every_text_field_is_checked(string field, string text)
    {
        OrderEntryViewModel entry = Loaded();
        entry.AddLineCommand.Execute(null);
        if (field == "quantity") entry.Quantity = text;
        else entry.Notes = text;

        Assert.Throws<RefusedValueException>(() => entry.RemoveLineCommand.Execute(0));

        Assert.Empty(_business.Removes);
    }
}

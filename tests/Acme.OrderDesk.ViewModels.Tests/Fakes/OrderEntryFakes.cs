namespace Acme.OrderDesk.ViewModels.Tests.Fakes;

/// <summary>
/// What the business library answers on the order entry page, with data from tests/golden, and
/// what it was asked.
/// </summary>
internal sealed class OrderEntryFakes : IOrderEntryChoices, ICustomerSummary, ICartEditor, IOrderQuotes, IOrderSubmission
{
    public List<Customer> CustomerList { get; } =
    [
        new Customer { Id = 1, Name = "Baker & Sons Hardware" },
        new Customer { Id = 2, Name = "Caf\u00e9 Royale Supply" },
    ];

    public List<Product> ProductList { get; } =
    [
        new Product { Id = 10, Sku = "CL-9001", Name = "Paint Tray Set (clearance)", UnitPrice = 3.33m },
        new Product { Id = 1, Sku = "HW-1001", Name = "Hex Bolt 1/2 in (box of 100)", UnitPrice = 12.50m },
    ];

    public List<string> States { get; } = ["AK", "AZ", "CA"];

    /// <summary>Customer 5 in the golden case "Choosing each customer shows their terms and selects their home state".</summary>
    public CustomerSummary Summary { get; set; } = new() { Tier = "SILVER", CreditLimit = 20000m, OpenBalance = 0m, TaxExempt = true, ShipState = "TX" };

    public List<int> SummariesAsked { get; } = [];

    /// <summary>What the next line added answers: by default, the cart with one more line.</summary>
    public CartChange? AddAnswer { get; set; }

    public List<(Cart Cart, string ProductId, string Quantity)> Adds { get; } = [];

    public List<(Cart Cart, int Line)> Removes { get; } = [];

    /// <summary>What a quote answers: the golden case "Weights are added as binary floating-point numbers".</summary>
    public OrderQuote QuoteAnswer { get; set; } = new()
    {
        Merchandise = 438.03m,
        Discount = 0.00m,
        Shipping = 59.20m,
        TaxExempt = false,
        Rate = 6m,
        Tax = 26.28m,
        Total = 523.51m,
        PromoMessage = "",
        ShipDate = new DateTime(2026, 12, 21),
        Credit = new CreditDecision(0m, 3000m, false),
    };

    public List<OrderRequest> Quotes { get; } = [];

    public SubmitResult SubmitAnswer { get; set; } = SubmitResult.Saved(8, "SO-202612-0008", 141.86m, "NEW");

    public List<OrderDraft> Drafts { get; } = [];

    public static CartLine Drill(int quantity = 2) => new()
    {
        ProductId = 3, Sku = "TL-2001", Name = "Cordless Drill 18V", Quantity = quantity, UnitPrice = 129.00m, WeightLbs = 5.5, DiscountPct = 0m, LineTotal = 129.00m * quantity,
    };

    public static Cart CartWith(params CartLine[] lines)
    {
        var cart = new Cart();
        foreach (CartLine line in lines) cart.Lines.Add(line);
        return cart;
    }

    public IList<Customer> Customers() => CustomerList;

    public IList<Product> Products() => ProductList;

    public IList<string> ShipStates() => States;

    public CustomerSummary For(int customerId)
    {
        SummariesAsked.Add(customerId);
        return Summary;
    }

    public CartChange Add(Cart cart, string productId, string quantity)
    {
        Adds.Add((cart, productId, quantity));
        if (AddAnswer != null) return AddAnswer;
        Cart more = cart.Copy();
        more.Lines.Add(Drill());
        return CartChange.Done(more);
    }

    public Cart Remove(Cart cart, int lineIndex)
    {
        Removes.Add((cart, lineIndex));
        Cart fewer = cart.Copy();
        fewer.Lines.RemoveAt(lineIndex);
        return fewer;
    }

    public OrderQuote Quote(OrderRequest request)
    {
        Quotes.Add(request);
        return QuoteAnswer;
    }

    public SubmitResult Submit(OrderDraft draft)
    {
        Drafts.Add(draft);
        return SubmitAnswer;
    }
}

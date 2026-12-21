namespace Acme.OrderDesk.ViewModels.Tests.Fakes;

/// <summary>
/// What the business library answers on the order entry page, with data from tests/golden, and
/// what it was asked.
/// </summary>
internal sealed class OrderEntryFakes : IOrderEntryChoices, ICustomerSummary, ICartEditor, IOrderQuotes, IOrderSubmission
{
    /// <summary>The customers the site offered, in its order: not the closed account, 8.</summary>
    public List<Customer> CustomerList { get; } =
    [
        new Customer { Id = 1, Name = "Baker & Sons Hardware" },
        new Customer { Id = 2, Name = "Caf\u00e9 Royale Supply" },
        new Customer { Id = 6, Name = "Kodiak Outfitters" },
        new Customer { Id = 4, Name = "Oakridge Fasteners" },
        new Customer { Id = 3, Name = "Oak-Ridge Tools" },
        new Customer { Id = 7, Name = "O'Brien Builders" },
        new Customer { Id = 5, Name = "St. Mary's School District" },
    ];

    /// <summary>The products the site offered, in its order.</summary>
    public List<Product> ProductList { get; } =
    [
        new Product { Id = 10, Sku = "CL-9001", Name = "Paint Tray Set (clearance)", UnitPrice = 3.33m },
        new Product { Id = 11, Sku = "CL-9002", Name = "Work Gloves, last season (clearance)", UnitPrice = 5.00m },
        new Product { Id = 1, Sku = "HW-1001", Name = "Hex Bolt 1/2 in (box of 100)", UnitPrice = 12.50m },
        new Product { Id = 2, Sku = "HW-1002", Name = "Deck Screw #8 (5 lb pail)", UnitPrice = 24.99m },
        new Product { Id = 7, Sku = "HW-1003", Name = "Washer Assortment", UnitPrice = 4.25m },
        new Product { Id = 8, Sku = "HW-1004", Name = "Concrete Mix 80 lb", UnitPrice = 6.75m },
        new Product { Id = 5, Sku = "SF-3001", Name = "Safety Glasses (12 pack)", UnitPrice = 18.00m },
        new Product { Id = 6, Sku = "SF-3002", Name = "Hard Hat Type II", UnitPrice = 27.50m },
        new Product { Id = 3, Sku = "TL-2001", Name = "Cordless Drill 18V", UnitPrice = 129.00m },
        new Product { Id = 4, Sku = "TL-2002", Name = "Framing Hammer 22 oz", UnitPrice = 34.95m },
        new Product { Id = 9, Sku = "TL-2003", Name = "Laser Level", UnitPrice = 249.99m },
    ];

    public List<string> States { get; } = ["AK", "AZ", "CA", "CO", "FL", "HI", "NY", "OR", "TX", "WA"];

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

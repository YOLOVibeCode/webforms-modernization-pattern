# Inventory: the business rules in the pages

Phase 2, Part A. Written by reading the code-behind of `src/Acme.OrderDesk.Web` at commit
61378d7, before anything moved. No code was changed and nothing was run. Where two copies of a
rule look different, a test proves it before either copy moves: the HTTP suite of Part B, or a
unit test in Part C for what depends on today's date.

**Reviewed.** On 2026-12-20 the repository owner approved this inventory and the proposed
interfaces, and Parts B and C go ahead on them.

**Done.** By the end of Part C every rule below lives in `Acme.OrderDesk.Business`, behind the
interfaces proposed here: 50 of them, 42 with one member. The pages read their controls, make one
call, and write the result. "Status" at the end says what changed from the proposal and what the
pages still do.

## What is there

| File | Lines | Database calls | Clock reads | Session | Configuration | E-mails | Log lines |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `OrderEntry.aspx.cs` | 531 | 16 | 3 | the cart | | 1 | 2 |
| `OrderDetail.aspx.cs` | 185 | 7 | 2 | the role | | 1 | 4 |
| `Orders.aspx.cs` | 117 | 1 | 1 | | `Orders.StaleAfterDays` | | 1 |
| `Default.aspx.cs` | 81 | 3 | 1 | | `Inventory.LowStockThreshold` | | |
| `Site.Master.cs` | 26 | | 1 | the role | | | |
| **Total** | **940** | **27** | **8** | | | **2** | **7** |

`Global.asax.cs` creates the database when the site starts and logs unhandled errors. It holds no
business rule.

Every rule also depends on the culture, en-US, which `Web.config` sets. It decides how money,
dates and numbers are written, how customer names are sorted and how a promo code is upper-cased.

## The rules

"Pinned in" says where the rule is first held by a test.

- **B** is the HTTP suite of Part B: it drives the untouched site and records what it showed and
  stored.
- **C** is a unit test through an interface, in Part C, for what the HTTP suite cannot reach
  because it depends on the date or the time. The HTTP suite records the server's time with each
  case (the page footer shows it to the minute), so these unit tests start from what the
  application really did at those times. A boundary that a CI run does not hit, such as 2 PM
  sharp, a weekend or the first of a month, can only be written from the code. Those tests say
  so.

### Order entry (`OrderEntry.aspx.cs`)

| ID | What it decides | Lives in | Reads | Writes | Other copies | Pinned in |
| --- | --- | --- | --- | --- | --- | --- |
| ENTRY-1 | The customers to choose from are the active ones, in name order as the culture sorts names. | `Page_Load` 18-25 | Customers; culture | drop-down | none | B |
| ENTRY-2 | The products to choose from are the ones not discontinued, in SKU order, each with its price. | `Page_Load` 27-33 | Products | drop-down | none | B |
| ENTRY-3 | An order ships to one of ten states: AK, AZ, CA, CO, FL, HI, NY, OR, TX, WA. Choosing a customer selects their home state when it is one of them. | field at 12, `Page_Load` 35-36, `ddlCustomer_SelectedIndexChanged` 99-101 | Customers | drop-down | none | B |
| ENTRY-4 | Choosing a customer shows the tier, the credit limit, the open balance and whether the customer is tax exempt. The open balance is the total of the customer's orders that are new, on hold or approved. | `ddlCustomer_SelectedIndexChanged` 90-97 | Customers, Orders | label | open balance: see Copies | B |
| ENTRY-5 | A line needs a product and a whole quantity of 1 or more. Adding a product that is already on the order adds to its line. One product may not go over 999 units or over the units in stock, and an order has at most 8 lines. | `btnAdd_Click` 108-160 | Products; the cart | the cart; error label | stock is checked again by ENTRY-14 | B |
| ENTRY-6 | A line of 10 or more units gets 5% off, 50 or more 10%, 100 or more 15%. Clearance items never do. The line total is rounded to the cent, halves away from zero. | `btnAdd_Click` 162-171 | the line | the cart | none | B |
| ENTRY-7 | Under the lines: how many there are, and the shipping weight, the sum of quantity times unit weight. | `BindCart` 73-78 | the cart | label | the sums: see Copies | B |
| ENTRY-8 | Remove takes a line off the order. | `gvCart_RowCommand` 180-188 | the cart | the cart | none | B |
| ENTRY-9 | Discount. Gold customers get 7% and silver 3% of the merchandise that is not clearance. SAVE10 gives 10% of it instead, when that is more. WELCOME25 takes $25 off, on top, for a customer's first order (cancelled orders do not count) with $200 or more of merchandise. SPRING5 adds another 5% of it until the end of May 31, 2026. FREESHIP makes shipping free. Codes are trimmed and upper-cased first. The discount never exceeds the merchandise. | `btnCalculate_Click` 227-288; `btnSubmit_Click` 401-425 | Customers (tier); Orders (count, for WELCOME25); clock (SPRING5); culture (upper-casing); promo code | quote; saved order | two copies, they differ | B; SPRING5 before June 2026 in C |
| ENTRY-10 | Shipping is $7.95 up to 5 lb, $14.95 up to 20 lb, $29.95 up to 70 lb, and 45 cents for each pound or part of one above 70. It is free from $500 net or with FREESHIP. Rush adds $15 and Alaska or Hawaii $25, also when shipping is free. | `btnCalculate_Click` 290-298; `btnSubmit_Click` 427-435 | weight, net, rush, state | quote; saved order | two copies, alike by reading | B |
| ENTRY-11 | Sales tax is the ship-to state's rate on the net: TX 8.25%, CA 7.25%, NY 8.875%, FL 6%, WA 6.5%, AZ 5.6%, HI 4%, CO 2.9%, none for AK and OR. TX and FL leave out safety gear, TX and NY tax the shipping, and a tax-exempt customer pays none. | `btnCalculate_Click` 300-318; `btnSubmit_Click` 437-455 | net, shipping, safety lines, state; Customers (exempt) | quote; saved order | two copies, they differ | B |
| ENTRY-12 | An order placed before 2 PM ships that day, before 4 PM with rush; otherwise the next day. It never ships on a Saturday or a Sunday. | `btnCalculate_Click` 328-334; `btnSubmit_Click` 492-495 | clock; rush | quote; e-mail | three copies with DETAIL-2, alike by reading | C |
| ENTRY-13 | An order goes on credit hold when the customer's open balance plus its total is over the credit limit. Calculate warns; Submit saves the order as HOLD instead of NEW. | `btnCalculate_Click` 336-345; `btnSubmit_Click` 459-463 | Customers, Orders | warning; order status | two copies, alike by reading | B |
| ENTRY-14 | Submit needs a customer and at least one line, and refuses notes over 500 characters and any line the stock no longer covers. It then saves the order and its lines, takes the units out of stock, writes a log line and starts a new cart. | `btnSubmit_Click` 354-380, 472-487, 524-528 | the cart, the form; Products; clock | Orders, OrderLines, Products; log; confirmation | the checks for a customer and a line: see Copies | B |
| ENTRY-15 | Orders are numbered SO-yyyyMM-nnnn, one up from the highest number of the month. | `btnSubmit_Click` 465-470 | clock; culture; Orders | order number | none | C; B sees the form of the number |
| ENTRY-16 | The customer gets an e-mail with the lines and totals, and either the ship date or a notice of the credit hold. When the e-mail fails, the order stays saved and the failure is logged. | `btnSubmit_Click` 489-522 | clock; culture; Customers | e-mail; log | none | B; the dates in it in C |
| ENTRY-17 | Calculate needs a customer and at least one line. It shows merchandise, discount, shipping (FREE when zero), tax with its rate or "exempt", total, a message about the promo code, the ship date and the credit warning. | `btnCalculate_Click` 193-212, 320-347 | ENTRY-9 to ENTRY-13 | the quote panel | the saved order of ENTRY-14 | B; the ship date in C |

### Order detail (`OrderDetail.aspx.cs`)

| ID | What it decides | Lives in | Reads | Writes | Other copies | Pinned in |
| --- | --- | --- | --- | --- | --- | --- |
| DETAIL-1 | The page shows the order with its customer and tier, who approved it, rush, the promo code or "none", the notes, the lines and the totals, with shipping FREE when it is zero. An unknown order shows "Order not found." | `LoadOrder` 40-63, 83-86 | Orders, Customers, OrderLines, Products; query string | labels, grid | none | B |
| DETAIL-2 | Under shipping: when a shipped order shipped; the restocking fee of a cancelled order; for any other order the promised ship date of ENTRY-12, with LATE once today is past it. | `LoadOrder` 65-81 | clock; Orders | label | ship date: ENTRY-12; "late": see Copies | B for shipped and cancelled; C for promised and LATE |
| DETAIL-3 | Only new or held orders can be approved. Releasing a credit hold, and approving an order over $5,000.00, need a manager. The approver's role is recorded. | `btnApprove_Click` 94-113 | Orders; the role | Orders; log; message | none | B |
| DETAIL-4 | Only approved orders can be marked shipped. The time is recorded and the customer gets an e-mail; when the e-mail fails, the failure is logged. | `btnShip_Click` 122-143 | Orders, Customers; clock | Orders; log; e-mail | none | B; the time in C |
| DETAIL-5 | Shipped and cancelled orders cannot be cancelled. Cancelling an approved order costs 10% of the merchandise, at least $5.00. The units go back into stock. | `btnCancel_Click` 152-181 | Orders, OrderLines | Products, Orders; log; message | none | B |

### Order list (`Orders.aspx.cs`)

| ID | What it decides | Lives in | Reads | Writes | Other copies | Pinned in |
| --- | --- | --- | --- | --- | --- | --- |
| LIST-1 | Orders can be found by status and by part of the customer's name, newest first. | `LoadOrders` 36-54 | Orders, Customers; the form | grid; when the search fails, the database's message and a log line | used by LIST-4 | B |
| LIST-2 | Under the list: how many orders were found, and the total of those that are new, on hold or approved ("not yet shipped"). | `BindOrders` 69-76 | LIST-1 | label | open orders: see Copies | B |
| LIST-3 | A held order is flagged CREDIT HOLD. A new order older than the stale limit (3 days) is flagged STALE with its age in whole days. An approved order older than twice the limit is flagged LATE TO SHIP. | `gvOrders_RowDataBound` 92-114 | clock; culture (reading the order date); `Orders.StaleAfterDays` | row flag and style | "late": see Copies | B for the seeded orders; C for the boundaries |
| LIST-4 | Export writes what the search finds, every column of the query, as a CSV file in the server's ANSI code page (Windows-1252 on Acme's machines). | `btnExport_Click` 22-32 | LIST-1 | file download | none | B |

### Dashboard (`Default.aspx.cs`)

| ID | What it decides | Lives in | Reads | Writes | Other copies | Pinned in |
| --- | --- | --- | --- | --- | --- | --- |
| DASH-1 | Open orders are the new and approved ones. Held orders are counted on their own. | `Page_Load` 21-26, 34-35 | Orders | two figures | open orders: see Copies | B |
| DASH-2 | Sales this month is the total of the orders not cancelled that were placed since the first of the month. Last month is the calendar month before. | `Page_Load` 12-32, 36 | Orders; clock | figure | none | C |
| DASH-3 | The trend is the change from last month to this month in whole percent, with + when sales are up, or "no sales last month". | `Page_Load` 38-46 | DASH-2 | label | none | C |
| DASH-4 | Credit watch lists every active customer with an open balance, the share of the credit limit it uses to 0.1%, NEAR LIMIT from 80% and OVER LIMIT above 100%, highest share first. | `Page_Load` 48-67 | Customers, Orders | grid | open balance: see Copies | B |
| DASH-5 | Low stock lists the products not discontinued with fewer units than the threshold (10), fewest first, with a reorder that brings each one to three times the threshold. | `Page_Load` 69-78 | Products; `Inventory.LowStockThreshold` | grid | none | B |

### The whole site (`Site.Master.cs`)

| ID | What it decides | Lives in | Reads | Writes | Other copies | Pinned in |
| --- | --- | --- | --- | --- | --- | --- |
| SITE-1 | Everyone starts as Clerk and can switch to Manager in the page header. The role decides DETAIL-3 and is written in the log. | `Page_Load` 11-14, `ddlRole_SelectedIndexChanged` 20-24 | session | session | none | B |

SITE-1 stays in the web project: the role is session state. The rules that need it receive it as
a parameter.

### What stays in the pages

These are not rules, so they stay: reading controls, the order id from the query string and the
role from the session; writing values as text with `Money.Format`, `TextUtil.Stamp` and
`Units.FormatWeight`; `Server.HtmlEncode`; the notes column of the order list (the first line, cut
to 40 characters); the product label "SKU - Name (price)"; the footer; the style of a flagged row;
which panel shows; and turning a result into a message.

## Copies

| Rule | Where | Do the copies agree? |
| --- | --- | --- |
| Discount, promo codes, shipping, tax (ENTRY-9 to ENTRY-11) | `btnCalculate_Click` and `btnSubmit_Click` | **No**, by reading, in three places. Tax: Calculate rounds half a cent up (`Money.RoundCurrency`), Submit to the even cent (`Math.Round`). SPRING5: only Calculate knows it; Submit gives no discount for it and saves the code. An unknown code: Calculate says "Promo code not recognized."; Submit saves it without a word. The rest agrees: the tier discount, SAVE10, FREESHIP and WELCOME25 give the same amounts, and shipping, the tax rates and the taxable amount are the same. |
| Open balance and open orders (ENTRY-4, ENTRY-13 twice, DASH-4, LIST-2, DASH-1) | four SQL statements, two C# conditions | **No.** Five count orders that are new, on hold or approved. The dashboard's "Open orders" figure counts new and approved, next to a figure for the held ones. |
| Ship date (ENTRY-12, DETAIL-2) | Calculate, Submit (e-mail), order detail | Yes, by reading. Calculate uses the time of the click; Submit and the order detail use the time the order was saved. |
| Credit check (ENTRY-13) | Calculate, Submit | Yes, by reading. |
| Sums over the lines: merchandise, clearance, safety gear, weight (ENTRY-7, ENTRY-9 to ENTRY-11) | `BindCart` (weight only), Calculate, Submit | Yes, by reading. |
| A customer and at least one line are needed (ENTRY-14, ENTRY-17) | Calculate, Submit | Yes, by reading: the same checks and messages. |
| "Late" (LIST-3, DETAIL-2) | order list, order detail | Not copies: one word for two rules. LATE TO SHIP is an approved order older than twice the stale limit. LATE is any open order past its promised ship date. |

## Hidden inputs

| Input | Read by | Becomes |
| --- | --- | --- |
| The clock: 8 reads of `DateTime.Now` | ENTRY-9 (SPRING5), ENTRY-12, ENTRY-14 to ENTRY-16, DETAIL-2, DETAIL-4, LIST-3, DASH-2, the footer | `IClock` |
| The session: the cart | ENTRY-5 to ENTRY-8, ENTRY-14, ENTRY-17 | stays in the page; the rules take and return a `Cart` |
| The session: the role | DETAIL-3; `Acme.Common.Log` reads it too | stays in the page; a parameter |
| Configuration | LIST-3, DASH-5 | `IListSettings`, `IStockSettings` |
| The culture | every amount and date written; the customer sort (ENTRY-1); upper-casing the promo code (ENTRY-9); the month in the order number (ENTRY-15); the ship date in the e-mail (ENTRY-16); reading the order date in the list (LIST-3) | `ISiteCulture`; amounts and dates written by the rules go through `IMoneyText` and `IStampText` |
| Money arithmetic in `Acme.Common` | ENTRY-6, ENTRY-9, ENTRY-11 (Calculate's rounding), DETAIL-5 | `ICurrencyRounding`, `IPercentages` |
| The database: 27 calls | almost every rule | one role interface for each need, below |
| Mail: 2 calls | ENTRY-16, DETAIL-4 | `ICustomerMail` |
| The log: 7 calls | ENTRY-14, ENTRY-16, DETAIL-3 to DETAIL-5, LIST-1 | `IActivityLog`, `IFailureLog` |

## Proposed interfaces

One interface for each role a caller needs, named for that need. The business library owns them
all and references nothing but the base class library. A class depends only on interfaces whose
members it calls; where it would not, the interface is split, so no unit test fakes a member its
subject never uses. Signatures use plain types: `decimal` for money, `DateTime`, `int`, `string`,
and small classes the business library defines (`Cart`, `CartLine`, `Customer`, `Product`,
`OrderRequest`, `OrderQuote` and so on). The page keeps the cart in the session as a `Cart`
instead of a `DataTable`; the sums over its lines (ENTRY-7 and the start of the pricing) are
members of `Cart`.

### What the pages call

Implemented in `Acme.OrderDesk.Business`. A handler reads its controls, makes one of these calls
and writes the result.

| Interface | Members | Called by | Rules |
| --- | --- | --- | --- |
| `IOrderEntryChoices` | `IList<Customer> Customers()`, `IList<Product> Products()`, `IList<string> ShipStates()` | OrderEntry `Page_Load` | ENTRY-1 to ENTRY-3 |
| `ICustomerSummary` | `CustomerSummary For(int customerId)` | OrderEntry `ddlCustomer_SelectedIndexChanged` | ENTRY-3, ENTRY-4 |
| `ICartEditor` | `CartChange Add(Cart cart, string productId, string quantity)`, `Cart Remove(Cart cart, int lineIndex)` | OrderEntry `btnAdd_Click`, `gvCart_RowCommand` | ENTRY-5, ENTRY-6, ENTRY-8 |
| `IOrderQuotes` | `OrderQuote Quote(OrderRequest request)` | OrderEntry `btnCalculate_Click` | ENTRY-17, with Calculate's copy of ENTRY-9 to ENTRY-11 |
| `IOrderSubmission` | `SubmitResult Submit(OrderDraft draft)` | OrderEntry `btnSubmit_Click` | ENTRY-14, ENTRY-16 |
| `IOrderDetails` | `OrderDetails Find(int orderId)` | OrderDetail `LoadOrder` | DETAIL-1, DETAIL-2 |
| `IOrderApproval` | `ActionResult Approve(int orderId, string role)` | OrderDetail `btnApprove_Click` | DETAIL-3 |
| `IOrderShipment` | `ActionResult Ship(int orderId)` | OrderDetail `btnShip_Click` | DETAIL-4 |
| `IOrderCancellation` | `ActionResult Cancel(int orderId)` | OrderDetail `btnCancel_Click` | DETAIL-5 |
| `IOrderList` | `OrderListResult Find(string status, string nameContains)`, `CsvResult Export(string status, string nameContains)` | Orders `BindOrders`, `btnExport_Click` | LIST-1 to LIST-4 |
| `IDeskFigures` | `DeskFigures Read()` | Default `Page_Load` | DASH-1 to DASH-3 |
| `ICreditWatch` | `IList<CreditWatchRow> Rows()` | Default `Page_Load` | DASH-4 |
| `IReorderList` | `IList<ReorderRow> Rows()` | Default `Page_Load` | DASH-5 |

### Rules the business library calls itself

Implemented in `Acme.OrderDesk.Business` and used by the classes above. The first five are the
pure calculations that move first. Where the two pricing copies agree, the rule is here once and
both use it. Where they differ, each copy keeps its own code: Calculate's in the class behind
`IOrderQuotes`, Submit's behind `ISavedOrderPricing`.

| Interface | Members | Called by | Rules |
| --- | --- | --- | --- |
| `IQuantityBreaks` | `PricedLine Price(string category, int quantity, decimal unitPrice)` | cart editor | ENTRY-6 |
| `ITierDiscounts` | `decimal For(string tier, decimal discountable)` | quotes; saved-order pricing | ENTRY-9, the tier discount |
| `IShippingRates` | `decimal Charge(double weight, decimal net, bool freeShipping, bool rush, string state)` | quotes; saved-order pricing | ENTRY-10 |
| `ITaxRates` | `decimal Rate(string state)`, `decimal Taxable(string state, decimal net, decimal safety, decimal shipping)` | quotes; saved-order pricing | ENTRY-11 up to the rounding, which differs and stays with each copy |
| `IShipDates` | `DateTime Promised(DateTime placed, bool rush)` | quotes; submission; order details | ENTRY-12 |
| `ICreditCheck` | `CreditDecision Check(int customerId, decimal creditLimit, decimal orderTotal)` | quotes; submission | ENTRY-13 |
| `ISavedOrderPricing` | `OrderPricing Price(OrderRequest request, Customer customer)` | submission | Submit's copy of ENTRY-9 to ENTRY-11 |
| `IOrderNumbers` | `string Next(DateTime placed)` | submission | ENTRY-15 |

### What the rules need from outside

Declared in `Acme.OrderDesk.Business`, implemented in `Acme.OrderDesk.Adapters`.

| Interface | Members | Used by | The adapter wraps |
| --- | --- | --- | --- |
| `IClock` | `DateTime Now { get; }` | quotes (SPRING5, ship date), submission, shipment, order details, order list, desk figures | `DateTime.Now` |
| `ISiteCulture` | `CultureInfo Culture { get; }` | entry choices (the sort), quotes and saved-order pricing (the code), order numbers, submission (the e-mail), order list (reading the order date) | `CultureInfo.CurrentCulture` |
| `IListSettings` | `int StaleAfterDays { get; }` | order list | `AppConfig` |
| `IStockSettings` | `int LowStockThreshold { get; }` | reorder list | `AppConfig` |
| `ICurrencyRounding` | `decimal RoundCurrency(decimal amount)` | quantity breaks, quotes (tax) | `Money.RoundCurrency` |
| `IPercentages` | `decimal PercentOf(decimal amount, decimal percent)` | tier discounts, quotes, saved-order pricing, cancellation | `Money.PercentOf` |
| `IMoneyText` | `string Format(decimal amount)` | submission (e-mail, log), cancellation (log, message) | `Money.Format` |
| `IStampText` | `string Stamp(DateTime value)` | submission, shipment (e-mails) | `TextUtil.Stamp` |
| `IActivityLog` | `void Info(string message)` | submission, approval, shipment, cancellation | `Log.Info` |
| `IFailureLog` | `void Error(string message, Exception ex)` | submission, shipment, order list | `Log.Error` |
| `ICustomerMail` | `void Send(string to, string subject, string htmlBody)` | submission, shipment | `Mailer.Send` |
| `IActiveCustomers` | `IList<Customer> All()` | entry choices | `Database` |
| `ICustomerLookup` | `Customer Find(int customerId)` | customer summary, quotes, submission | `Database` |
| `IOpenBalances` | `decimal OpenBalance(int customerId)` | customer summary, credit check | `Database` |
| `IOrderHistory` | `int CountNotCancelled(int customerId)` | quotes, saved-order pricing (WELCOME25) | `Database` |
| `IProductsForSale` | `IList<Product> All()` | entry choices | `Database` |
| `IProductLookup` | `Product Find(int productId)` | cart editor | `Database` |
| `IStockCheck` | `int UnitsInStock(int productId)` | submission | `Database` |
| `IOrderNumberSource` | `int HighestSequence(string prefix)` | order numbers | `Database` |
| `INewOrders` | `long Save(NewOrder order)` | submission | `Database`: the order, its lines, the stock, in that order |
| `IApprovals` | `OrderSnapshot Find(int orderId)`, `void MarkApproved(int orderId, string role)` | approval | `Database` |
| `IShipments` | `OrderSnapshot Find(int orderId)`, `void MarkShipped(int orderId, DateTime at)` | shipment | `Database` |
| `ICancellations` | `OrderSnapshot Find(int orderId)`, `void PutStockBack(int orderId)`, `void MarkCancelled(int orderId, decimal fee)` | cancellation | `Database` |
| `IOrderRecords` | `OrderRecord Find(int orderId)`, `IList<OrderLineRecord> Lines(int orderId)` | order details | `Database` |
| `IOrderFigures` | `IList<OrderFigure> All()` | desk figures | `Database` |
| `ICreditExposure` | `IList<CustomerExposure> ActiveCustomers()` | credit watch | `Database` |
| `IStockLevels` | `IList<StockItem> Below(int threshold)` | reorder list | `Database` |
| `IOrderSearch` | `IList<OrderRow> Find(string status, string nameContains)` | order list | `Database` |
| `IOrderCsv` | `byte[] Export(string status, string nameContains)` | order list | `Database`, `CsvExport` |

That makes 50 interfaces, 42 of them with one member. Which statuses count as "open" is written
in four SQL statements and one C# condition that agree, so the business library names that set
once and the adapters build their queries from it. The dashboard's own set keeps its own name.

## Order of extraction

1. **Pure calculations**, with no database, clock or configuration: quantity breaks (ENTRY-6), the
   sums over the lines (ENTRY-7), tier discounts, shipping (ENTRY-10), tax rate and taxable amount
   (ENTRY-11), ship dates (ENTRY-12).
2. **Rules that need the database, the clock or configuration**: the cart editor (ENTRY-5,
   ENTRY-8), the customer summary (ENTRY-3, ENTRY-4), the credit check (ENTRY-13), order numbers
   (ENTRY-15), Submit's pricing, the order entry choices (ENTRY-1 to ENTRY-3), the order list and
   export (LIST-1 to LIST-4), the dashboard (DASH-1 to DASH-5), the order details (DETAIL-1,
   DETAIL-2).
3. **Handlers that tie rules together**: Calculate (ENTRY-17), Submit (ENTRY-14, ENTRY-16), and
   approve, ship and cancel (DETAIL-3 to DETAIL-5).

When LIST-1 moves, its statement takes the search text and the status as parameters, in a commit
of its own. That closes a security hole, which the ground rules allow, and it changes what a
search for a name with an apostrophe shows. The other statements that glue values in take ids,
the status filter and the role. Only values the page itself listed can reach them: a drop-down's
`SelectedValue` is always one of its own items, whatever the browser posts. They move as they
are, and the adapters take ids as numbers.

## Projects

| Project | Targets | References |
| --- | --- | --- |
| `src/Acme.OrderDesk.Business` | net48 | the base class library only |
| `src/Acme.OrderDesk.Adapters` | net48 | Business, Acme.Common, Acme.Data |
| `tests/Acme.OrderDesk.Business.Tests` | net48 | Business, with hand-written fakes |
| `tests/Acme.OrderDesk.Adapters.Tests` | net48 | Adapters, with a real database file |
| `tests/Acme.OrderDesk.Web.HttpTests` | net10.0: it only speaks HTTP | none of the above; it drives the site under IIS Express in CI |
| `tests/golden` | data files | the cases both suites use |

The pages get their objects from one static class in the web project, `Services`.

## For the review

1. **Many small interfaces.** 50 interfaces, 42 with one member, because the ground rules split an
   interface whenever a test would fake a member its subject never calls. Fewer, wider ones are
   possible; their fakes would carry members the subject never calls.
2. **Money arithmetic goes through two interfaces.** Rounding to the cent and taking a percentage
   live in `Acme.Common.Money`, which the business library may not reference.
   `ICurrencyRounding` and `IPercentages` wrap them, so each rule stays in one place, and so does
   what Phase 1 did to keep them the same on .NET 10. The alternative is to copy two one-line
   methods into the business library.
3. **Expected values for clock boundaries.** Everywhere else, expected values are captured from
   the running application. A clock boundary that no CI run reaches (2 PM sharp, a weekend, May
   31 2026, the first of a month) can only be written from the code. The tests that do this are
   marked.
4. **One planned behavior change.** The order search gets parameters. A search for O'Brien will
   find O'Brien Builders instead of showing a database error. It gets its own commit and an entry
   in `behavior-changes.md`.

## Status

Part C moved the rules in the order above, one commit each, and CI ran every commit.

| Rules | Now in | Called by |
| --- | --- | --- |
| ENTRY-1 to ENTRY-3 | `OrderEntryChoices` | OrderEntry `Page_Load` |
| ENTRY-3, ENTRY-4 | `CustomerSummaries` | OrderEntry `ddlCustomer_SelectedIndexChanged` |
| ENTRY-5 to ENTRY-8 | `CartEditor`, `QuantityBreaks`, `Cart` | OrderEntry `btnAdd_Click`, `gvCart_RowCommand`, `BindCart` |
| ENTRY-9 to ENTRY-13, ENTRY-17 | `OrderQuotes` (Calculate's copy), `TierDiscounts`, `ShippingRates`, `TaxRates`, `ShipDates`, `CreditCheck` | OrderEntry `btnCalculate_Click` |
| ENTRY-14 to ENTRY-16 | `OrderSubmission`, `SavedOrderPricing` (Submit's copy), `OrderNumbers` | OrderEntry `btnSubmit_Click` |
| DETAIL-1, DETAIL-2 | `OrderDetailsReader` | OrderDetail `LoadOrder` |
| DETAIL-3 to DETAIL-5 | `OrderApproval`, `OrderShipment`, `OrderCancellation` | OrderDetail `btnApprove_Click`, `btnShip_Click`, `btnCancel_Click` |
| LIST-1 to LIST-4 | `OrderList` | Orders `BindOrders`, `btnExport_Click` |
| DASH-1 to DASH-3 | `DeskFiguresReader` | Default `Page_Load` |
| DASH-4 | `CreditWatch` | Default `Page_Load` |
| DASH-5 | `ReorderList` | Default `Page_Load` |
| SITE-1 | stays in `Site.Master.cs`, as planned | |

What changed from the proposal:

- The result of approving, shipping and cancelling is `OrderActionResult`, not `ActionResult`, a
  name ASP.NET MVC already uses.
- The check that an order has a customer and a line, the same in Calculate and Submit, is in one
  place, `OrderChecks`, which both call. It is internal, so it adds no interface.
- `OrderRequest.CustomerId` is empty when no customer is chosen, instead of an id.
- LIST-1 takes its search text and status as parameters, in a commit of its own, as planned.

What the pages still do: read their controls, the order id from the query string, the role and
the cart from the session; turn a result into words and styles (a flag, a note under shipping, a
message); write values with `Money.Format`, `TextUtil.Stamp` and `Units.FormatWeight`; bind the
grids; send the CSV file; and choose which panel shows. `Global.asax.cs` still creates the database
and logs unhandled errors. The code-behind of the four pages went from 914 lines to 414, and
`Site.Master.cs` did not change:

| Page | Before | After |
| --- | --- | --- |
| `OrderEntry.aspx.cs` | 531 | 165 |
| `OrderDetail.aspx.cs` | 185 | 115 |
| `Orders.aspx.cs` | 117 | 88 |
| `Default.aspx.cs` | 81 | 46 |

## Seen while reading

Each of these moves to `findings.md` once a test shows it. None will be fixed except the search,
which is a security hole. All of them are now in `findings.md`, Phase 2, with their tests.

| Where | What the code does | Rules |
| --- | --- | --- |
| Calculate and Submit | The quote and the saved order can differ by a cent: the two copies round half a cent of tax differently. | ENTRY-11 |
| Calculate and Submit | SPRING5 was quoted but never applied to a saved order, which still records the code. | ENTRY-9 |
| Submit | An unknown promo code is saved on the order without a word. | ENTRY-9 |
| Dashboard | "Open orders" leaves held orders out. Everywhere else they count as open. | DASH-1 |
| Dashboard | The trend compares this month so far with the whole of last month. | DASH-3 |
| Dashboard | A customer with a credit limit of 0 shows 0.0% used and no flag, whatever the balance. | DASH-4 |
| Tax | In TX and FL the safety lines are subtracted at their full price from a net that has already been discounted. On a discounted order, the taxable amount comes out lower by the safety lines' share of the discount. | ENTRY-11 |
| Weight | Weights are added as binary floating-point numbers. 90 x SF-3001 at 1.1 lb comes to 99.00000000000001 lb, which bills 30 pounds over 70 instead of 29: $0.45 more. | ENTRY-7, ENTRY-10 |
| Order entry | The price is taken when a line is added. Submit checks the stock again but not the price. | ENTRY-5, ENTRY-14 |
| Order numbers | Two orders submitted at the same moment can get the same number: nothing in the database keeps order numbers unique. | ENTRY-15 |
| Submit, cancel | Several writes without a transaction: a failure halfway leaves the stock and the orders out of step. | ENTRY-14, DETAIL-5 |
| Submit | The 500-character limit counts the spaces that are trimmed off before the notes are saved. | ENTRY-14 |
| E-mails | Customer and product names go into the HTML without encoding. | ENTRY-16, DETAIL-4 |
| Header | Anyone can act as a manager: the role is a drop-down. | SITE-1, DETAIL-3 |
| Order search | The search text is pasted into the SQL. A name with an apostrophe fails the search, and the text can change the query. | LIST-1 |
| Order search | A failed search shows the database's own message on the page. | LIST-1 |
| Order list, order detail | "Late" means two different things. | LIST-3, DETAIL-2 |
| Order list | The order date is read with the culture's rules here and with the invariant culture everywhere else. | LIST-3 |

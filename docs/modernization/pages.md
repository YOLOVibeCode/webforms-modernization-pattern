# The pages (Phase 4)

Phase 4, step 1, for each page: what the Web Forms page shows and does, and where that lives in
the new front end. The ids are the Web Forms control ids. The new pages keep them, so the golden
journeys read both sites the same way. The pages were built in this order, simplest first.

## Site.Master: the header and the footer, on every page

| Shows | Id | From |
| --- | --- | --- |
| Links to the dashboard, the order list and a new order | | markup |
| The role: Clerk or Manager (SITE-1) | `ddlRole` | `ShellViewModel.Role` |
| "Acme OrderDesk 3.2 \| " and the time of the page | `lblFooter` | `ShellViewModel.Footer` |

| Does | Web Forms | New front end |
| --- | --- | --- |
| Starts everyone as Clerk | `Session["Role"] = "Clerk"` when empty | `ActingRole`, one for each connection |
| Switches the role | `ddlRole_SelectedIndexChanged`: stores it in the session, redirects to the same address | `ShellViewModel.Role`: stores it in `IActingRole`, raises `RoleSwitched`; the layout starts the page again |

`Global.asax` made the database at start-up and logged unhandled errors. `Program.cs`
(`OrderDeskHost.Start`) and `LoggedErrorBoundary` do the same.

## Default.aspx: the dashboard

| Shows | Id | From |
| --- | --- | --- |
| Open orders, orders on credit hold (DASH-1) | `lblOpenOrders`, `lblOnHold` | `DashboardViewModel.OpenOrders`, `OnHold` |
| Sales this month (DASH-2) | `lblMonthToDate` | `MonthToDate` |
| The trend: "+189% vs last month" or "no sales last month" (DASH-3) | `lblTrend` | `Trend` |
| Credit watch, with OVER LIMIT and NEAR LIMIT (DASH-4) | `gvCredit` | `CreditWatch` |
| Low stock and the suggested reorder (DASH-5) | `gvLowStock` | `LowStock` |

It does nothing but show: `Load` reads `IDeskFigures`, `ICreditWatch` and `IReorderList`. The
page rounded the trend itself, with `Math.Round`: arithmetic, so a rule, which Phase 2 left in
the page. It moved to `DeskFigures.ChangeInWholePercent`, test-first, before the view model was
written.

## Orders.aspx: the order list

| Shows | Id | From |
| --- | --- | --- |
| Why a search or an export failed | `lblError` | `OrderListViewModel.Error` |
| The status to find and part of a customer's name | `ddlStatus`, `txtSearch` | `Status`, `Search` |
| "7 order(s), $2,402.75 not yet shipped" (LIST-2) | `lblCount` | `Count` |
| The orders, newest first, with a link to each (LIST-1) | `gvOrders` | `Rows` |
| The flags: CREDIT HOLD, STALE n days, LATE TO SHIP, and the colour of the row (LIST-3) | `gvOrders` | `OrderListLine.Flag`, `RowClass` |
| The first line of the notes, cut at 40 characters | `gvOrders` | `OrderListLine.Notes` |

| Does | Web Forms | New front end |
| --- | --- | --- |
| Finds every order when it opens | `Page_Load`, not a postback | `Load` |
| Finds what the fields ask for | `btnFilter_Click` | `FindCommand` |
| Sends what they find as orders.csv (LIST-4) | `btnExport_Click`: writes the file as the response | `ExportCommand`: `IFileDownload`, which the app does with a little JavaScript |
| Leaves the list as it was when an export fails | the grid's view state | `Rows` and `Count` are not touched |

The page held no rule: the flags, the notes and the totals already came from `IOrderList`.

## OrderDetail.aspx: one order

| Shows | Id | From |
| --- | --- | --- |
| The order number | `lblOrderNumber` | `OrderDetailViewModel.OrderNumber` |
| What the last action did or why it was refused; "Order not found." | `lblAction` | `Action` |
| Customer and tier, when placed, status and who approved it | `lblCustomer`, `lblPlaced`, `lblStatus` | `Customer`, `Placed`, `Status` |
| Where it ships, RUSH, the promised or shipped date, LATE (SHIP-1, SHIP-2) | `lblShipTo`, `lblShipDate` | `ShipTo`, `ShipDate` |
| The promo code or "none"; the notes, a line each | `lblPromo`, `lblNotes` | `Promo`, `NoteLines` |
| The lines | `gvLines` | `Lines` |
| Merchandise, discount, shipping ("FREE" when nothing), tax, total | `lblMerchandise` to `lblTotal` | `Merchandise` to `Total` |

| Does | Web Forms | New front end |
| --- | --- | --- |
| Shows the order the address names, or only "Order not found." | `Page_Load`, not a postback: `pnlOrder` hidden | `Load(id)`: `Found` is false |
| Approves it, as the role chosen (APPR-1 to APPR-4) | `btnApprove_Click`, with `Session["Role"]` | `ApproveCommand`, with `IActingRole` |
| Marks it shipped (SHIP-3) | `btnShip_Click` | `ShipCommand` |
| Cancels it, with the restocking fee (CANC-1 to CANC-3) | `btnCancel_Click` | `CancelCommand` |
| Leaves the order as shown when an action is refused; shows it again when one is done | the labels' view state; `LoadOrder()` | `Act`: `Show()` only when done |

The page held no rule: who may approve, what may be shipped or cancelled and the fee are the
business library's, and the dates come with the order from `IOrderDetails`.

## OrderEntry.aspx: a new order

| Shows | Id | From |
| --- | --- | --- |
| Why the last action was refused | `lblError` | `OrderEntryViewModel.Error` |
| The customers, and the chosen one's tier, credit limit, open balance, TAX EXEMPT (ENTRY-1) | `ddlCustomer`, `lblCustomerInfo` | `Customers`, `CustomerId`, `CustomerInfo` |
| The products as "SKU - name (price)", the quantity | `ddlProduct`, `txtQuantity` | `Products`, `ProductId`, `Quantity` |
| The lines, each with Remove; how many and their weight (CART-1 to CART-6) | `gvCart`, `lblWeight` | `CartLines`, `Weight` |
| Ship to, rush, promo code, notes | `ddlShipState`, `chkRush`, `txtPromo`, `txtNotes` | `ShipState`, `Rush`, `Promo`, `Notes` |
| The totals, the promo's message, the ship date, the credit hold warning (QUOTE-1 to QUOTE-9) | `pnlTotals`: `lblMerchandise` to `lblCredit` | `TotalsVisible`, `Merchandise` to `Credit` |
| "Order SO-... saved." and a link to it (SUBMIT-1 to SUBMIT-6) | `pnlConfirmation`: `lblConfirmation`, `lnkOrder` | `Submitted`, `Confirmation`, `OrderLink` |

| Does | Web Forms | New front end |
| --- | --- | --- |
| Offers the choices and starts a new order when it opens | `Page_Load`, not a postback: `Session["Cart"] = NewCart()` | `Load`: `IOrderEntryCart.Cart = new Cart()` |
| Shows the customer's terms and selects their home state | `ddlCustomer_SelectedIndexChanged`, an automatic postback | the `CustomerId` setter |
| Adds a line; the quantity goes back to 1 | `btnAdd_Click` | `AddLineCommand` |
| Removes a line | `gvCart_RowCommand` | `RemoveLineCommand` |
| Quotes the order | `btnCalculate_Click` | `CalculateCommand` |
| Saves the order and shows the confirmation instead of the form | `btnSubmit_Click` | `SubmitCommand` |

Each action clears the error first and hides the totals, as each postback did; choosing a
customer clears the error even when the customer is the same one, as its postback did. The
page held no rule: every check, price, discount, tax and shipping charge is the business
library's. One thing the browser did is now the view model's: a form post sent a line break
in the notes as CR LF, so the notes are stored that way still (`AsPosted`).

## On every page: what ASP.NET refused before the page ran

ASP.NET checked each posted value before any page's code ran, and answered with its error page:
a value a list did not offer (event validation), and text with a "<" before a letter, "!", "/"
or "?", or a "&#" (request validation), in a field or in the address. No page asked for either,
and the business library relies on both (`findings.md`, Phase 4, 2). The view models make the same
checks, with `Posted`, before they ask anything of the business library:

| Refuses | Web Forms | New front end |
| --- | --- | --- |
| A role, status, customer, product or state the list did not offer | event validation | the property's setter: `Roles`, `Statuses`, `Customers`, `Products`, `ShipStates` |
| Markup in the search, the quantity, the promo code or the notes | request validation, on every postback | each command, before it runs |
| Markup in the order id of the address | request validation | `OrderDetailViewModel.Load` |

A refusal is an exception, as it was. The page shows "Something went wrong. It has been written to
the log." and the error is logged; a refused role takes the whole window. `WhatTheSiteRefuses`, in
the HTTP suite, shows the Web Forms side.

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

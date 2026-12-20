# Golden cases

What the legacy site does, written down as data before any of its code moves. Phase 2, Part B.
The HTTP suite in `tests/Acme.OrderDesk.Web.HttpTests` plays every case against the running
site, from a freshly seeded database, and fails when the site shows or stores anything else.
Part C moves the rules out of the pages with these cases passing after every commit, and the
later phases play the same cases against the new front end.

## The files

| File | What it covers |
| --- | --- |
| `order-entry.json` | The new-order page: customers, lines, discounts, shipping, tax, credit, submitting. |
| `order-detail.json` | One order, and approving, shipping and cancelling it. |
| `order-list.json` | Finding orders and exporting them. |
| `dashboard.json` | The dashboard, and the role in the page header. |
| `catalog.json` | The customers, products and orders a new database holds. |

A case has a `name`, the inventory `rules` it covers (`docs/modernization/inventory.md`), the
`steps` a person takes, and under `expected` one record per step: what the site showed and
stored once that step was done. A test checks that every rule in the inventory has a case.

## Steps

Each step is one request, made the way a browser makes it: a page is fetched, and a button or
an automatic postback posts its form back with the view state.

| Step | Fields |
| --- | --- |
| `open` | `path` |
| `choose customer` | `customer`: the customer's id, or `""` for none |
| `add line` | `product`: the product's id, `quantity`: the text typed |
| `remove line` | `line`: the row, from 0 |
| `calculate`, `submit` | `shipState`, `rush`, `promo`, `notes`: each optional, what is typed or chosen before the click |
| `view order` | `order`: an id, a text, `"last"` for the order the case created last, or absent |
| `approve`, `ship`, `cancel` | none |
| `switch role` | `role` |
| `find orders`, `export orders` | `status`, `search` |

A step with `browser` runs in that browser, with its own cookies and session; the default is
`"A"`. Fields left out keep the value the page holds.

## A record

| Key | What it holds |
| --- | --- |
| `status`, `path` | The HTTP status, and the address the browser ended on. |
| `labels` | The text of every label on the page, by control id. Labels inside a grid are read with the grid. |
| `links` | The address of every link that has an id. |
| `fields` | Text boxes as they were filled in when the page came back; check boxes as `checked` or `""`. |
| `selects`, `options` | The value chosen in each drop-down; the choices themselves, when a page is opened. |
| `grids` | Each grid's rows, header first, as text, with the row classes that color them. |
| `file` | A download instead of a page: content type, disposition, size and lines (the CSV export, read as Windows-1252). |
| `changes` | What the step stored: rows added, changed (before and after) or removed in Orders, OrderLines and Products. |
| `mail` | E-mails the site dropped in its pickup folder: from, to, subject, body. |
| `log` | Lines the site added to its log. The stack trace of an error is left out: it names the methods and source lines the code runs in, which is what Part C changes. |
| `clock` | See below. Never compared. |

## What depends on the day

Some of what the site shows depends on when it runs. Before a record is compared, those parts
are replaced by a placeholder, and the text as the site showed it is kept under `clock`:

| Placeholder | Replaces |
| --- | --- |
| `{order 1}`, `{order 2}` | The numbers of the orders the case created, in the order it created them. |
| `SO-{yyyyMM}-0005` | The month in the number of a seeded order: the seed dates its orders back from the day it runs. |
| `{stamp}` | A time to the minute, such as `12/20/2026 3:45 PM`: the page footer, the log, when an order was placed or shipped. |
| `{datetime}` | A time as the database stores it, `2026-12-20 15:45:12`. |
| `{date}` | A day such as `Friday, December 11`: when an order ships. " - LATE" after it is removed too, since whether a date is past depends on today. |
| `{depends on today}` | The dashboard's sales this month and its trend. |

Nothing else is changed. The rules that depend on the day itself (ship dates, LATE, stale
orders, the month in an order number, the dashboard's month and trend) are pinned in Part C by
unit tests with a fake clock; what the site showed under `clock`, with the server's time from the
page footer, is where those tests can find real examples.

## Recording

The expected values were recorded from the untouched site, never written by hand. To record
again, run the CI workflow by hand with `record-golden` checked:

    gh workflow run ci.yml --ref <branch> -f record-golden=true

The run plays every case without comparing and writes complete files to
`tests/Acme.OrderDesk.Web.HttpTests/bin/Release/net10.0/actual/`, kept in the run's
`test-results-and-packages` artifact. Read them before copying them here: a recorded error page
is a recording of an error. On a Windows machine with IIS Express and .NET Framework 4.8, the
same works locally with the environment variable `GOLDEN_RECORD=1`.

A change to an expected value is a change to what the site does. It is made only by recording,
in the commit that changes the behavior, with a line in `docs/modernization/behavior-changes.md`
that names the cases.

## Running

    msbuild Acme.OrderDesk.sln -restore -p:Configuration=Release
    dotnet test tests\Acme.OrderDesk.Web.HttpTests\Acme.OrderDesk.Web.HttpTests.csproj -c Release --no-build

The suite starts the site under IIS Express on port 5081, deletes its database, mail and logs
first, and lets the site create and seed a new database. Off Windows the cases report themselves
skipped; in CI they must run. When a case does not match, the test lists the differences and the
run writes what the site did to its `actual/` folder.

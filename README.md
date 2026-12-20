# Web Forms modernization pattern

A small, working ASP.NET Web Forms application on .NET Framework 4.8, written the way such
applications were written in 2012, and used as the starting point for a step-by-step
modernization to the current .NET LTS release.

**Acme OrderDesk** is the order entry screen of a fictional wholesale supplier. It works, people
depend on it, and nobody wants to touch it: the pricing, tax, shipping and credit rules live inside
button click handlers, next to the SQL and the HTML.

> This code is bad on purpose. It concatenates SQL, keeps a `DataTable` in session, and has no tests.
> Do not deploy it and do not copy from it.

## The pattern

The application is modernized in small phases. Each phase changes one thing, ends with the legacy
application still working, and leaves tests behind that prove it.

| Phase | What changes | What proves it |
| --- | --- | --- |
| 0 | Nothing. The legacy application gets a build and a smoke test. | CI on Windows |
| 1 | The shared libraries build for .NET Framework 4.8 and .NET 10. | One test suite, passing on both |
| 2 | Business rules move out of the pages into a library, behind small interfaces. | Tests against the running pages, written before each move |
| 3 | The business library builds for .NET Framework 4.8 and .NET 10. | The same unit tests, passing on both |
| 4 | A new front end on .NET 10 with MVVM replaces the pages. | View model tests, and the same journeys compared with the old pages |

Two disciplines run through every phase: tests are written first, and interfaces stay small.
The prompt for each phase is in [`prompts/`](prompts/README.md).

This branch holds the starting point only. Nothing has been migrated here.

## What is in the repository

| Path | What it is |
| --- | --- |
| `src/Acme.OrderDesk.Web` | The Web Forms application: four pages and a master page. Classic project format, .NET Framework 4.8. |
| `src/Acme.Common` | Shared company library, shipped as the NuGet package `Acme.Common`: configuration, logging, mail, money and text helpers. |
| `src/Acme.Data` | Shared company library, shipped as the NuGet package `Acme.Data`: one-line ADO.NET access, CSV export, first-run database setup. |
| `prompts/` | The rules and the prompt for each phase of the pattern. |
| `scripts/smoke.ps1` | Starts the site under IIS Express and walks the main flows. |
| `.github/workflows/ci.yml` | Builds, compiles every page, packs the two libraries and runs the smoke test on Windows. |

The web application references the two libraries as projects so that the repository runs after a
clone. Both libraries still carry their own `.nuspec`, and CI packs them, because in a real company
they arrive from an internal feed.

The database is a SQLite file created under `App_Data` on first run, with demo data dated relative
to that day.

## The pages

| Page | What it does | Rules buried in its code-behind |
| --- | --- | --- |
| `Default.aspx` | Dashboard | Open and held order counts, sales this month against last month, credit watch, low stock and suggested reorder |
| `Orders.aspx` | Order list, search, CSV export | Which orders are stale, late or on hold; open value |
| `OrderEntry.aspx` | Enter an order | Quantity breaks, tier discounts, promo codes, shipping by weight, sales tax by state, credit hold, order numbering, stock, confirmation e-mail |
| `OrderDetail.aspx` | Approve, ship, cancel | Who may approve what, when an order may ship, restocking fees, promised ship date |

## Run it

On Windows with Visual Studio 2022 or later (ASP.NET and web development workload):

1. Open `Acme.OrderDesk.sln`.
2. Set `Acme.OrderDesk.Web` as the startup project and press F5.

From a Developer PowerShell prompt:

```powershell
msbuild Acme.OrderDesk.sln -restore
& "$env:ProgramFiles\IIS Express\iisexpress.exe" /path:"$PWD\src\Acme.OrderDesk.Web" /port:5080
```

Then open `http://localhost:5080/`. To check the main flows end to end:

```powershell
./scripts/smoke.ps1
```

To start over with fresh demo data, stop the site and delete `src/Acme.OrderDesk.Web/App_Data/orderdesk.db`.

## Build it without Windows

.NET Framework applications run only on Windows, but the code compiles anywhere the .NET SDK is
installed:

```bash
dotnet msbuild Acme.OrderDesk.sln -restore
```

`Directory.Build.targets` supplies the .NET Framework 4.8 reference assemblies for that case. This
is a compile check only. Running the site, and therefore every real test of it, needs Windows, which
is what the CI workflow is for.

## License

MIT. See [LICENSE](LICENSE).

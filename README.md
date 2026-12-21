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

All four phases have been run here. `Acme.Common` and `Acme.Data` build for .NET Framework 4.8
and for .NET 10 from one source tree (Phase 1). The business rules have left the pages for
`Acme.OrderDesk.Business`, which reaches the database, the configuration and the rest only
through small interfaces, implemented in `Acme.OrderDesk.Adapters` (Phase 2). Both of those build
for .NET Framework 4.8 and .NET 10, and the same tests pass on both (Phase 3). A new front end on
.NET 10, a Blazor Web App with view models written with CommunityToolkit.Mvvm, has a counterpart
for every page, and every golden case recorded from the Web Forms site passes against it (Phase
4). The Web Forms site still runs, unchanged, and both can run on one database. What each phase
found, including what the two runtimes and the two front ends answer differently, is in
[`docs/modernization/findings.md`](docs/modernization/findings.md). The tag `baseline` is the
starting point, before any phase.

## What is in the repository

| Path | What it is |
| --- | --- |
| `src/Acme.OrderDesk.Web` | The Web Forms application: four pages and a master page. Classic project format, .NET Framework 4.8. |
| `src/Acme.Common` | Shared company library, shipped as the NuGet package `Acme.Common`: configuration, logging, mail, money and text helpers. Builds for .NET Framework 4.8 and .NET 10. |
| `src/Acme.Data` | Shared company library, shipped as the NuGet package `Acme.Data`: one-line ADO.NET access, CSV export, first-run database setup. Builds for .NET Framework 4.8 and .NET 10. |
| `src/Acme.OrderDesk.Business` | The business rules, moved out of the pages, behind small interfaces. Only the base class library. Builds for .NET Framework 4.8 and .NET 10. |
| `src/Acme.OrderDesk.Adapters` | The business library's interfaces to the outside (database, configuration, mail, log, culture), implemented with the two shared libraries. Builds for .NET Framework 4.8 and .NET 10. |
| `tests/Acme.Common.Tests`, `tests/Acme.Data.Tests` | What the two libraries do today, written down as tests. The same tests run on both targets. |
| `tests/Acme.OrderDesk.Business.Tests`, `tests/Acme.OrderDesk.Adapters.Tests` | The business rules with fakes, and each adapter against what it wraps, in a database made from the site's scripts. The same tests run on both targets. |
| `src/Acme.OrderDesk.ViewModels` | What each page shows and does, as view models (CommunityToolkit.Mvvm). Only the business library and the toolkit. .NET 10. |
| `src/Acme.OrderDesk.App` | The new front end: a Blazor Web App on .NET 10, the four pages at their Web Forms addresses, wired to the business library by interface. |
| `database/` | The scripts the database is made from, used by both front ends and the adapter tests. |
| `tests/Acme.OrderDesk.Web.HttpTests`, `tests/golden` | The pages pinned over HTTP: cases sent to the running site, and its answers as recorded. |
| `tests/Acme.OrderDesk.ViewModels.Tests` | The view models with fakes, the expected text taken from the golden cases. |
| `tests/Acme.OrderDesk.App.Tests` | The new front end: every golden case played against its pages, the pages over fakes, and a smoke test. |
| `tests/Shared/Golden` | Reading a page, normalizing it and comparing it with a golden case: shared by the HTTP suite and the new front end's tests. |
| `tools/nls` | The recorder and the programs that made `LegacyTextOrder.txt` (Phase 3), for making it again. Not built or run by CI. |
| `tests/Recorded` | Answers written by .NET Framework 4.8 that the tests compare with: number text, a whole code page, the en-US culture, the order of text, upper case. |
| `docs/modernization` | What each phase found (`findings.md`), what was changed on purpose (`behavior-changes.md`), and what each page shows and does in both front ends (`pages.md`). |
| `prompts/` | The rules and the prompt for each phase of the pattern. |
| `scripts/smoke.ps1` | Starts the site under IIS Express and walks the main flows. |
| `scripts/check-packages.ps1` | Checks what is inside the two library packages. |
| `.github/workflows/ci.yml` | On Windows: builds, tests the libraries on .NET Framework 4.8, compiles every page, packs the two shared libraries, runs the smoke test and pins the site over HTTP. On Windows and Linux: tests the libraries, the view models and the new front end on .NET 10. |

The web application references the two libraries as projects so that the repository runs after a
clone. CI also packs each library as a NuGet package, because in a real company they arrive from an
internal feed.

The database is a SQLite file created under `App_Data` on first run, with demo data dated relative
to that day. The scripts it is made from are in `database/`.

## The pages

| Page | What it does | Rules buried in its code-behind |
| --- | --- | --- |
| `Default.aspx` | Dashboard | Open and held order counts, sales this month against last month, credit watch, low stock and suggested reorder |
| `Orders.aspx` | Order list, search, CSV export | Which orders are stale, late or on hold; open value |
| `OrderEntry.aspx` | Enter an order | Quantity breaks, tier discounts, promo codes, shipping by weight, sales tax by state, credit hold, order numbering, stock, confirmation e-mail |
| `OrderDetail.aspx` | Approve, ship, cancel | Who may approve what, when an order may ship, restocking fees, promised ship date |

The new front end answers at the same four addresses. Where each page's parts went is in
[`docs/modernization/pages.md`](docs/modernization/pages.md).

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

### The new front end

It needs the .NET 10 SDK and runs on Windows, Linux and macOS, on x64 (see below for ARM). Use the
ASP.NET Core runtime 10.0.16 or later: earlier ones have a known denial-of-service hole.

```bash
dotnet run --project src/Acme.OrderDesk.App
```

Then open `http://localhost:5082/`. It makes its own database under `src/Acme.OrderDesk.App/App_Data`
on first run. To run it beside the Web Forms site on the site's database, point it at the site's
folder:

```bash
dotnet run --project src/Acme.OrderDesk.App -- --DataRoot ../Acme.OrderDesk.Web
```

## Test it

On .NET 10, on any operating system the .NET 10 SDK runs on:

```bash
dotnet test tests/Acme.Common.Tests -f net10.0
dotnet test tests/Acme.Data.Tests -f net10.0
dotnet test tests/Acme.OrderDesk.Business.Tests -f net10.0
dotnet test tests/Acme.OrderDesk.Adapters.Tests -f net10.0
dotnet test tests/Acme.OrderDesk.ViewModels.Tests
dotnet test tests/Acme.OrderDesk.App.Tests
```

On .NET Framework 4.8, on Windows:

```powershell
dotnet test tests\Acme.Common.Tests -f net48
dotnet test tests\Acme.Data.Tests -f net48
dotnet test tests\Acme.OrderDesk.Business.Tests -f net48
dotnet test tests\Acme.OrderDesk.Adapters.Tests -f net48
```

System.Data.SQLite 1.0.119 carries its native library for x64 only (Windows, Linux, macOS), so on
an ARM machine the database tests cannot load it, and they report themselves skipped; so do the
new front end's golden journeys and smoke test. CI runs everything on x64, on every push.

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

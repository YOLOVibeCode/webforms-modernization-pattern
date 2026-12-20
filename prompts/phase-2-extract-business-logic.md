# Phase 2: move the business rules out of the pages

Read `prompts/ground-rules.md` first. Those rules apply to everything below.

## Goal

The business rules in the code-behind of `{{WEB_PROJECT}}` move into a new library,
`{{BUSINESS_LIBRARY}}`, behind small interfaces. Each page keeps its markup and its event handlers,
but a handler only reads controls, calls an interface and writes controls. The application behaves
exactly as before, and tests written before each move prove it.

## Part A: inventory. Change no code.

Read every code-behind file. Write `docs/modernization/inventory.md` with one row per rule:

- what it decides, in one sentence a business person would recognize
- the file and method it lives in
- its inputs, including hidden ones: clock, session, configuration, culture, database
- its outputs and side effects: database writes, mail, log entries, files
- every other place the same rule appears, and whether the copies agree

Then propose the interfaces: the role name, its members and who calls it. Propose an extraction
order: pure calculations first, then rules that need the database or the clock, then the handlers
that tie rules together. Stop and show me the inventory and the interfaces before Part B.

## Part B: pin the application from the outside

Create a test project that drives the running legacy application over HTTP the way a browser
does: get a page, post it back with its view state, read what comes back. Each run starts from a
fresh, seeded database.

- Cover every rule in the inventory with typical cases and boundary cases.
- Keep the cases in data files under `tests/golden/`: the inputs, and what the application showed
  and stored. Later phases reuse them.
- Capture expected values from the application. Do not calculate them.
- Every test passes against the untouched application.
- A rule you cannot reach from outside, such as one that depends on today's date, is marked in the
  inventory. It gets pinned in Part C, through an interface.

## Part C: extract one rule at a time, in the agreed order

1. **Red.** In the unit test project, write tests against the interface from Part A using the same
   golden cases. They do not compile yet.
2. **Green.** Create the interface and its implementation in `{{BUSINESS_LIBRARY}}`, targeting
   `{{OLD_TFM}}` only. Move the code; do not rewrite it. Controls, session and data rows become
   parameters and return values. Each hidden input becomes an interface.
3. **Switch the page.** The handler gathers input, calls the interface and shows the result.
   Delete the moved code from the page. The unit suite and the HTTP suite both pass.
4. **Copies.** When a rule appears in several handlers, first prove with tests whether the copies
   agree. If they agree, extract once and point every handler at it. If they differ, keep each
   behavior behind its own clearly named member and add a finding. Do not pick a winner.
5. **Refactor** and commit.

## Reaching the shared libraries and the platform

`{{BUSINESS_LIBRARY}}` references nothing but the base class library. For each thing a rule needs
from {{LIBRARIES}}, the database, mail, the log or the web runtime, declare an interface in
`{{BUSINESS_LIBRARY}}` that is only as wide as what the rules call. Implement those interfaces in a
separate adapters project that wraps the shared libraries. Unit tests use hand-written in-memory
fakes. Adapter tests use a real database file.

Pages get their dependencies from one composition root. In Web Forms a static factory is enough.

## Done when

- The code-behind holds no arithmetic, no SQL and no decisions about business state. List any
  exception with its reason.
- Every inventory row is marked extracted, or left behind with a reason.
- The unit suite and the HTTP suite pass in CI.
- `findings.md` and `behavior-changes.md` are up to date.

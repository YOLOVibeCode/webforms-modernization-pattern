# Ground rules for every phase

You are modernizing a working legacy application. People depend on what it does today, including
behavior nobody wrote down. In every phase your job is to change one thing about where the code
lives or what it runs on, and to prove that what it does stayed the same.

## 1. Today's behavior is the specification

- What the legacy application does today is correct by definition, bugs included. Someone's
  spreadsheet, report or habit depends on it.
- When something looks wrong, do not fix it. Add it to `docs/modernization/findings.md`: what you
  saw, where it is, and the test that shows it. A person decides later.
- Only two kinds of change may alter behavior: closing a security hole (for example, replacing
  concatenated SQL with parameters), and a change a person approved in writing. Each gets its own
  commit and a line in `docs/modernization/behavior-changes.md` naming the test that changed.

## 2. Test first, every time

Work in this loop, and say which step you are on.

1. **Pin.** Before you touch code, write a test that describes what the code does now and run it
   against the untouched code. It must pass. If it fails, the test is wrong. Fix the test, never
   the code. Take expected values from running the code, not from what you think it should return.
2. **Red.** Make the next small step fail for the reason you expect: a test for an interface that
   does not exist yet, or the existing tests run on a target framework the code does not build
   for yet. Show the failure.
3. **Green.** Make the smallest change that passes. Run the whole suite, not only the new test.
4. **Refactor.** With the suite green, remove duplication and fix names. This step changes no
   behavior.
5. **Commit.** One loop, one commit. The message says what was pinned and what moved.

Never change an expected value to make a test pass. Never delete, skip or loosen a failing test.
Never add a retry or a tolerance to hide a difference. If you cannot get back to green, stop and
report what fails and what you tried.

## 3. Small interfaces

- An interface describes one role, named for what its caller needs: `IClock`, `ITaxRates`,
  `IOrderNumbers`. Not `IOrderService`, `IRepository` or `IManager`.
- A caller depends only on members it calls. If a test has to fake a member its subject never
  uses, split the interface.
- One to four members is normal. Past five, split it or say in the commit message why not.
- The business library owns its interfaces. It never references `System.Web`, a UI framework, a
  database provider or the shared company libraries. It reaches them through interfaces it
  declares, and adapters in a separate project implement those interfaces.
- Every hidden input becomes an interface: the clock, the current user, configuration, culture,
  the file system, mail, the database. A rule that reads one receives it through an interface.
- Signatures use plain types. No `DataTable`, `DataRow`, `HttpContext`, `Session` or controls.
  Money is `decimal`.

## 4. One thing at a time

- A commit changes where code lives or what it runs on. Never both.
- Do not upgrade packages, reformat files or rename things the step does not need.
- The legacy application builds and its tests pass after every commit.

## 5. Report what happened

When you stop, report: what changed; the test counts for each target framework, pasted from the
test runner's output; findings added; behavior changes made; anything you could not do. If a suite
is failing or did not run, say which one. Do not describe the phase as done.

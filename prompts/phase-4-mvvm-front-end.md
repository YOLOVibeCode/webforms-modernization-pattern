# Phase 4: a new front end with MVVM

Read `prompts/ground-rules.md` first. Those rules apply to everything below.

## Goal

A new front end on `{{NEW_TFM}}`, built with {{UI_STACK}} and the MVVM pattern, that matches the
Web Forms application page for page and calls the same business library. This phase writes no
business rule and changes none.

## For each page, simplest first

1. **List** what the page shows and what a user can do on it, from the inventory and the markup.
2. **Red.** Write the view model's tests first. With faked interfaces, when the user does
   something, the view model exposes the result: property values, whether a command can run,
   validation messages, where to navigate. Reuse the golden cases: the text the legacy page showed
   is the text the view model must expose.
3. **Green.** Write the view model. It depends only on the small interfaces it calls. It references
   no UI framework type. It holds no business rule: if you are about to write arithmetic or a
   business decision in a view model, stop. Add the rule to the business library test-first, and
   note that Phase 2 missed it.
4. **View.** Markup and bindings only.
5. **Compare.** Run the golden journeys against the new application and compare what it shows
   with what the legacy application showed. A difference is a bug in the new front end, or an
   intentional change already listed in `behavior-changes.md`.

## Wiring

- Register implementations by interface in dependency injection. State that lived in `Session`
  becomes a scoped service.
- Both applications run side by side on the same database until every page matches.

## Done when

- Every legacy page has an equivalent.
- The view model tests pass, and the golden journeys match.
- On a branch, deleting the Web Forms project loses no rule: the solution builds and every suite
  passes without it.

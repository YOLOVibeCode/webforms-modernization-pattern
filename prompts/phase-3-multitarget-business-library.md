# Phase 3: multi-target the business library

Read `prompts/ground-rules.md` first. Those rules apply to everything below.

## Goal

`{{BUSINESS_LIBRARY}}` and its adapters build for `{{OLD_TFM}}` and `{{NEW_TFM}}`, and the same tests
pass on both. The legacy application keeps using the `{{OLD_TFM}}` build.

## Steps

1. **Red.** Add `{{NEW_TFM}}` to the business library's test project only, and make warning NU1702
   an error there: `<WarningsAsErrors>$(WarningsAsErrors);NU1702</WarningsAsErrors>`. The build
   fails because the library does not target it. Without that line it may not fail: NuGet can hand
   the new target the library's `{{OLD_TFM}}` build with only a warning, and the new target's tests
   then run against the old build.
2. **Green.** Add `{{NEW_TFM}}` to the business library. If Phase 2 held, nothing else is needed.
   A compiler error here means a platform dependency leaked into the library. Fix it by moving
   that dependency behind an interface, not with conditional compilation.
3. **Compare the runtimes.** Run the unit suite on both targets. A test that passes on
   `{{OLD_TFM}}` and fails on `{{NEW_TFM}}` is a runtime difference in formatting, rounding, sorting,
   parsing or encoding. Make the rule explicit so both targets give the `{{OLD_TFM}}` answer, and
   record it in `findings.md`.
4. **Adapters.** Multi-target the adapters project. Where a provider does not exist on
   `{{NEW_TFM}}`, add a second implementation of the same interface for that target. Run the
   adapter tests on both targets against the same schema.
5. **Refactor** with both targets green.

## Done when

- One suite passes on both targets in CI. Run `{{NEW_TFM}}` on Linux as well if that is where it
  will be deployed.
- The business library contains no conditional compilation. List any exception with its reason.
- The legacy application is unchanged, and its smoke test and HTTP suite pass.

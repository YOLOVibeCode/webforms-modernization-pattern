# Phase 1: multi-target the shared libraries

Read `prompts/ground-rules.md` first. Those rules apply to everything below.

## Goal

{{LIBRARIES}} build for both `{{OLD_TFM}}` and `{{NEW_TFM}}` from one source tree, and one test suite
passes on both. The legacy application keeps using the `{{OLD_TFM}}` build and must not notice.

## Steps

1. **Pin.** Create a test project for each library that targets `{{OLD_TFM}}` only. Write
   characterization tests for every public member: typical values, then edges (null, empty,
   negative, exactly half a cent, very large). Give extra cases to anything that formats, parses,
   sorts, encodes, or reads the clock, culture, configuration or environment. Take expected values
   from running the code on `{{OLD_TFM}}`. All tests pass. Commit.
2. **Convert the project files.** Move each library to an SDK-style project that still targets only
   `{{OLD_TFM}}`. Change no source. Show that the assembly name, version, namespaces, public API
   and package contents are the same as before. Tests and the legacy smoke test pass. Commit.
3. **Red.** Add `{{NEW_TFM}}` to the test projects and the libraries. Paste the compiler errors,
   grouped by cause. Fix nothing yet.
4. **Green, one cause at a time, cheapest fix first.**
   - The API ships in a package: reference the package for `{{NEW_TFM}}` only.
   - The API has a replacement that behaves the same: use it on both targets.
   - The API has no equivalent (`System.Web`, `BinaryFormatter`, and so on): put that one need
     behind a small interface the host supplies. Keep the existing public member, and keep its
     `{{OLD_TFM}}` behavior identical. If a member cannot give the same result on `{{NEW_TFM}}`,
     stop and ask before you leave it out, make it throw or change what it does. Whatever is
     decided gets a test on each target.
5. **Compare the runtimes.** Run the suite on both targets. A test that passes on `{{OLD_TFM}}` and
   fails on `{{NEW_TFM}}` is a difference between the runtimes, not a bug in the test. For each one,
   make the code explicit (name the culture, the encoding, the format, the rounding mode) so that
   both targets give the `{{OLD_TFM}}` answer. Record it in `docs/modernization/findings.md` with
   its test. If the old answer cannot or should not be kept, stop and ask.
6. **Refactor** with both targets green.
7. **Pack.** Each library produces one package that holds both builds. The legacy application
   builds against it and its smoke test passes.

## Done when

- One suite passes on `{{OLD_TFM}}` and on `{{NEW_TFM}}` in CI. Run `{{NEW_TFM}}` on Linux as well
  if that is where it will be deployed.
- The public API of the `{{OLD_TFM}}` build is unchanged, and you show the comparison.
- The legacy smoke test passes.
- `docs/modernization/findings.md` lists every runtime difference and the test that pins it.

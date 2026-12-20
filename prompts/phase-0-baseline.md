# Phase 0: a build and a smoke test you can trust

Read `prompts/ground-rules.md` first. Those rules apply to everything below.

## Goal

The legacy application builds from a clean clone with one command, and a smoke test proves its main
flows work. Both run the same way on a developer machine and in CI. No application code changes.

## Context

- Solution: `{{SOLUTION}}`
- Web application: `{{WEB_PROJECT}}`, on {{OLD_FRAMEWORK}}, hosted by IIS Express
- Shared libraries: {{LIBRARIES}}

## Steps

1. Build the solution from the command line with `msbuild -restore`. Fix only what stops a clean
   clone from building, such as missing packages or machine-specific paths. List each fix.
2. Compile every page with `aspnet_compiler`, so markup errors show up now and not at the first
   request.
3. Make the data repeatable: the application starts from a known database every time the smoke
   test runs.
4. Write a smoke test script. It starts the site under IIS Express and walks the three to five
   flows people use most, posting forms the way a browser does. It checks the exact values the
   pages show, and fails with a non-zero exit code at the first difference.
5. Prove the smoke test can fail: change one business number locally, watch the test fail, and
   revert the change.
6. Add a CI workflow on a Windows runner that builds, compiles the pages, packs the shared
   libraries and runs the smoke test.

## Done when

- CI passes twice in a row from a clean clone.
- You have shown the smoke test failing on a deliberate change.
- `git diff` shows no change to application code.

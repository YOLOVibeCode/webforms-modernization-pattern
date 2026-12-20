# The prompts

One prompt per phase, written for an AI coding agent that can edit files and run commands in this
repository. Each one starts by reading `ground-rules.md`, which holds the rules every phase shares:
today's behavior is the specification, tests come first, interfaces stay small.

| File | Phase |
| --- | --- |
| `ground-rules.md` | Rules for every phase |
| `phase-0-baseline.md` | A build and a smoke test you can trust |
| `phase-1-multitarget-libraries.md` | Multi-target the shared libraries |
| `phase-2-extract-business-logic.md` | Move the business rules out of the pages |
| `phase-3-multitarget-business-library.md` | Multi-target the business library |
| `phase-4-mvvm-front-end.md` | A new front end with MVVM |

## How to use them

1. Replace the `{{PLACEHOLDERS}}` with your own values.
2. Give the agent one phase at a time, on its own branch. Review and merge before the next.
3. Phase 2 stops after its inventory on purpose. Read the inventory and the proposed interfaces
   before you let it continue.

This repository already has what Phase 0 produces: `.github/workflows/ci.yml` and
`scripts/smoke.ps1`.

## Values for this repository

| Placeholder | Value |
| --- | --- |
| `{{SOLUTION}}` | `Acme.OrderDesk.sln` |
| `{{WEB_PROJECT}}` | `src/Acme.OrderDesk.Web` |
| `{{LIBRARIES}}` | `Acme.Common` and `Acme.Data` |
| `{{OLD_FRAMEWORK}}` | .NET Framework 4.8 |
| `{{OLD_TFM}}` | `net48` |
| `{{NEW_TFM}}` | `net10.0` |
| `{{BUSINESS_LIBRARY}}` | `Acme.OrderDesk.Business` |
| `{{UI_STACK}}` | Blazor Web App with CommunityToolkit.Mvvm |

## Where each phase can run

.NET Framework code runs only on Windows. Tests for `net48`, and anything that starts the legacy
site, need a Windows machine or the Windows CI runner. Tests for `net10.0` run anywhere.

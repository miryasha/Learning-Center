---
name: verify-everything
description: Check that the course and its three example apps (TimeLog, InventoryDesk, ClinicSuite) all work, and write verification/VERIFICATION.md. Use before and after any change, when asked "does everything work?", or before sharing or releasing anything.
---

# Verify everything

One command checks the whole folder and writes a report a non-programmer can read.

## Run it

From the folder that holds `AGENTS.md` (the course root), on Windows:

```
skills\tools\verify.cmd            every check; takes about 3 minutes (longer the first time)
skills\tools\verify.cmd -Quick     skips the UI tests (about 2 minutes)
```

If `.cmd` files cannot be run from your terminal, run the same script directly:
`powershell -NoProfile -ExecutionPolicy Bypass -File skills/tools/verify.ps1` (add `-Quick` to skip the UI tests).

The UI tests start each real app on screen, one after the other (about a minute in all). **Tell the person not
to use the mouse or keyboard then.**

ClinicSuite's API and UI tests need **SQL Server LocalDB**. Without it they are SKIPPED, not failed, and the report says
how to install it. Say so: skipped is not passed.

## Read the result

1. Exit code 0 means every check passed; 1 means at least one failed.
2. Open `verification/VERIFICATION.md`. It has: the overall result, a table of checks, for each failure what to do and the
   key lines of output, screenshots of each app from its UI tests, and this computer's tool versions.
3. Full output of each step is in `verification/logs/`.

## Tell the person

In plain words, short:

- The overall result, as the report states it. **Never say it passed if the report says FAIL or SKIPPED.** A skipped check
  is not a pass: say which and why.
- For each failure: what it means in one sentence ("the example app no longer builds", "a decision on module 07 has three
  options"), and what you propose.
- Where the report is.

If something failed and you are asked to fix it, follow `skills/fix-a-failure/SKILL.md`.

## What each check proves

| Check | Proves | Needs |
|---|---|---|
| Node.js, .NET 10 SDK, Edge or Chrome | The tools are installed | (installs: `winget install OpenJS.NodeJS.LTS`, `winget install Microsoft.DotNet.SDK.10`) |
| Course: build the pages | `_source` builds: no broken link, duplicate id, unescaped code, decision without exactly two options, a quiz (the course has none, on purpose) | Node |
| Course: known mistakes have not come back | None of the rules in `$CourseRules` (in `verify.ps1`) matches a page | |
| Course: every page works in a browser | Every page opens without a script error; no quiz is on it; every decision, game, simulator and image works | Node, a browser |
| SQL Server LocalDB (for ClinicSuite) | LocalDB is installed (or `CLINICSUITE_TEST_SQL` names another SQL Server) | (install: see `Examples/ClinicSuite/README.md`) |
| *App*: build with zero warnings | The example builds in Release with no warning. Checked for TimeLog, InventoryDesk, ClinicSuite, in that order | .NET 10 SDK |
| *App*: code format | `dotnet format --verify-no-changes` finds nothing: the same check its CI runs on every pull request | .NET 10 SDK |
| *App*: unit, integration and architecture tests | Every rule, ViewModel, query, migration, architecture rule and the DI container. For ClinicSuite also the real Web API on a real SQL Server database | .NET 10 SDK (and LocalDB for ClinicSuite's API tests) |
| *App*: the real app, used end to end | The real `.exe` started on an empty data folder and used like a person: TimeLog tracks time, reports a week, changes theme and keeps it all after a restart; InventoryDesk saves, refuses a broken rule, searches, moves stock, backs up and restores; ClinicSuite (with its real API) registers, books, completes, bills and takes payment, and says so clearly when the server is down | Windows desktop session (and LocalDB for ClinicSuite) |

## Rules

- Do not change `verify.ps1` or `check-course-pages.mjs` to make a check pass. Fix what they found.
- You may **add** a rule to `$CourseRules` in `verify.ps1` after fixing a new kind of mistake, so it cannot come back.
  Test the pattern against a bad line and a good line first.
- If you cannot run PowerShell (not on Windows, or a sandbox), run what you can and say exactly what was not checked:
  `node _source/build.mjs` works anywhere; the examples need Windows to build and test (they are WPF apps). ClinicSuite's
  server and its API tests also run on Linux with a SQL Server container (see its `.github/workflows/api-ci.yml`).

# AGENTS.md

Instructions for any AI assistant working in this folder. The person asking may not be a programmer: explain in plain
words, and prove your work.

## What is here

| Path | What it is |
|---|---|
| `index.html`, `Part 1 …/` to `Part 4 …/` | The course *Desktop Development in C#: Best Practices from Scratch*: 17 self-contained HTML modules (no quizzes, on purpose). **Generated: never edit these.** |
| `_source/` | The course's source: `course.json`, `pages/*.html`, `template/`, `build.mjs`. **Edit here**, then `node _source/build.mjs`. Read `_source/AUTHORING.md` first. |
| `Examples/` | The three working C# examples of module 09; `Examples/README.md` says which shows what. Each has its own `AGENTS.md` and `README.md`. |
| `Examples/TimeLog/` | Small: one WPF project, SQLite, Velopack installer and updates, xUnit, FlaUI UI tests. |
| `Examples/InventoryDesk/` | Medium: App, Core, Data (WPF, MVVM, EF Core, SQLite), xUnit, FlaUI UI tests. |
| `Examples/ClinicSuite/` | Large: WPF shell with modules + ASP.NET Core Web API (Controllers) on SQL Server. **Needs SQL Server LocalDB** for its API and UI tests. |
| `skills/` | Step-by-step instructions for each kind of task (below), the C# rules, and the verification tools. |
| `verification/` | The latest verification report (`VERIFICATION.md`), its logs and screenshots. Written by `skills/tools/verify.ps1`. |

## Golden rules

1. **Verify before and after.** Run `skills\tools\verify.cmd` (or `-Quick` while iterating). Work is done only when
   `verification/VERIFICATION.md` says every check passed. Never report a pass the report does not show.
2. **Follow the skill** for the task (table below). Read it, and the files it names, before changing anything.
3. **Never weaken a check to make it pass**: no deleted or skipped tests, no disabled warnings, no removed rules. Fix the
   cause, or explain to the person why the check is wrong and ask.
4. **Course:** edit only `_source/`. Keep exactly two options per decision. Keep the shared facts in `_source/AUTHORING.md`
   true everywhere (course pages and the examples agree: a code block that names an example's file must match that file).
5. **C#:** follow `skills/reference/csharp-desktop-rules.md`. Every new rule or fixed bug gets a test.
6. **Ask the person first** before: installing software; changing the .NET version or a package's major version; deleting
   files; anything outside this folder; `git commit` or `git push`.
7. **Finish with a plain-words summary**: what was wrong or asked, the files you changed and why, and the verification result.

## Which skill

| The task | Read |
|---|---|
| "Does everything work?", before sharing, before and after any change | `skills/verify-everything/SKILL.md` |
| A check, build or test failed | `skills/fix-a-failure/SKILL.md` |
| Change or add to the course pages | `skills/improve-the-course/SKILL.md` |
| Change one of the C# example apps | `skills/improve-the-example/SKILL.md` |
| Review a change | `skills/review-a-change/SKILL.md` |
| Update .NET, packages, tools, or a fact that aged | `skills/keep-it-current/SKILL.md` |

## Commands

```
skills\tools\verify.cmd                      everything; writes verification\VERIFICATION.md (about 3 minutes; longer the first time)
skills\tools\verify.cmd -Quick               everything except the UI tests
node _source/build.mjs                       rebuild the course after editing _source
cd Examples/TimeLog && dotnet test           build and test one example (needs the .NET 10 SDK)
cd Examples/InventoryDesk && dotnet test
cd Examples/ClinicSuite && dotnet test       (its API and UI tests also need SQL Server LocalDB)
```

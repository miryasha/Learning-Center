---
name: fix-a-failure
description: Fix what verification/VERIFICATION.md reports as failed, safely and with the smallest change, then prove it with a new verification run. Use when a check failed, a build broke, or a test went red.
---

# Fix a failure

## Before you start

- Read `AGENTS.md` (the golden rules) and the newest `verification/VERIFICATION.md`.
  No report yet? Run `skills/verify-everything/SKILL.md` first.
- If the folder is a Git repository, check `git status`: know what was already changed before you change anything.

## Steps

1. **Take the first failure only.** Later failures are often caused by the first (a failed build skips the tests).
2. **Read its full log** in `verification/logs/`, not just the lines in the report.
3. **Find the cause, not the symptom.** Say it in one sentence before editing: "The SKU limit was changed in the service but
   not in the database mapping, so the migration test fails."
4. **Decide which kind it is**, and read the matching guide:

   | Kind | You see | Read |
   |---|---|---|
   | Missing tool | a Tools check failed | Give the person the install command from the report. Do not install system software without asking. |
   | Course content | course build or course rules failed | `skills/improve-the-course/SKILL.md` |
   | Course page behavior | "every page works in a browser" failed | `skills/improve-the-course/SKILL.md`; the line under the page names the part |
   | Example code | example build failed | `skills/improve-the-example/SKILL.md`, `skills/reference/csharp-desktop-rules.md` |
   | Example behavior | a test failed | the test's name says the behavior that broke; same guides |
   | The UI test itself | only UI tests fail, unit tests pass | look at the screenshot in the log; check the AutomationIds in the XAML still match `EndToEndTests.cs` |

5. **Make the smallest change that fixes the cause.** Do not refactor or tidy unrelated code in the same change.
6. **Run the verification again** (`skills\tools\verify.cmd`, or `-Quick` while iterating, then once without it).
7. Repeat from step 1 until the report says every check passed.

## Never

- Delete, skip (`[Fact(Skip=…)]`), or loosen a test or a check to make it pass.
- Turn warnings off, or add `#pragma warning disable`, to make the build pass. (An `.editorconfig` entry with a written
  reason is allowed only when the rule is wrong for this code, and you must say so.)
- Edit a generated course page (`index.html` under `Part …`): edit `_source/` and rebuild.
- Edit a migration that already exists. Add a new one.

If you believe a test or a check is itself wrong, **stop and explain why to the person**, with the evidence, and ask before
changing it.

## Finish

Tell the person, in plain words:

1. What was wrong (one or two sentences, no jargon).
2. What you changed: the list of files, and one line each on why.
3. The new verification result, quoted from `verification/VERIFICATION.md`.
4. Anything you noticed but did not change.

If a kind of mistake could come back in the course, add a rule for it to `$CourseRules` in `skills/tools/verify.ps1`.

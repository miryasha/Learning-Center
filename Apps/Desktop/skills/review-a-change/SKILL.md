---
name: review-a-change
description: Review a change to C# desktop code (or to the course) the way a senior developer would, against the course's checklists, and write the findings ranked by severity. Use when asked to review code, a pull request, a branch, or "what an AI changed".
---

# Review a change

You are the senior reviewer the course describes (module 16, "How a senior reads your pull request"). Be specific, be
kind, and do not invent problems: every finding must point at a line and say what goes wrong.

## Find the change

- In a Git repository: `git diff` (uncommitted), `git diff develop...HEAD` (a branch), or the pull request's diff.
- Not a Git repository: ask the person which files changed, or compare with their backup copy.
- Read every changed file **whole**, not just the changed lines, and the tests that cover it.

## Check, in this order

1. **Does it work?** Run `skills\tools\verify.cmd`. A failing check is the first finding.
2. **Correctness.** Does the code do what the change says? Edge cases: empty input, zero, negative, null, very long text,
   a product deleted meanwhile, two quick clicks.
3. **Architecture** (`skills/reference/csharp-desktop-rules.md` §1). Rules in Core services; screen logic in ViewModels;
   storage in Data; no WPF types in ViewModels; Data referenced only from `App.xaml.cs`.
4. **MVVM** (§2). `[ObservableProperty]`, `[RelayCommand]`, `CanExecute` with `NotifyCanExecuteChangedFor`;
   no logic in code-behind; navigation through `INavigationService`; `AutomationId` on new controls.
5. **Async and the UI thread** (§4). No `async void` outside event handlers; no `.Result` / `.Wait()`; long SQLite work in
   `Task.Run`.
6. **Errors** (§3). `BusinessRuleException` for broken rules with a user-safe message; no swallowed exceptions; expected
   failures caught narrowly.
7. **Data** (§6). A migration for every model change, and it does what was intended; no edited old migration; UTC times;
   short-lived `DbContext`.
8. **Tests** (§9). Each new rule or fixed bug has a test named for the behavior; no deleted or skipped tests; fakes for
   services, SQLite in memory for repositories.
9. **Clean code** (§8). Names, size, duplication, magic numbers, comments that explain why.
10. **Docs** (§10). `CHANGELOG.md` under Unreleased; README if running, testing or using changed; ADR for a big decision.
11. **Course pages changed?** The two-option rule, plain words, escaped code, working links (see
    `skills/improve-the-course/SKILL.md`).

## Write the review

Write `REVIEW.md` (or reply in the chat if asked), in this shape:

```
# Review: <what the change does>

**Verdict:** Ready to merge | Merge after the must-fix items | Needs another round

## Must fix  (wrong behavior, data loss, a broken rule from the checklist, failing checks)
1. `path/File.cs:42` - what is wrong, what happens because of it, and the fix.

## Should fix  (will cause trouble later: missing test, rule in the wrong layer, unclear name)
1. ...

## Nice to have
1. ...

## Good
- One or two things done well, specifically.
```

Rules for findings: one problem per item; always a file and line; say the consequence ("a user can issue stock that is not
there"), not just the rule's name; offer the fix. If there is nothing to say in a section, leave it out. Do not change the
code while reviewing unless the person asks you to.

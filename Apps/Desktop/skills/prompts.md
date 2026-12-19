# Prompts to copy and paste

Open this folder in your AI tool, then paste one of these. Replace the parts in `<angle brackets>`.
Every prompt makes the AI read its instructions first and prove its work, so you do not need to know the code.

On a **local model** (Ollama): start a fresh session for each prompt, and prefer the smaller tasks (check, explain, one
rule, one bug). A whole feature, such as Suppliers, goes much better on a big cloud model.

## Check

**Does everything work?**

```
Read AGENTS.md, then follow skills/verify-everything/SKILL.md. Tell me in plain words whether everything works,
and if not, what is wrong. Do not change anything.
```

**Something failed: fix it.**

```
Read AGENTS.md. Follow skills/fix-a-failure/SKILL.md to fix what verification/VERIFICATION.md reports.
Make the smallest change that fixes the cause; never skip or delete a test. When you are done, run the verification
again and show me the new result, the files you changed, and why.
```

## Improve the app (C#)

**Change a business rule.**

```
Read AGENTS.md and skills/improve-the-example/SKILL.md. In InventoryDesk, <the new rule, for example:
"a product name may be up to 150 characters" or "you cannot receive more than 10,000 at once">.
Write the test first, then change the code. Verify, and list what changed.
```

**Add a field.**

```
Read AGENTS.md and skills/improve-the-example/SKILL.md. Add <field, for example "Location (optional, up to 40
characters)"> to products in InventoryDesk: model, database migration, the editor, the list, and tests.
Verify, and show me a screenshot of the editor from the verification report.
```

**Build the Suppliers feature** (the practice feature the course leaves open).

```
Read AGENTS.md and skills/improve-the-example/SKILL.md. Build the Suppliers feature in InventoryDesk as a vertical
slice: a supplier has a name (required, unique), a phone and an email (both optional). A list and an editor screen,
reachable from a "Suppliers" button in the header. Tests for every rule and both ViewModels. Work in the order the skill
gives, keep every step green, and verify at the end.
```

**Fix a bug you found.**

```
Read AGENTS.md and skills/improve-the-example/SKILL.md. Bug: <what you did, what you expected, what happened>.
First write a test that fails because of this bug, then fix it. Verify, and explain the cause in plain words.
```

## Improve the course

**Make a module clearer.**

```
Read AGENTS.md and skills/improve-the-course/SKILL.md. In module <NN, for example 07>, <what is unclear or missing>.
Keep the course's rules (plain words, exactly two options per decision). Rebuild, verify, and tell me what a reader
will now see differently.
```

## Review, explain, keep current

**Review what was changed** (by a person or an AI).

```
Read AGENTS.md and follow skills/review-a-change/SKILL.md for <the uncommitted changes | the branch feat/xyz |
these files: ...>. Write REVIEW.md. Do not change the code.
```

**Explain the example with the course.**

```
Read AGENTS.md and Examples/README.md. Using the example that shows module <NN> best (or <TimeLog / InventoryDesk /
ClinicSuite>), explain what the module teaches: show me the files and lines where it is used and why it is built that
way. Do not change anything.
```

**Keep it current.**

```
Read AGENTS.md and follow skills/keep-it-current/SKILL.md. First only report what is out of date and what you would
change; wait for my OK before changing anything.
```

**Help me run an example.**

```
Read AGENTS.md and Examples/<TimeLog / InventoryDesk / ClinicSuite>/README.md. Check that this PC has what that app needs
(run the checks in its "What you need first" table and tell me what is missing and how to install it; do not install
anything yourself). Then give me the commands to run it, one at a time, and tell me what I should see after each.
```

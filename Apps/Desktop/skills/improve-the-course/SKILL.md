---
name: improve-the-course
description: Change or extend the HTML course "Desktop Development in C#" - fix a mistake, clarify a module, add a section, a game or a decision - by editing _source and rebuilding, while keeping the course's rules (plain words, exactly two options per decision). Use for any change to the course pages.
---

# Improve the course

The course is generated. **Edit only `_source/`**; never the `index.html` files under `Part …` or the start page
`index.html` (the next build overwrites them).

## Read first

1. `_source/AUTHORING.md`, all of it: audience and voice, the module shape, every component's HTML, and the **shared facts**
   every module agrees on.
2. `_source/pages/mvvm.html`: the model page. Copy its shape.
3. The page you will change, whole.

## Map

| File | Holds |
|---|---|
| `_source/course.json` | Title, the four parts, and per module: folder, title, card text, standfirst, minutes, level, tags, spec, outcomes |
| `_source/pages/<id>.html` | A module's body (sections only) |
| `_source/pages/hub.html` | The start page's introduction |
| `_source/template/style.css`, `script.js` | The look and every interactive component, copied into every page |
| `_source/build.mjs` | The build and its checks |

## The course's rules (do not break them)

- **Exactly two options per decision**, one marked as the default (`opt2 def`), and the closing `<!--/choice2-->` comment.
  The point of the course is to upgrade a junior fast: never add a third option.
- **Plain words, short sentences, picture first.** Say what to do and why in one line; long explanations go in a folded
  `section.deep`. American spelling.
- **No quizzes, no scores.** They were removed on purpose: the reader learns by building, and asks an AI assistant
  (module 17) when stuck. Teach with a how-to card, a sorting game, a simulator or an exercise instead; the build refuses
  a quiz.
- **Code blocks are plain text**: write `&lt;` `&gt;` `&amp;` inside `<pre class="code">`; no tags inside.
- **Links use placeholders** so the build can check them: `{{link:module-id}}`, `{{link:module-id#section|text}}`,
  `{{root:Examples/InventoryDesk/README.md|text}}` for files outside the modules.
- **Section ids are permanent.** Other pages link to them; the build reports any broken link.
- **Shared facts agree everywhere**: .NET version, package versions (`--version 10.0.*` for Microsoft packages), names
  (`AppDbContext`, `InventoryDesk.slnx`), the folder layout of the three example apps. If a fact changes, change it in
  `AUTHORING.md` first, then search every page for the old value, then check the examples still agree.
- **A code block that names a file of an example** (`data-file="src/InventoryDesk.Core/Products/ProductService.cs"`) must
  match that file: same path, same names and signatures (an excerpt may leave members out). A block that is only an
  illustration must not use an example's path.

## Steps

1. Run verification first (`skills\tools\verify.cmd -Quick`) so you know what passed before you started.
2. Make the change in `_source/`.
3. Build: `node _source/build.mjs`. It must end with `No problems.` Fix anything it lists.
4. Open the changed page in a browser and use the part you changed (click the decision, the game, the simulator).
5. Run verification again. Every check must pass.
6. If you fixed a **kind** of mistake that could come back (a wrong name, a missing flag), add a rule to `$CourseRules` in
   `skills/tools/verify.ps1`, test it against one bad and one good line, and run verification again.

## Checking a technical claim

The course teaches facts that change over time (versions, support dates, package names, commands). Before writing one:

- Prefer running it: the commands in the course should work on this computer exactly as written (`dotnet new …`,
  `dotnet add …`). Try them in a scratch folder.
- For facts you cannot run (support dates, licensing), use the official source (learn.microsoft.com, the .NET support
  policy page, docs.github.com) and say in your report which page you used.
- If the working example does it differently, one of them is wrong: find out which.

## Report

Tell the person: which modules changed and what a reader will now see differently, the build result, and the verification
result.

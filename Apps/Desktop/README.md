# Desktop Development in C#: Best Practices from Scratch

**Start here: open [`index.html`](index.html) in a browser** (double-click it; Edge or Chrome). It shows your progress, points at
the next module to finish, and lists every module and every decision in the course.

A self-paced course that takes a developer from "my code works" to "I build Windows desktop apps the way a professional team does":
clean C#, Git and GitHub, SOLID and dependency injection, tests, WPF and MVVM (where the "controller" lives on the desktop),
architecture, three example apps with their full folder structure, the desktop essentials, databases, migrations, backups,
documentation, and building, versioning and releasing. A capstone project brings it together, with the checklists your pull
requests are reviewed against. The last module puts an AI assistant on top of everything: in the cloud, or on your own PC with
Ollama.

## The order to finish it in

The folders are numbered so it is always clear what comes next. Finish the parts in order, and the modules inside each part in order.

| Folder | What you learn | Modules |
|---|---|---|
| `Part 1 - Code like a professional` | The craft: tools, Git and GitHub, clean code, SOLID and DI, testing | 01 – 05 |
| `Part 2 - Build Windows desktop apps` | The desktop app: UI technology, MVVM, architecture, three example apps, desktop essentials | 06 – 10 |
| `Part 3 - Data, docs and shipping` | Around the code: databases, migrations, backups, documentation, build and release, capstone | 11 – 16 |
| `Part 4 - AI on top of everything` | Work with an AI assistant: start it, give it tasks with the skills, check its proof, keep or undo | 17 |

Each module is one folder with one `index.html`. Every page is self-contained (its own styles, script and navigation), so you can
open any page on its own or zip a single module folder to share it.

Every module page runs the same way:

1. **See it**: a picture first (many are step-through diagrams), then the rules on short cards.
2. **Try it**: folded how-to cards with real C#, plus something to click: a simulator, a game or a live demo.
   **Decide**: every choice offers exactly two options and a default to start from.
3. **Move on**: when you can do the how-to cards, press **Mark this module done**. There are no quizzes and no scores:
   you learn by building, and an AI assistant (module 17) can show you any idea in the example apps.

Progress and checklist ticks are saved in the browser you use (local storage), not in these files. Use the same browser
each time; **Clear my progress** at the bottom of the start page resets it.

## The working examples and the skills

The three apps of module 09 exist as working C# apps on .NET 10, built the way the course teaches. Start at
[`Examples/README.md`](Examples/README.md): which app to open for which module, and what to install first.

**Keep the folder short.** Windows limits a file path to 260 characters, and building an example writes files up to 180
characters deep inside this course's folder. So the path to this folder must stay under about 75 characters, or the
build fails with "Could not copy the file … because it was not found". Put the Learning Center in a short folder, such as
`C:\LC`, rather than deep inside Downloads.

| Folder | What it is | You need |
|---|---|---|
| [`Examples/TimeLog`](Examples/TimeLog/README.md) | The **small** app: one WPF project, SQLite, settings, logs, backups, an installer with automatic updates. | .NET 10 SDK |
| [`Examples/InventoryDesk`](Examples/InventoryDesk/README.md) | The **medium** app: App, Core and Data projects, feature folders, EF Core migrations, backups and restore. | .NET 10 SDK |
| [`Examples/ClinicSuite`](Examples/ClinicSuite/README.md) | The **large** app: a desktop shell with modules and an ASP.NET Core Web API with real Controllers, on SQL Server. | .NET 10 SDK and SQL Server LocalDB |
| [`skills`](skills/README.md) | Instructions any AI assistant (Claude, ChatGPT, Copilot, Gemini, … or a local model with Ollama) can follow to verify, fix, improve and review the course and the examples. Start with [`skills/README.md`](skills/README.md), then [`skills/prompts.md`](skills/prompts.md). | |
| `verification` | The latest proof that everything works: `VERIFICATION.md`, with logs and screenshots. Made by `skills\tools\verify.cmd`. | |

Each example's README says what to install, how to run it, what you should see, how to test it, and which file shows each
module. Each has unit, integration and end-to-end tests; the end-to-end tests start the real app and use it like a person.

`AGENTS.md` (and `CLAUDE.md`, which includes it) tells AI assistants how to work in this folder.

To check everything at once, double-click `skills\tools\verify.cmd`, or run it from a terminal (about 3 minutes, longer
the first time; it needs Node.js 22+, the .NET 10 SDK and Edge or Chrome, and SQL Server LocalDB for ClinicSuite's
database tests). It builds and checks every course page in a real browser, builds each example with zero warnings, checks
its code format, runs all its tests (including starting each app on screen, for about a minute in all), and writes
`verification\VERIFICATION.md`.

## Changing the course

The pages are generated. Edit the files in `_source/`, then rebuild:

```
node "_source/build.mjs"
```

| File | Holds |
|---|---|
| `_source/course.json` | The title, the four parts, and each module's title, summary, time, level, tags and learning outcomes |
| `_source/pages/<module>.html` | Each module's body |
| `_source/pages/hub.html` | The start page's introduction |
| `_source/template/` | The shared look and every interactive component, copied into every page |
| `_source/AUTHORING.md` | The page anatomy, the components, and the shared facts every module agrees on (read it before editing) |

The build fails if a link points at a module or section that does not exist, if an id is used twice, if a code block contains a raw
`<`, if a decision does not have exactly two options, if a page has a quiz (the course has none, on purpose), or if a
`{{root:…}}` link points at a file outside the course that does not exist. Module numbers and folder names come from the
order in `course.json`; moving a module renames its folder. After a build, run `skills\tools\verify.cmd -Quick` to check
the pages in a browser too.

---
© 2026 Miryasha Asgharpour. Part of the [Learning Center](../../README.md), shared under [CC BY-NC 4.0](../../LICENSE):
share and adapt it with credit, not for money.

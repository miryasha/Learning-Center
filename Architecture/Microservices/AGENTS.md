# AGENTS.md

Instructions for any AI assistant working in this folder. The person asking may not be an expert in distributed systems:
explain in plain words, and prove your work.

## What is here

| Path | What it is |
|---|---|
| `index.html`, `Part 1 …/` to `Part 6 …/` | The course *Microservices on Your Own Servers*: 13 self-contained HTML modules (no quizzes, on purpose). **Generated: never edit these.** |
| `_source/` | The course's source: `course.json`, `pages/*.html`, `template/`, `build.mjs`. **Edit here**, then rebuild. Read `_source/AUTHORING.md` first: it holds the diagram rules and the shared facts (the DeskOps example, the stack, which module owns which decision). |
| `AI-BUILD-BRIEF.md` | The build brief for DeskOps's base, handed to an AI assistant in a *new* repository. If you change a shared fact in `_source/AUTHORING.md`, change the brief to match, and the other way round. |
| `tools/check-pages.mjs` | Opens every page in a real browser, plays every interactive part, and checks that every diagram's text fits its boxes. |

## Golden rules

1. **Check before and after.** `node _source/build.mjs`, then `node tools/check-pages.mjs`. Work is done only when both
   report no problems. Never report a pass you did not see.
2. **Diagrams are the course.** Every module keeps at least one step-through diagram. Follow the colors and text-fit rules
   in `_source/AUTHORING.md`, and look at the pictures (`--shots <folder>`) after changing a diagram.
3. **Keep the shared facts true everywhere**: the course pages, `AUTHORING.md` and `AI-BUILD-BRIEF.md` agree on names,
   services, events, hostnames and technologies.
4. **Exactly two options per decision**, one of them the default. No quizzes.
5. **Concepts first, then technology; no cloud provider required.** Every technology named must run on the reader's own
   machines. Check licenses and current status before naming a product (see the watch-outs in `AUTHORING.md`).
   **Language-neutral and self-contained:** no code in one programming language (show settings, messages, commands or
   outlines instead), and no links to other Learning Center courses.
6. **Ask the person first** before: deleting files; anything outside this folder; `git commit` or `git push`.
7. **Finish with a plain-words summary**: what was asked, the files you changed and why, and the check results.

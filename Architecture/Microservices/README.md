# Microservices on Your Own Servers: Design, Hybrid Desktop and SSO

**Start here: open [`index.html`](index.html) in a browser** (double-click it; Edge or Chrome). It shows the whole system on
one clickable map, your progress, and every module and decision in the course.

A picture-first course that goes from "what is a microservice?" to a system you can run on **your own virtual machines,
with no cloud provider required**. It starts with the high view (the whole system on one page, and the different ways to build it),
then the rules that make microservices work whatever the technology, then hosting it yourself from one VM to a cluster.
After that comes a **hybrid system** with software installed on every desktop and one web control panel, then **single
sign-on** across all of it. It ends with a **build brief you hand to an AI assistant** to build the base.

Every module starts with a diagram you can step through. One example runs through all of them: **DeskOps**, Contoso's
system for installing, configuring and watching the software on 2,000 Windows PCs from one control panel. The course
does not depend on a programming language: its examples are pictures, settings, messages and commands, and you choose
the language in the build brief.

## The order to finish it in

| Folder | What you learn | Modules |
|---|---|---|
| `Part 1 - The big picture` | The whole system on one page; the different ways to build it | 01 – 02 |
| `Part 2 - How it must work` | Boundaries, communication, data, failures and observability | 03 – 06 |
| `Part 3 - Run it on your own servers` | The hosting ladder (Docker Compose to k3s), the open-source piece for every job, shipping each service | 07 – 08 |
| `Part 4 - Hybrid - desktops and one control panel` | Agents and apps on users' PCs, one web console: architecture, connection, enrollment, commands, updates; the PC side | 09 – 10 |
| `Part 5 - Single sign-on` | Identity providers and protocols; the right sign-in flow for the console, desktop apps, agents and services | 11 – 12 |
| `Part 6 - Build the base with AI` | The build brief, phase by phase, and how to check an assistant's work | 13 |

Each module is one folder with one `index.html`. Every page is self-contained (its own styles, script and navigation), so you
can open any page on its own or zip a single module folder to share it. No quizzes and no scores: each page has diagrams to
step through, decisions with two options and a default, and a sorting game or a simulator. Progress is saved in the browser
you use (local storage), under this course's own key.

## The build brief

[`AI-BUILD-BRIEF.md`](AI-BUILD-BRIEF.md) is the course turned into a specification an AI coding assistant can follow:
the two languages you choose (one for the services, one for the PC side), the stack (in one table you can change), the repository layout, the conventions, and five phases, each ending with checks
that prove it works. Copy it to the root of a new, empty repository and paste the prompt from its section 9. Module 13
explains how to work with it and how to review each phase.

## Changing the course

The pages are generated. Edit the files in `_source/`, then rebuild and check:

```
node "_source/build.mjs"
node tools/check-pages.mjs
```

| File | Holds |
|---|---|
| `_source/course.json` | The title, the six parts, and each module's title, summary, time, level, tags and learning outcomes |
| `_source/pages/<module>.html` | Each module's body |
| `_source/pages/hub.html` | The start page's map and introduction |
| `_source/template/` | The shared look and every interactive component |
| `_source/AUTHORING.md` | The page anatomy, how diagrams are drawn, and the shared facts every module agrees on (read it before editing) |
| `tools/check-pages.mjs` | Opens every page in Edge or Chrome, plays every diagram, game and simulator, and fails a page whose diagram text does not fit its boxes. `--shots <folder>` also saves a picture of every diagram. |

The build fails if a link points at a module or section that does not exist, if an id is used twice, if a code block
contains a raw `<`, if a decision does not have exactly two options, or if a page has a quiz.

---
© 2026 Miryasha Asgharpour. Part of the [Learning Center](../../README.md), shared under [CC BY-NC 4.0](../../LICENSE):
share and adapt it with credit, not for money.

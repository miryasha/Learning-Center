# Skills: improve this course and its example app with any AI

This folder lets you (programmer or not) use an AI assistant to check, fix and improve two things:

- the **course**: *Desktop Development in C#: Best Practices from Scratch* (the HTML pages), and
- its **working examples**, three Windows desktop apps in C# (see `Examples/README.md`): `Examples/TimeLog` (small),
  `Examples/InventoryDesk` (medium) and `Examples/ClinicSuite` (large: a desktop app and a Web API on SQL Server).

Each skill is a plain Markdown file of instructions. Any AI that can read files can follow them: Claude, ChatGPT, GitHub
Copilot, Gemini, Cursor, and others. Nothing here is tied to one product.

## What you need

| | Why | Install |
|---|---|---|
| Windows 10 or 11 | The examples are Windows apps | |
| Node.js 22 or newer | Builds and checks the course pages | `winget install OpenJS.NodeJS.LTS` |
| .NET 10 SDK | Builds and tests the examples | `winget install Microsoft.DotNet.SDK.10` |
| Microsoft Edge or Google Chrome | Checks the pages the way a reader sees them | (Edge comes with Windows) |
| SQL Server LocalDB | ClinicSuite's database is SQL Server; without it, only those tests are skipped | Visual Studio Installer › Individual components › *SQL Server Express LocalDB* (details in `Examples/ClinicSuite/README.md`) |
| An AI assistant that can **read files and run commands** in this folder | So it can do the work and prove it | In the cloud: Claude Code, GitHub Copilot (agent mode), Cursor, OpenAI Codex, Gemini CLI, … On your own PC: Ollama (see [Your AI tool](#your-ai-tool-in-the-cloud-or-on-your-own-pc)) |

A chat-only AI (one that cannot open files or run commands) can still explain and suggest: paste it the skill file and the
files it needs. But it cannot prove anything works, so always run the check yourself afterwards (below).

## Start in three steps

1. **Check that everything works today.** Double-click `skills\tools\verify.cmd`. After about 3 minutes (longer the
   first time) it writes `verification\VERIFICATION.md`: a report with a table of checks, screenshots of each app, and,
   if anything failed, what to do. (Each app appears on screen for a while near the end of its turn: leave the computer
   alone then.)
2. **Open this folder** (the one with `AGENTS.md` in it) in your AI tool: see [Your AI tool](#your-ai-tool-in-the-cloud-or-on-your-own-pc)
   below, for a cloud tool or a model on your own PC.
3. **Paste a prompt** from [prompts.md](prompts.md). Start with the first one.

The course teaches all of this with pictures in its last module, *Work with an AI assistant* (module 17, in
`Part 4 - AI on top of everything`).

## Your AI tool: in the cloud or on your own PC

**Cloud (the default):** the strongest models, any PC; your code goes to the tool's company.

| Tool | Start it in this folder | How it finds the instructions |
|---|---|---|
| Claude Code | In a terminal here: `claude` (install: `irm https://claude.ai/install.ps1 \| iex` in PowerShell) | Reads `CLAUDE.md`, which includes `AGENTS.md` |
| GitHub Copilot in VS Code | Open the folder, open **Chat**, choose **Agent** | Reads `AGENTS.md` |
| Cursor, OpenAI Codex, OpenCode | Open the folder, or start the tool in it | Read `AGENTS.md` |
| Any other tool (Gemini CLI, a chat-only AI, …) | Open the folder if it can | Every prompt in [prompts.md](prompts.md) starts with "Read AGENTS.md", so it works anyway |

**On your own PC with Ollama:** nothing leaves the PC, it is free after the download, and it is slower and makes more
mistakes. To be fast enough to work with, it needs a graphics card with about 24 GB of memory, so the whole model fits on
it. With less it still works, but part of the model runs on the processor and every step takes minutes. (Measured on a
PC with an 8 GB graphics card and 128 GB of memory: Claude Code's first request, about 25,500 tokens, was still not
answered after 21 minutes.)

1. Install Ollama from **ollama.com/download** (on Windows, `OllamaSetup.exe`; no administrator rights needed).
2. Download a coding model that can use tools (about 18 GB): `ollama pull qwen3-coder:30b`
3. In the Ollama app, open **Settings** and set the **context length** to **64k** or more. The default on most PCs is 4k:
   far too small. The AI then forgets `AGENTS.md` halfway through a task.
4. Install Claude Code (table above). Then, in a terminal in this folder: `ollama launch claude --model qwen3-coder:30b`.
   (`ollama launch` alone shows a menu of the other tools it can start: OpenCode, Codex, VS Code and more.)
5. In a second terminal, `ollama ps` shows the model, its `CONTEXT` (64000 or more) and its `PROCESSOR` (how much runs on
   the graphics card).

Then follow the same three steps above. On a local model, start a fresh session for each prompt and keep tasks small.
A model name that ends in `:cloud` runs on Ollama's servers, not on your PC. Ollama's own guide for each tool:
docs.ollama.com/integrations.

Without `ollama launch`, point Claude Code at Ollama yourself, for one PowerShell window:

```
$env:ANTHROPIC_BASE_URL = "http://localhost:11434"
$env:ANTHROPIC_AUTH_TOKEN = "ollama"
$env:ANTHROPIC_API_KEY = ""
claude --model qwen3-coder:30b
```

## The skills

| Skill | Use it to |
|---|---|
| [verify-everything](verify-everything/SKILL.md) | Check the course and the three apps all work; write `verification/VERIFICATION.md` |
| [fix-a-failure](fix-a-failure/SKILL.md) | Fix what the report says failed, with the smallest safe change |
| [improve-the-course](improve-the-course/SKILL.md) | Change or extend the course pages without breaking their rules |
| [improve-the-example](improve-the-example/SKILL.md) | Change one of the C# apps: a rule, a field, a screen, a whole feature, a bug fix |
| [review-a-change](review-a-change/SKILL.md) | Get a senior developer's review of a change, as `REVIEW.md` |
| [keep-it-current](keep-it-current/SKILL.md) | Update .NET, packages and tools, in the course and the app together |
| [reference/csharp-desktop-rules.md](reference/csharp-desktop-rules.md) | The C# rules every change must follow (used by the skills above) |
| [tools/](tools/) | `verify.cmd` / `verify.ps1` (the full check) and `check-course-pages.mjs` (the browser check) |

## How the AI finds these

- Most coding assistants read **`AGENTS.md`** at the top of the folder automatically; it points them here.
  Claude Code reads `CLAUDE.md`, which simply includes `AGENTS.md`. That is the same with a local model through Ollama:
  the tool reads the files, the model only answers.
- Each skill is a folder with a `SKILL.md` in the open *Agent Skills* format (a short header, then instructions). Tools that
  support that format can load them directly; for Claude Code, copy a skill's folder into `.claude/skills/`.
- Any other tool: say *"Read skills/<name>/SKILL.md and follow it."* That always works.

## Stay safe

- **Keep a way back.** Before asking an AI to change anything, either commit to Git (best: every change can then be seen
  and undone) or copy the whole folder somewhere. With Git: `git init`, `git add .`, `git commit -m "Before AI changes"`.
- **Ask for proof.** A change is done when `verification\VERIFICATION.md` says every check passed. If the AI says "done"
  without that report, it is not done.
- **Read the summary.** The skills tell the AI to list every file it changed and why, in plain words. If something in
  that list surprises you, ask about it before keeping it.
- **Decisions stay yours.** The skills tell the AI to ask before installing software, changing .NET or package versions,
  deleting files, or touching anything outside this folder.

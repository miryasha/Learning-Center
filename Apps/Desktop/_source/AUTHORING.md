# Authoring the course: page anatomy, components and shared facts

Edit only `_source/`. Then run `node "_source/build.mjs"` (from anywhere). The build writes the start page `index.html` and
`Part N - …/NN - …/index.html` for every module, and fails on broken links, duplicate ids, unescaped code, a decision that does
not have exactly two options, a quiz (the course has none, on purpose), and a `{{root:…}}` path that does not exist.
Then run `skills\tools\verify.cmd -Quick`: it also opens every page in a real browser (decisions, games, images) and
checks the course rules below. A change is done when `verification/VERIFICATION.md` shows every check passed.

| File | Holds |
|---|---|
| `course.json` | Title, the four parts, and each module's folder, title, card, standfirst, minutes, level, tags, spec, learn outcomes |
| `pages/<id>.html` | Each module's body (sections only; the header, spec, outcomes, done box and prev/next are added by the build) |
| `pages/hub.html` | The start page's introduction (the module cards, progress and decision index are generated) |
| `template/style.css`, `template/script.js` | The shared look and every interactive component (copied into every page) |

The model page is `pages/mvvm.html`: copy its shape.

## Audience and voice

A junior developer who can write some C# but does not know professional practice, being brought up to speed fast on
**Windows desktop apps in C#**. Plain words, short sentences, picture first, American spelling. Say what to do and why in one
line; long explanations go in a folded section. Every decision is between **exactly two** options, one marked as the default.

## Module shape

```html
<section id="picture">  <div class="tnum">The picture</div> <h2>…</h2>  diagram or .stepper  </section>
<section id="rules">    <div class="tnum">The rules</div>   <h2>What to remember</h2> <div class="rules">5–8 .rule cards</div></section>
<section id="how-to">   <div class="tnum">How to</div>      <h2>…</h2> <div class="tasks"> 4–8 details.task cards </div></section>
<section id="play">     (optional) simulator / game / live demo </section>
<section id="decide">   (optional) one or more .choice2 (+ optional .decide helper) </section>
<section id="practice"> (optional) .exercise blocks </section>
<div class="deephead">More detail: open what you need</div>
<section id="…" class="deep"><details><summary><div class="tnum">Label</div><h2>Title</h2></summary> … </details></section>
```

Section ids feed the left navigation and the "See it / Try it / Decide / Practice" chips under the page header.

**No quizzes and no scores.** They were removed on purpose: the course is for getting up to speed fast, not a class. A reader
learns by doing the how-to cards, and asks an AI assistant (module 17) when stuck. Teach with a how-to card, a sorting game,
a simulator or an exercise; the build and the browser check refuse a quiz.
Ids must be unique in the page. Other pages may link to them, so do not rename one without fixing links (the build reports them).

## Components (all styled and wired in the template; author them with HTML only)

**Rule cards**: `<div class="rule do|never|why|watch|tip"><span class="k">Do|Never|Why|Watch out|Tip</span>One line.</div>`

**Task card**:
```html
<details class="task" id="task-short-name"><summary><span class="tk">How to</span><h3>Do the thing</h3></summary>
  <ol><li>Step</li></ol>
  <pre class="code" data-lang="cs" data-file="Folder/File.cs">…</pre>
  <div class="res"><b>Result:</b> what you see.</div>
  <div class="note">Optional caveat.</div>
</details>
```
Task ids start `task-` and are unique within the page.

**Code**: `<pre class="code" data-lang="cs|xml|sh|sql|json" [data-file="path"]>`. Inside, write `&lt;` `&gt;` `&amp;`
for `<` `>` `&` (the build refuses a raw `<`). No tags inside code blocks (the colouring reads plain text).
Terminal commands: `<pre class="code term" data-lang="sh">`.

**Tabs** (before/after, option A/B, file by file):
```html
<div class="tabs">
  <div class="tab" data-t="Before" data-tone="bad"><pre class="code" data-lang="cs">…</pre><p class="tabnote">Why it hurts.</p></div>
  <div class="tab" data-t="After" data-tone="good">…</div>
</div>
```

**A decision: always two options** (the closing comment is required; the build checks it and lists every decision on the start page):
```html
<div class="choice2" id="dec-short-name">
  <p class="cq">The question, as the developer would ask it?</p>
  <div class="opts2">
    <div class="opt2 def"><h4>Default option</h4><span class="when">Choose it when</span><ul><li>…</li></ul></div>
    <div class="opt2"><h4>Other option</h4><span class="when">Choose it when</span><ul><li>…</li></ul></div>
  </div>
  <p class="rule-of-thumb"><b>Rule of thumb:</b> one line.</p>
</div><!--/choice2-->
```

**Decision helper** (yes/no questions that pick one of the two):
```html
<div class="decide" data-a="SQLite" data-b="SQL Server" data-default="a">
  <div class="dh">Answer for your app</div>
  <div class="dq" data-yes="b" data-no="a" data-must="yes"><span>Do several people share the same data?</span>
    <span data-why-yes>Shared data needs a server database.</span><span data-why-no>One user's data fits in a file.</span></div>
  <div class="dres"></div>
</div>
```
`data-must="yes|no"`: that answer settles it alone. Otherwise the majority wins; a tie gives `data-default`.

**File tree** (click a name to see its note):
```html
<div class="tree">
  <ul class="ft">
    <li><span class="nm">Folder/<span class="lay">layer</span></span><div class="nt"><p>What goes here and why.</p></div>
      <ul><li><span class="nm">File.cs</span><div class="nt"><p>…</p></div></li></ul></li>
  </ul>
  <div class="ftnote">Intro text shown before anything is clicked.</div>
</div>
```

**Sorting game**:
```html
<div class="sorter" id="sort-<name>"><div class="sh"><span>Title</span></div>
  <div class="bins"><button type="button" data-bin="a">Bin A</button>…</div>
  <ol class="items"><li data-bin="a">The item (text or a code block)<div class="why">Explanation.</div></li>…</ol>
</div>
```

**Checklist that remembers**: `<ul class="checklist" id="cl-<name>"><li>Item</li></ul>`

**Exercise**: `<div class="exercise"><span class="h">Practice</span><h3>…</h3><ol>…</ol><details><summary>Show a solution</summary>…</details></div>`

**Stepper diagram**: wrap an `svg.diagram` and an `<ol class="steps">` in `<div class="stepper">`; give shapes `data-on="1 3"`
(the steps where they are lit). Box classes: `d-in`, `d-set`, `d-calc`, `d-tot`, `d-warn`, `d-off`; text classes `t`, `s`, `m`, `zt`;
arrows `class="arrow [acc|good|bad]"` with `marker-end="url(#ah|#aha|#ahg|#ahb)"`. Keep text 10.5–13px and inside its box.

**Simulator frame**: `<div class="sim" id="…"><div class="sh">Title</div><div class="ctl">buttons</div>…<div class="log"></div></div>`,
with a page `<script>` that finds its container by id and works only inside it (no global ids beyond the container).
Page-only styles go in a `<style>` block scoped to that container.

**Layer chips in text**: `<span class="ly v">View</span>`, `ly vm`, `ly s` (service), `ly r` (repository), `ly db`.

**Links**: `{{link:module-id}}`, `{{link:module-id|text}}`, `{{link:module-id#anchor|text}}`, `{{href:module-id}}`.

**Files outside the course** (the example apps, the skills): `{{root:path/from/course/root}}` gives the relative URL (use it in
`src` or `href`); `{{root:path|text}}` gives a link. The build adds the right `../../` for module pages and fails if the path
does not exist. Example: `{{root:Examples/InventoryDesk/README.md|README}}`.

## Shared facts (every module agrees on these)

- **Platform:** C# on the current **LTS** release of .NET (.NET 10 at the time of writing, supported to November 2028).
  Target framework `net10.0-windows`. Visual Studio Community (free) with the **.NET desktop development** workload.
- **Package versions:** every `dotnet add package Microsoft.…` and every `dotnet tool install dotnet-ef` in the course gives
  `--version 10.0.*`. Without it NuGet picks the newest major (11.x since November 2026), which needs .NET 11 and fails on
  `net10.0` (error NU1202). Packages that are not Microsoft's (CommunityToolkit.Mvvm, Serilog, xUnit) may go without a version.
  `dotnet new tool-manifest` on the .NET 10 SDK creates `dotnet-tools.json` in the solution folder (not in `.config/`).
- **The working examples:** `Examples/TimeLog`, `Examples/InventoryDesk` and `Examples/ClinicSuite` (outside `_source`) are the
  three apps of module 09, built as the course teaches and tested end to end; `Examples/README.md` says which shows which
  module and what each needs (ClinicSuite also needs SQL Server LocalDB). Course pages and the examples must agree: names,
  folders, packages, versions, commands. A code block whose `data-file` names an example's file must match that file (an
  excerpt may leave members out); an illustration that is in no example must not use an example's path. When you change one
  side, check the other (each example's `README.md` maps every module to its files). Exact versions: each README, "Package
  versions".
- **UI:** WPF by default (WinUI 3 is the one alternative). **MVVM** with **CommunityToolkit.Mvvm** (`ObservableObject`,
  `[ObservableProperty]`, `[RelayCommand]`). The ViewModel plays the role a web Controller plays.
- **Layers:** View → ViewModel → Service → Repository → Database. Services hold business rules and throw a custom
  `BusinessRuleException` (a user-safe message) when a rule is broken; "not found" returns `null` (or a `Try…` method).
- **Solution and projects:** the .NET 10 SDK creates `.slnx` solutions (`InventoryDesk.slnx`); the examples have no `.sln`.
  Building .NET 10 needs Visual Studio 2026: Visual Studio 2022 17.14 opens a `.slnx` but refuses to build .NET 10
  ("does not support targeting .NET 10.0"). There is no official way back from `.slnx` to `.sln`. A test project that references the
  WPF project targets `net10.0-windows`, set **before** adding the reference. The medium app's context is called `AppDbContext`.
- **Async and SQLite:** SQL Server and HTTP calls are truly asynchronous (just `await`). Microsoft.Data.Sqlite's async methods run
  synchronously, so long SQLite work (imports, big reports) is wrapped in `Task.Run`.
- **Startup:** the .NET Generic Host (`Host.CreateApplicationBuilder()`) in `App.xaml.cs` for DI, configuration and logging.
  ViewModels and windows are `Transient` (TimeLog keeps its three pages as singletons on purpose: its running timer must keep
  ticking while another page is shown); stateless services and repositories `Singleton`; EF Core through
  `AddDbContextFactory` with one short-lived `DbContext` per operation. `OnStartup` builds the host and calls `_host.Start()`;
  `OnExit` calls `_host.Dispose()` (no `async void OnExit`). Serilog through `builder.Services.AddSerilog(...)`.
  `dotnet ef` always runs with `--project src/InventoryDesk.Data --startup-project src/InventoryDesk.App`; both reference
  `Microsoft.EntityFrameworkCore.Design`. (ClinicSuite: `--project src/Server/ClinicSuite.Data --startup-project
  src/Server/ClinicSuite.Api`; TimeLog has one project, so `dotnet ef` needs neither.) A data project also has an
  `IDesignTimeDbContextFactory`, so the tools (and a migration bundle) never need to start the app.
- **Files:** app data, the SQLite file, user settings and logs go under `%LocalAppData%\<Company>\<App>\`; never next to the exe.
  Logging: `Microsoft.Extensions.Logging` with Serilog writing rolling files.
- **Data:** SQLite for one user's data on one PC; SQL Server when people share data (directly on a LAN, or through an ASP.NET Core
  Web API). EF Core by default; Dapper the alternative. Migrations: EF Core migrations by default; numbered SQL scripts
  (`001_create_customers.sql`, `002_…`) the alternative.
- **Tests:** xUnit; hand-written fakes first, NSubstitute when fakes get large; SQLite in-memory for data tests.
- **Git:** `main` = production, `develop` = integration, work on `feat/<short-name>` or `fix/<short-name>` cut from `develop`;
  pull request into `develop` with review and green checks; squash merge; release by merging `develop` into `main` and tagging
  `vMAJOR.MINOR.PATCH`. Commit messages in Conventional Commits style (`feat: …`, `fix: …`, `docs: …`).
- **CI and release:** GitHub Actions on `windows-latest` (restore, format check, build, test on every pull request; the UI
  tests are skipped there with `--filter "Category!=UI"` because they need a signed-in desktop); semantic versions from Git
  tags; MSIX or Velopack for installing and updating; signed builds. ClinicSuite's server CI runs on `ubuntu-latest`,
  because GitHub's SQL Server container runs only on Linux.
- **The three example apps** (module 09, sections `app-small`, `app-medium`, `app-large`):
  **TimeLog** (small: a personal time tracker, one project, SQLite, Velopack),
  **InventoryDesk** (medium: a small-business stock app; `InventoryDesk.App`, `.Core`, `.Data`, `.Tests`, `.UiTests`; SQLite;
  Suppliers is the practice feature, not built),
  **ClinicSuite** (large: modules Patients, Scheduling, Billing; a desktop shell + an ASP.NET Core Web API with real Controllers +
  SQL Server; Windows sign-in; LocalDB for development). Each keeps its files under `%LocalAppData%\Contoso\<App>\`. The
  capstone (module 16) builds a cut-down InventoryDesk.
- **AI on top (module 17, Part 4):** the default is a cloud assistant (Claude Code, or GitHub Copilot in agent mode); the
  alternative is a local model with **Ollama**: `qwen3-coder:30b` (about 18 GB), the **context length at 64k or more**
  (Ollama defaults to 4k on PCs with less than 24 GB of graphics memory), fast enough only with a graphics card of about
  24 GB that holds the whole model (on less, every step takes minutes), started with
  `ollama launch claude --model qwen3-coder:30b`. A model name ending in `:cloud` runs on Ollama's servers. Every task names
  a skill and ends with proof: green tests and `verification/VERIFICATION.md`. `skills/README.md` says the same; keep both
  in step.

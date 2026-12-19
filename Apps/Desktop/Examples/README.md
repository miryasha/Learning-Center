# The three example apps

The course *Desktop Development in C#: Best Practices from Scratch* teaches with three apps of three sizes. Each one here is
a **working** C# app you can build, run, change and test, organized exactly as module 09 shows it. Every page of Parts 1, 2 and
3 points at the files that do what the page teaches; this page tells you which app to open, and what to install first.

| App | Size | Open it to see | You need |
|---|---|---|---|
| [**TimeLog**](TimeLog/README.md) | small: one project | One person's time tracker. The simplest professional app: one WPF project with folders as layers, SQLite, settings, logs, backups, an installer with automatic updates (Velopack). | .NET 10 SDK |
| [**InventoryDesk**](InventoryDesk/README.md) | medium: App, Core, Data | A small team's stock app. The shape most business apps should have: three projects with arrows that tests enforce, feature folders, EF Core migrations, backups and restore, CSV import, a user guide. | .NET 10 SDK |
| [**ClinicSuite**](ClinicSuite/README.md) | large: desktop + Web API | A clinic's front desk. A shell with modules, an ASP.NET Core Web API with real **Controllers**, SQL Server, Windows sign-in, several teams. | .NET 10 SDK **and SQL Server LocalDB** |

New to all this? Start with TimeLog, then InventoryDesk. Open ClinicSuite when you reach module 08 or 11.

## Install once

| | TimeLog | InventoryDesk | ClinicSuite | How to install | Check it |
|---|---|---|---|---|---|
| Windows 10 or 11 | yes | yes | yes | | |
| .NET 10 SDK | yes | yes | yes | `winget install Microsoft.DotNet.SDK.10`, then open a new terminal | `dotnet --list-sdks` shows a line starting `10.0.` |
| SQL Server LocalDB | | | yes | Visual Studio Installer › **Modify** › **Individual components** › *SQL Server Express LocalDB*; or the SQL Server Express installer › **Download Media** › **LocalDB** | `sqllocaldb versions` lists a version |
| Visual Studio 2026 (optional; Visual Studio 2022 cannot build .NET 10) | | | | workload *.NET desktop development* (and *ASP.NET and web development* for ClinicSuite) | **Help › About** shows the version |
| Git (optional) | | | | `winget install Git.Git` | `git --version` |

Nothing else is installed by hand: the NuGet packages download on the first build (you need the internet once), SQLite is
inside TimeLog and InventoryDesk, and ClinicSuite's `dotnet-ef` tool comes with `dotnet tool restore`.

**Keep the folder path short.** Windows limits a file path to 260 characters, and a build writes files up to about 170
characters deep inside an example's folder (ClinicSuite is the deepest). If the course sits in a long path, the build fails
with "Could not copy the file … because it was not found". Put it in a short folder, such as `C:\LC`.

## Run each one

In a terminal, inside the app's folder:

```
cd TimeLog
dotnet build
dotnet run --project TimeLog
```

```
cd InventoryDesk
dotnet build
dotnet run --project src/InventoryDesk.App
```

```
cd ClinicSuite
dotnet tool restore
dotnet ef database update --project src/Server/ClinicSuite.Data --startup-project src/Server/ClinicSuite.Api
dotnet run --project src/Server/ClinicSuite.Api          (terminal 1: the server; leave it running)
dotnet run --project src/Desktop/ClinicSuite.Shell       (terminal 2: the desktop app)
```

Or open the app's solution in Visual Studio: `TimeLog.slnx`, `InventoryDesk.slnx` or `ClinicSuite.slnx`, in the app's
folder. A solution is the file that lists an app's projects so they open together. `.slnx` is the newer format that the
.NET 10 SDK creates, so there is no `.sln` file. Open it with **Visual Studio 2026**: Visual Studio 2022 opens it but cannot build .NET 10 ("The current Visual Studio version does not support targeting .NET 10.0"), so install Visual Studio 2026 Community (free) next to it. File Explorer may show it without the ending, as just **TimeLog** (and so on),
of type *Microsoft Visual Studio Solution*: Windows hides file endings unless **View › Show › File name extensions** is
on. Double-click that file, not the folder of the same name.

Each app's README then has a section **What you should see**: a numbered tour, step by step, with the exact text each step
shows. The app's UI tests click through the same main steps, so the tour stays true.

Where each app keeps its own files: `%LocalAppData%\Contoso\TimeLog`, `%LocalAppData%\Contoso\InventoryDesk` (database,
settings, logs, backups) and `%LocalAppData%\Contoso\ClinicSuite` (logs only: ClinicSuite's data is on the server, in the
LocalDB database `ClinicSuite`).

## Which app shows which module

| Module | TimeLog (small) | InventoryDesk (medium) | ClinicSuite (large) |
|---|---|---|---|
| [01 Start here](../Part%201%20-%20Code%20like%20a%20professional/01%20-%20Start%20here%20-%20tools%20and%20your%20first%20app/index.html) | the SDK, `dotnet run`, `global.json` | the same, with a solution of five projects | two programs at once: the API and the desktop |
| [02 Git and GitHub](../Part%201%20-%20Code%20like%20a%20professional/02%20-%20Git%20and%20GitHub%20-%20track%20every%20change/index.html) | `.gitignore` (never commit `*.db`), PR template, `ci.yml` | `.gitattributes`, `ci.yml`, `release.yml` on a tag | `CODEOWNERS`, one CI workflow per part |
| [03 Clean code](../Part%201%20-%20Code%20like%20a%20professional/03%20-%20Clean%20code%20in%20C%23/index.html) | `.editorconfig`, warnings as errors, `dotnet format` in CI | the same | the same, with central package versions |
| [04 SOLID and DI](../Part%201%20-%20Code%20like%20a%20professional/04%20-%20SOLID%20and%20dependency%20injection/index.html) | `IClock`, `IEnumerable<IReportExporter>` (one class per export format) | interfaces in Core, `AddInventoryData(...)` | `IClinicModule`, one `AddXxxFeature()` per server feature |
| [05 Testing](../Part%201%20-%20Code%20like%20a%20professional/05%20-%20Testing%20your%20code/index.html) | fakes, SQLite in memory, `QueryGate` (a race made into an ordinary test), UI tests | fakes, SQLite in memory and in files, architecture and DI tests, UI tests | hand-written fakes **and** NSubstitute, `FakeTimeProvider`, `WebApplicationFactory` on SQL Server, UI tests with the real API |
| [06 UI technology](../Part%202%20-%20Build%20Windows%20desktop%20apps/06%20-%20Pick%20the%20UI%20technology/index.html) | WPF, light and dark themes | WPF (ADR 0001) | WPF, one shell hosting modules |
| [07 MVVM](../Part%202%20-%20Build%20Windows%20desktop%20apps/07%20-%20MVVM%20-%20where%20the%20controller%20lives/index.html) | `[ObservableProperty]`, `[RelayCommand]`, when Start is enabled | navigation, search as you type | `ObservableValidator`, modules sending messages to the shell's status bar |
| [08 Architecture](../Part%202%20-%20Build%20Windows%20desktop%20apps/08%20-%20Architecture%20-%20from%20layers%20to%20modules/index.html) | one project, folders as layers | App → Core ← Data, feature folders, CQRS-lite, `ArchitectureTests` | modules on the desktop; Controller → Service → Repository on the server |
| [09 Three example apps](../Part%202%20-%20Build%20Windows%20desktop%20apps/09%20-%20Three%20example%20apps%20-%20structured/index.html) | the small tree | the medium tree | the large tree |
| [10 Desktop essentials](../Part%202%20-%20Build%20Windows%20desktop%20apps/10%20-%20Desktop%20essentials/index.html) | data folder, user settings, one copy at a time, crash handlers, logs | the same, plus CSV import with a report | logs folder, settings from `appsettings.json` or the command line, crash handlers, "the server is down" and **Retry** (no single-copy lock: it keeps no data on the PC) |
| [11 Databases](../Part%203%20-%20Data,%20docs%20and%20shipping/11%20-%20Choose%20a%20database/index.html) | SQLite, a context factory, times in UTC | SQLite, repositories, `CancellationToken` everywhere | SQL Server behind an API, `rowversion`, a sequence, Dapper for a fast read |
| [12 Migrations](../Part%203%20-%20Data,%20docs%20and%20shipping/12%20-%20Migrations%20-%20change%20the%20schema%20safely/index.html) | two migrations, upgrade at start-up after a backup | the same, with migration tests | a migration bundle in the release; the API refuses to start on an old database |
| [13 Backups](../Part%203%20-%20Data,%20docs%20and%20shipping/13%20-%20Backups%20and%20restore/index.html) | **File › Back up my data** (`VACUUM INTO`) | daily and manual backups, restore with checks | a SQL Server runbook: full, differential and log backups, restore to a point in time |
| [14 Documentation](../Part%203%20-%20Data,%20docs%20and%20shipping/14%20-%20Documentation%20that%20stays%20true/index.html) | README with a tested tour, CHANGELOG | plus decision records and a user guide | plus `docs/architecture.md` (diagrams) and runbooks |
| [15 Release](../Part%203%20-%20Data,%20docs%20and%20shipping/15%20-%20Build,%20version%20and%20release/index.html) | an installer with automatic updates (`build/release.ps1`, Velopack) | a zip built by `release.yml` from a Git tag | the API, the desktop and the database migrations released together |
| [16 Capstone](../Part%203%20-%20Data,%20docs%20and%20shipping/16%20-%20Capstone%20-%20build%20it,%20check%20it/index.html) | compare with your own small app | compare with your capstone | the checklist at a larger size |
| [17 Work with an AI assistant](../Part%204%20-%20AI%20on%20top%20of%20everything/17%20-%20Work%20with%20an%20AI%20assistant/index.html) | `AGENTS.md`: an AI explains or changes it, with the skills | the module's practice: an AI adds a stock rule, the tests prove it | `AGENTS.md` for an app with a server and a database (LocalDB) |

Each app's README has the same table with the exact files.

## On the course pages only

A few things the course explains are not in any example, on purpose: the other UI technologies it compares with WPF
(WinUI 3, WinForms, .NET MAUI, Avalonia), MSIX packaging and code signing (the release files show where a signing step
would go), protecting a saved token with DPAPI, sign-in with Microsoft Entra ID (ClinicSuite uses Windows sign-in
instead), PostgreSQL, plug-ins, events and microservices. InventoryDesk's **Suppliers** feature, used as the example of "a
new feature" in modules 08, 12 and 15, is left for you to build as practice.

## Check all three at once

From the course's top folder, double-click `skills\tools\verify.cmd` (about 3 minutes; the first run takes longer, while
it downloads packages and builds). It builds each app with zero warnings, checks the code format, runs every test (the UI
tests open each app on screen: leave the computer alone for that minute), and writes `verification\VERIFICATION.md` with
screenshots of each app. Without LocalDB, ClinicSuite's database tests are skipped, and the report says how to install it.

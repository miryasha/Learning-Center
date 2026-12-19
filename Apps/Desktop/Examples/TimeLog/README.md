# TimeLog

A personal time tracker: pick a project, press **Start**, press **Stop**. Add time you forgot to track, see a weekly
report per project, and export it as CSV or JSON. It is the **small example app** for the course *Desktop Development in
C#: Best Practices from Scratch* (module 09, "Small app"): one project with folders, no repository layer, the database
used directly from the services. It is built the way the course teaches, with tests that prove it works end to end.

![The timer running on a project](docs/screenshots/02-timer-running.png)

| | |
|---|---|
| **Stack** | C# on .NET 10 (LTS) · WPF · MVVM with CommunityToolkit.Mvvm · .NET Generic Host · EF Core + SQLite · Serilog · Velopack · xUnit · FlaUI |
| **Shape** | View → ViewModel → Service → `TimeLogDbContext` → SQLite file, in one app project and one test project |
| **Status** | Builds with zero warnings; `dotnet format --verify-no-changes` finds nothing; 86 unit and integration tests and 3 end-to-end UI tests pass |

The other two example apps are bigger: InventoryDesk (the medium app, in `..\InventoryDesk`) adds a Core project and
repositories; ClinicSuite (the large app) adds modules. Start here if you are new: this one is the easiest to read.

## Before you start

| You need | Why | Check it |
|---|---|---|
| Windows 10 or 11 | WPF runs on Windows only | |
| The **.NET 10 SDK** | builds, runs and tests the app | `dotnet --list-sdks` shows a line that starts with `10.0.` |
| (optional) Visual Studio 2026 (not 2022: it cannot build .NET 10) with the workload **.NET desktop development** | an editor with a debugger; it installs the .NET 10 SDK too | **Help › About** shows the version |
| (optional) Git | to clone this folder and follow modules 02 and 15 | `git --version` |

To install the SDK from a terminal: `winget install Microsoft.DotNet.SDK.10` (or download it from <https://dot.net>).
Close and reopen the terminal afterward, then run `dotnet --list-sdks` again.

Nothing else is installed by hand. The NuGet packages download on the first build (you need the internet once), and
SQLite is inside the app.

## Run it

In a terminal, in this folder (the one with `TimeLog.slnx`):

```
dotnet build
dotnet run --project TimeLog
```

Or open `TimeLog.slnx` in Visual Studio and press **F5**. `TimeLog.slnx` is the solution, the file that lists the projects:
`.slnx` is the newer format the .NET 10 SDK creates, so there is no `.sln` file. Open it with **Visual Studio 2026**: Visual Studio 2022 opens it but cannot build .NET 10 ("The current Visual Studio version does not support targeting .NET 10.0"), so install Visual Studio 2026 Community (free) next to it. File Explorer may show it as just **TimeLog**, of type
*Microsoft Visual Studio Solution*, because Windows hides file endings (**View › Show › File name extensions** shows
them): double-click that one, not the `TimeLog` folder.

The app keeps its files in **`%LocalAppData%\Contoso\TimeLog\`** (paste that into File Explorer's address bar):

| File | What it is |
|---|---|
| `timelog.db` | The SQLite database, in WAL mode (so you may also see `timelog.db-wal` and `timelog.db-shm` while it runs). Created and upgraded at startup. |
| `usersettings.json` | What you chose last time: the theme and the last project. Written by the app; deleting it is harmless. |
| `logs\timelog-YYYYMMDD.log` | One log file per day, the newest 14 kept. Look here first when something goes wrong (**Help › Open log folder**). |
| `backups\timelog-YYYYMMDD-HHMMSS-before-upgrade.db` | A copy made just before a new version changes the database. The newest 5 kept. |

To use another folder (a demo, a test copy), give it on the command line or in an environment variable:

```
dotnet run --project TimeLog -- --data-dir C:\Temp\TimeLogDemo
set TIMELOG_DATA_DIR=C:\Temp\TimeLogDemo
```

The tests always use a folder under `%TEMP%`, never yours. Only one copy of the app runs per data folder: a second one
says "TimeLog is already open." and closes.

Settings that ship with the app are in `TimeLog\appsettings.json`, section `TimeLog`, read through
`IOptions<TimeLogOptions>`:

| Setting | Default | What it does |
|---|---|---|
| `RoundToMinutes` | `5` | Every start and end time rounds to the nearest 5 minutes. Must be 1 to 60, or the app says so at start and closes. |
| `LogFilesToKeep` | `14` | How many daily log files to keep. |
| `UpdateSource` | empty | Where the installed app looks for updates (see *Release it*). Empty means updates are off. |

Any setting can be changed for one run: `dotnet run --project TimeLog -- --TimeLog:RoundToMinutes=1`.

## What you should see

A ten-minute tour that touches every feature. Use an empty demo folder so your own data is not involved:

```
dotnet run --project TimeLog -- --data-dir C:\Temp\TimeLogDemo
```

| Do this | You should see |
|---|---|
| 1. Look at the window. | The title **TimeLog 1.0.0**, the **Timer** page, "No timer running.", an empty project list, and **Start** grayed out: there is no project to track time on yet. |
| 2. Click **Projects** (top). Type `Website`, **Add project**. Then `Support`, **Add project**. Then `website`, **Add project**. | "Added Website." and "Added Support." Then red text: "There is already a project called website." Names are unique, whatever the capital letters. |
| 3. Click **Support** in the list, then **Archive**. | "Archived Support. Its time stays in the reports." The list shows *archived* next to Support. ![](docs/screenshots/01-projects.png) |
| 4. Click **Timer**. Click **Website**. Type `Home page` in **Note**, then **Start**. | Only Website is offered (archived projects are hidden). **Start** turns on only after you pick a project. After **Start**: "Running on Website since 6:45 PM" (your time), the clock counts up, **Start** grays out and **Stop** turns on. The start is rounded to the nearest 5 minutes, so the clock may not start at 0:00:00. |
| 5. **Stop**. | "Stopped: 0:05 on Website." (or 0:00 if you stopped within a few minutes: times round to 5 minutes) and the entry at the top of **Newest entries**, with its note. |
| 6. Under **Add time you forgot**: pick a past Monday as **Day**, **From** `09:00`, **To** `10:30`, **Add entry**. Then **From** `10:00`, **To** `11:00`, **Add entry**. Then **From** `10:30`, **To** `11:15`, **Add entry**. | "Added 1:30 on Website." Then red text: "This overlaps the entry from 9:00 AM to 10:30 AM on ... Entries cannot overlap." Nothing is saved. Then "Added 0:45 on Website." ![](docs/screenshots/03-overlap-refused.png) |
| 7. Click **Report**. In **Go to the week of**, pick any day of that week. Then **CSV** (next to "Export this week as"). | "Week of Monday, ...", Website **2:15** (2.25 hours) and "Total this week: 2:15". **CSV** opens Save As with the name `timelog-week-YYYY-MM-DD.csv` filled in. Save it: "Saved the report as timelog-week-....csv." Open the file: `Week,Project,Hours,Minutes` and one line for Website. **JSON** does the same as JSON. ![](docs/screenshots/04-weekly-report.png) |
| 8. Tick **Dark theme**. Go back to **Timer**, **Start** again, and close the window. Run the same `dotnet run` command again. Then run it a second time while the first window is still open. | The whole window turns dark at once. After the restart: still dark, Website still selected, and the timer still running since the time you started it (a running timer is just an entry with no end yet). The second copy says "TimeLog is already open." and closes. ![](docs/screenshots/05-dark-theme.png) |

Then try the menus: **File › Back up my data...** saves a full copy of the database where you choose (the status line
says "Backed up to ..."), and **Help › Open log folder** opens the folder with today's log. Every start writes a line like
"TimeLog 1.0.0 started. Data folder: C:\Temp\TimeLogDemo". **Help › Check for updates** says updates are not set up:
that is right until you follow *Release it* below.

Delete `C:\Temp\TimeLogDemo` when you are done. The UI tests do these same steps and check these same texts, so this
table stays true: `A_user_tracks_time_and_sees_it_in_the_weekly_report` (steps 1 to 7, and the dark theme in 8),
`The_data_the_running_timer_and_the_theme_are_still_there_after_a_restart` (the restart in 8) and
`A_second_copy_on_the_same_data_folder_says_it_is_already_open_and_closes` (the second copy in 8).

## Test it

```
dotnet test --filter "Category!=UI"      # unit and integration tests: a few seconds
dotnet test                              # everything, including the UI tests that start the real app (about 15 seconds more)
dotnet format --verify-no-changes        # the code style check CI runs; "dotnet format" fixes what it reports
```

| Tests | What they prove |
|---|---|
| `TimeEntryServiceTests` (17) | Every timer rule, with `FakeClock` so time is under control: one timer at a time, no overlaps (entries that only touch are fine), rounding, an end after the start, nothing in the future, no archived projects, the note length, times read back as UTC |
| `ProjectServiceTests` (8) | Names required, unique (any capitals), at most 60 characters; colors; archive and restore; a project with a running timer cannot be archived |
| `ReportServiceTests` (6), `ReportExporterTests` (3) | Weeks start on Monday in the user's time zone; totals per project, biggest first; an entry across the end of the week is cut at midnight; a running timer counts up to now; the exact CSV and JSON written |
| `TimerViewModelTests` (13), `ReportViewModelTests` (5), `ProjectsViewModelTests` (5), `MainViewModelTests` (6) | Each screen without a window: **Start** is off until a project is chosen, a broken rule's message is shown, the last project is chosen again, a project picked while the page is still loading stays picked, export and backup ask for a file and do nothing on Cancel, the theme is applied and saved, an update is installed only after the user agrees |
| `UserSettingsStoreTests` (5) | `usersettings.json` is written in one piece (a temporary file, then a move); a damaged file gives the defaults; a failed save does not crash |
| `MigrationTests` (2), `DatabaseUpgraderTests` (4), `BackupServiceTests` (5) | The migrations match the model; an older database is backed up first, then upgraded with its data kept; WAL mode is switched on; a `VACUUM INTO` copy has the same data, waits for a file that is locked for a moment, never overwrites the live database, and only the newest upgrade copies are kept |
| `CompositionTests` (3), `AppPathsTests` (4) | The real DI container builds every screen; `appsettings.json` reaches the services; a wrong setting stops the app with a clear message; the data folder and the one-copy rule |
| `UiTests/EndToEndTests` (3) | The real `TimeLog.exe`, driven like a user: the tour above, a restart, and a second copy |

The UI tests need a signed-in Windows desktop, so CI skips them (`Category!=UI`). They use Windows UI Automation, not the
mouse or keyboard, so you can keep working while they run; just do not close the windows they open, and do not lock the
screen. Each test uses its own data folder under `%TEMP%\TimeLog.UiTests`. To see every step, set
`TIMELOG_UI_SCREENSHOTS` to a folder and run the UI tests: a picture of each step lands there (`01-projects.png` to
`06-after-restart.png`; the ones in `docs/screenshots` were made that way). To test another build of the app, set
`TIMELOG_APP_EXE` to its `TimeLog.exe`.

If a UI test fails, its message names a screenshot (in `%TEMP%\TimeLog.UiTests\failures`), the test's data folder with
the app's log (kept when a test fails), and whether the app was still responding. When the theme check fails, it also
says what the screen itself showed at that point, or which program's window covered it (its name only, never a window
title), so a window that really drew nothing can be told apart from a picture that failed. UI tests need the PC to
themselves: a window you open or move during the run can cover the app and fail the check.

`QueryGate.cs` shows how to test a race, the kind of bug that fails once in fifty runs: it holds one database query open,
so a test can click at exactly the moment the app is waiting, every time. `TimerViewModelTests` and
`ProjectsViewModelTests` use it to prove that a click during loading is never undone.

## Where things are, and why

```
TimeLog/                            (this folder)
├── TimeLog.slnx                    the solution: open this
├── Directory.Build.props           settings both projects share: nullable, warnings are errors, analyzers, version, company
├── .editorconfig                   code style, enforced by the build and by dotnet format; every rule turned down says why
├── .gitattributes  .gitignore      line endings, and what Git never stores (bin, obj, *.db*)
├── global.json                     the .NET SDK this folder builds with (10.0.100 or a newer 10.0)
├── dotnet-tools.json               dotnet-ef and vpk, pinned: run "dotnet tool restore" once
├── CHANGELOG.md                    what changed in each version
├── build/release.ps1               makes the installer with Velopack
├── .github/                        CI (format check, build, tests on every push and pull request), the pull request checklist
├── docs/screenshots/               pictures for this README, made by the UI tests
├── TimeLog/                        the app (WPF)
│   ├── Program.cs                  Main: Velopack first, then the WPF app
│   ├── App.xaml(.cs)               the composition root: one copy only, DI, logging, crash handlers, database upgrade
│   ├── appsettings.json            shipped settings, read as IOptions<TimeLogOptions>
│   ├── Models/                     TimeEntry, Project, and the report's records: plain data, no logic
│   ├── ViewModels/                 one per screen (the controllers): Main, Timer, Report, Projects
│   ├── Views/                      XAML only: MainWindow, TimerView, ReportView, ProjectsView
│   ├── Themes/                     Light.xaml and Dark.xaml (same keys, different colors) and Styles.xaml
│   ├── Services/                   the rules (TimeEntryService, ProjectService), ReportService, IClock, exporters,
│   │                               UserSettingsStore, dialogs, theme, updates, BusinessRuleException
│   └── Data/                       TimeLogDbContext, Migrations/, AppPaths, DatabaseUpgrader, BackupService
└── TimeLog.Tests/                  xUnit: services, ViewModels, database, composition; FakeClock, Fakes/
    └── UiTests/                    end-to-end tests of the real app (FlaUI)
```

**Why so few layers?** It is a small app for one user on one PC. The services use `TimeLogDbContext` directly; a
repository layer would add files without adding safety. The rules still live in one place (`Services/`), so they are
tested without a window, and the ViewModels never touch the database.

**Where is the controller?** Each screen's ViewModel. `TimerViewModel` holds the fields and the commands, calls
`TimeEntryService`, and shows a broken rule's message. It never touches a WPF control.

**One click through the code: Start.**

1. `Views/TimerView.xaml`: the button is bound to `StartCommand`. It is off while no project is selected (`CanStart`).
2. `TimerViewModel.StartAsync` calls `TimeEntryService.StartAsync(project, note)`.
3. `TimeEntryService.StartAsync` checks the rules (the project is active, no timer is running, no overlap), rounds the
   time from `IClock`, and saves a `TimeEntry` with no end. A broken rule throws `BusinessRuleException` with a message.
4. Back in the ViewModel: on `BusinessRuleException`, show the message; on success, show "Running on ..." and tick.

**Add an export format.** Write a class that implements `IReportExporter` (say, Markdown) and add one line in
`App.xaml.cs`. The report page shows a button for every exporter it is given; no other file changes.

**Change the model.** Change the class in `Models/`, then:

```
dotnet tool restore
dotnet ef migrations add AddBillable --project TimeLog --output-dir Data/Migrations
dotnet test --filter "Category!=UI"
```

`MigrationTests` fails if you change the model and forget the migration. The next start backs up the database, then
applies the migration (`DatabaseUpgrader`).

## What each course module shows here

| Course module | Where it is in this folder |
|---|---|
| [01 Start here](../../Part%201%20-%20Code%20like%20a%20professional/01%20-%20Start%20here%20-%20tools%20and%20your%20first%20app/index.html) | *Before you start* and *Run it* above: the SDK, `dotnet build`, `dotnet run`, `dotnet test`, `TimeLog.slnx` |
| [02 Git and GitHub](../../Part%201%20-%20Code%20like%20a%20professional/02%20-%20Git%20and%20GitHub%20-%20track%20every%20change/index.html) | `.gitignore` (with `*.db*`: never commit data), `.gitattributes`, `.github/pull_request_template.md`, `.github/workflows/ci.yml` |
| [03 Clean code](../../Part%201%20-%20Code%20like%20a%20professional/03%20-%20Clean%20code%20in%20C%23/index.html) | `.editorconfig`, `Directory.Build.props` (warnings are errors), `dotnet format --verify-no-changes` in CI, names like `StartAsync` and `BusinessRuleException` |
| [04 SOLID and DI](../../Part%201%20-%20Code%20like%20a%20professional/04%20-%20SOLID%20and%20dependency%20injection/index.html) | `App.xaml.cs` (`BuildHost`), `IClock`, `IEnumerable<IReportExporter>` (CSV and JSON), `IDialogService` and `IFileDialogService` kept apart, one `DialogService` behind both |
| [05 Testing](../../Part%201%20-%20Code%20like%20a%20professional/05%20-%20Testing%20your%20code/index.html) | `TimeLog.Tests`: `FakeClock`, `Fakes/`, rule tests on SQLite in memory (`SqliteTestDatabase`), real files for upgrades and backups, ViewModel tests, UI tests |
| [06 UI technology](../../Part%202%20-%20Build%20Windows%20desktop%20apps/06%20-%20Pick%20the%20UI%20technology/index.html) | WPF; `Themes/Light.xaml` and `Dark.xaml` swapped at run time through `DynamicResource`; `BooleanToVisibilityConverter` in `Styles.xaml` |
| [07 MVVM](../../Part%202%20-%20Build%20Windows%20desktop%20apps/07%20-%20MVVM%20-%20where%20the%20controller%20lives/index.html) | `ViewModels/`: `[ObservableProperty]`, `[RelayCommand]`, `CanExecute` (Start), the busy bar bound to `ExportCommand.IsRunning` and `BackUpCommand.IsRunning`; views with no code |
| [08 Architecture](../../Part%202%20-%20Build%20Windows%20desktop%20apps/08%20-%20Architecture%20-%20from%20layers%20to%20modules/index.html) | The small shape: one project, folders as layers, no repository layer |
| [09 Three example apps](../../Part%202%20-%20Build%20Windows%20desktop%20apps/09%20-%20Three%20example%20apps%20-%20structured/index.html) | This is the small app, TimeLog: compare its tree with the page |
| [10 Desktop essentials](../../Part%202%20-%20Build%20Windows%20desktop%20apps/10%20-%20Desktop%20essentials/index.html) | `Data/AppPaths.cs` (`%LocalAppData%\Contoso\TimeLog`, `--data-dir`, `TIMELOG_DATA_DIR`), `UserSettingsStore` (theme, last project), `TimeLogOptions` + `appsettings.json` checked at start, Serilog, the three crash handlers and the one-copy `Mutex` in `App.xaml.cs`, **Help › Open log folder** |
| [11 Databases](../../Part%203%20-%20Data,%20docs%20and%20shipping/11%20-%20Choose%20a%20database/index.html) | `Data/TimeLogDbContext.cs`: SQLite, a context factory (one short-lived context per operation), times stored as UTC, WAL mode |
| [12 Migrations](../../Part%203%20-%20Data,%20docs%20and%20shipping/12%20-%20Migrations%20-%20change%20the%20schema%20safely/index.html) | `Data/Migrations/` (two: `InitialCreate`, `AddProjectArchive`), `DatabaseUpgrader.cs` (backup first), `MigrationTests.cs` |
| [13 Backups](../../Part%203%20-%20Data,%20docs%20and%20shipping/13%20-%20Backups%20and%20restore/index.html) | `Data/BackupService.cs`: `VACUUM INTO` for **File › Back up my data...** and before each upgrade; `BackupServiceTests.cs` |
| [14 Documentation](../../Part%203%20-%20Data,%20docs%20and%20shipping/14%20-%20Documentation%20that%20stays%20true/index.html) | This README (its tour is checked by the UI tests), `CHANGELOG.md`, XML comments on the services |
| [15 Release](../../Part%203%20-%20Data,%20docs%20and%20shipping/15%20-%20Build,%20version%20and%20release/index.html) | `Program.cs` (`VelopackApp.Build().Run()`), `Services/UpdateService.cs` (`UpdateManager`), `build/release.ps1` (`vpk pack`), `<Version>` in `Directory.Build.props` |
| [16 Capstone](../../Part%203%20-%20Data,%20docs%20and%20shipping/16%20-%20Capstone%20-%20build%20it,%20check%20it/index.html) | A finished small app to compare with yours |
| [17 Work with an AI assistant](../../Part%204%20-%20AI%20on%20top%20of%20everything/17%20-%20Work%20with%20an%20AI%20assistant/index.html) | `AGENTS.md`: what an AI must know before it changes this app (its rules, commands and tests) |

## Release it

TimeLog ships with [Velopack](https://velopack.io): an installer for the current user (no administrator rights) and
updates from a folder or a web address.

```
dotnet tool restore
powershell -ExecutionPolicy Bypass -File build\release.ps1
```

The script publishes a self-contained `win-x64` build into `publish\` (users install no .NET) and runs `vpk pack`. In
`releases\` you get `TimeLog-win-Setup.exe` (the installer), `TimeLog-win-Portable.zip`, the full package and the feed
files. Both folders are ignored by Git. Running `Setup.exe` installs TimeLog into `%LocalAppData%\TimeLog\` with a
Start menu and a desktop shortcut; **Settings › Apps** removes it. Your data is in a different folder
(`%LocalAppData%\Contoso\TimeLog\`), so uninstalling or updating never touches it.

To ship an update:

1. Set `UpdateSource` in `TimeLog\appsettings.json` to where the `releases\` files will be (a web address, or a shared
   folder such as `\\server\apps\TimeLog`), and build the first version with it.
2. For the next version, add a section to `CHANGELOG.md` and set `<Version>1.1.0</Version>` in `Directory.Build.props`.
3. Run `build\release.ps1` again (keep the old files in `releases\`, so it can make a small "delta" package), and copy
   `releases\` to the update location.
4. In the installed app: **Help › Check for updates** says "Version 1.1.0 is ready to install."; **Help › Install update
   and restart** does it.

**Help › Check for updates** only works in an installed copy; with `dotnet run` it tells you so. Sign `TimeLog.exe`
before packing for real users (the place is marked in `release.ps1`), or Windows SmartScreen warns about it.

## When something goes wrong

| You see | Do this |
|---|---|
| `NETSDK1045` or "The current .NET SDK does not support targeting .NET 10.0" | Install the .NET 10 SDK (see *Before you start*). `dotnet --list-sdks` should show a 10.0 line. |
| `NU1202: Package ... 11.0.x is not compatible with net10.0` | A package was added without a version. Use `--version 10.0.*`. |
| Build error "The process cannot access the file ... TimeLog.exe because it is being used by another process" | TimeLog is still running. Close it (or end `TimeLog.exe` in Task Manager) and build again. |
| `dotnet ef` or `dotnet vpk`: "Could not execute because the specified command or file was not found" | Run `dotnet tool restore` in this folder. |
| CI fails at *Check formatting* | Run `dotnet format` in this folder and commit what it changed. |
| "TimeLog is already open." but no window is visible | An earlier copy is still closing, or hangs: end `TimeLog.exe` in Task Manager. |
| "TimeLog cannot start: appsettings.json has a wrong value." | The message names the setting. Fix it in `appsettings.json` next to `TimeLog.exe` (for example `RoundToMinutes` must be 1 to 60). |
| "TimeLog could not update its database and will close." | Read the newest file in `logs\`. The copy made just before is in `backups\` (`...-before-upgrade.db`). |
| The timer showed 0:02:13 right after **Start**, or a short entry is 0:00 | That is the rounding: times round to the nearest 5 minutes. Set `RoundToMinutes` to `1` to see exact minutes. |
| A UI test fails | The failure message names a screenshot in `%TEMP%\TimeLog.UiTests\failures`. Close any TimeLog window it left open, keep the screen unlocked, and run it again. |

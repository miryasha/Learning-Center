# InventoryDesk

A small stock app for a small business: products, stock received and issued, low-stock warnings, CSV import, backups
and restore. It is the **working example** for the course *Desktop Development in C#: Best Practices from Scratch*: the
medium app from module 09, built the way the course teaches, with tests that prove it works end to end.

![The product list: a low-stock row is tinted](docs/screenshots/03-list-with-low-stock.png)

| | |
|---|---|
| **Stack** | C# on .NET 10 (LTS) · WPF · MVVM with CommunityToolkit.Mvvm · .NET Generic Host · EF Core + SQLite · Serilog · xUnit · FlaUI |
| **Shape** | View → ViewModel → Service → Repository → Database, in four projects: App, Core, Data, Tests |
| **Status** | Builds with zero warnings; `dotnet format` finds nothing; 109 unit and integration tests and 3 end-to-end UI tests pass |

## What you need first

| You need | Why | Check it |
|---|---|---|
| Windows 10 or 11 | WPF runs on Windows only | |
| The **.NET 10 SDK** | builds and runs the app | `dotnet --list-sdks` shows a `10.0.` line |
| (optional) Visual Studio 2026 (not 2022: it cannot build .NET 10), workload *.NET desktop development* | an editor with a designer and a debugger | **Help › About** shows the version |
| (optional) Git | to clone this folder and follow modules 02 and 15 | `git --version` |

To install the SDK: `winget install Microsoft.DotNet.SDK.10` (or download it from dot.net). Nothing else is installed:
the packages come down with the first build, and SQLite is inside the app.

## Run it

In this folder:

```
dotnet build
dotnet run --project src/InventoryDesk.App
```

Or open `InventoryDesk.slnx` in Visual Studio and press F5. `InventoryDesk.slnx` is the solution, the file that lists the
five projects: `.slnx` is the newer format the .NET 10 SDK creates, so there is no `.sln` file. Open it with **Visual Studio 2026**: Visual Studio 2022 opens it but cannot build .NET 10 ("The current Visual Studio version does not support targeting .NET 10.0"), so install Visual Studio 2026 Community (free) next to it. File Explorer may show it as just
**InventoryDesk**, of type *Microsoft Visual Studio Solution*, because Windows hides file endings (**View › Show › File
name extensions** shows them).

The app keeps its files in **`%LocalAppData%\Contoso\InventoryDesk\`** (paste that into File Explorer's address bar):

| File | What it is |
|---|---|
| `inventory.db` | The SQLite database. Created and upgraded at startup. |
| `usersettings.json` | What the user chose last time (the **Low stock only** filter). Written by the app; deleting it is harmless. |
| `logs\inventorydesk-YYYYMMDD.log` | One log file per day, the newest 14 kept. Look here first when something goes wrong. |
| `backups\inventory-YYYYMMDD-HHMMSS-reason.db` | Copies of the database. The reason is `daily` (first start of the day, when the newest copy is over a day old), `manual` (**Back up now**), `before-migration` (before an upgrade) or `before-restore`. The time in the name is UTC; the restore screen shows it in local time. The newest 10 kept. |

To use another folder (a demo, a test copy): `dotnet run --project src/InventoryDesk.App -- --data-dir C:\Temp\InventoryDeskDemo`,
or set the environment variable `INVENTORYDESK_DATA_DIR`. The tests always use a folder under `%TEMP%`, never yours.
Only one copy of the app runs per data folder: a second one says "InventoryDesk is already open." and closes.

How many backups and log files to keep is in `src/InventoryDesk.App/appsettings.json` (section `Inventory`), read through
`IOptions<InventoryOptions>`. Any of them can be overridden for one run: `-- --Inventory:BackupsToKeep=3`.

## What you should see

A ten-minute tour that touches every feature. Start with an empty demo folder so your own data is not involved:

```
dotnet run --project src/InventoryDesk.App -- --data-dir C:\Temp\InventoryDeskDemo
```

| Do this | You should see |
|---|---|
| 1. Look at the window. | The title **InventoryDesk 1.0.0**, an empty list, "0 products, 0 low on stock" under it. The line at the bottom says "Daily backup saved to C:\Temp\InventoryDeskDemo\backups\inventory-…-daily.db": the first start of the day makes a copy. |
| 2. **New product**: Name `Hex bolt M8`, SKU `  ab-100 `, Quantity `240`, Reorder level `50`. | **Save** is greyed out until the name is filled in. After **Save**: the list shows **AB-100** (trimmed, upper case) and "1 product, 0 low on stock". |
| 3. **New product**: Name `Washer 8 mm`, SKU `AB-100`, Quantity `12`, Reorder level `40`, **Save**. | Red text: "SKU AB-100 is already used." You stay on the editor; nothing is saved. |
| 4. Change the SKU to `AB-220` and **Save**. | "2 products, 1 low on stock"; the washer row is tinted (12 is at or below 40). |
| 5. Type `washer` in **Search**, slowly or fast. | After a short pause the list shows only the washer: one search runs when you stop typing, not one per key. Clear the box. |
| 6. Tick **Low stock only**. Close the app, then run the same command again. | Only the washer is listed. After the restart the box is still ticked: the choice is saved in `usersettings.json`. |
| 7. Select the washer, **Receive / issue stock**. Amount `13`, **Issue**. | "Only 12 of AB-220 on hand: you cannot issue 13." On hand stays 12. |
| 8. Amount `100`, Note `Delivery 7781`, **Receive**. | "Received 100. On hand: 112." and the movement at the top of the history. |
| 9. **Back to products**, then untick **Low stock only**. | "0 products, 0 low on stock" while the box is ticked (nothing is low any more), then "2 products, 0 low on stock". |
| 10. **Back up now** (top right). | The bottom line says "Backed up to …-manual.db". |
| 11. **Import CSV...**, **Browse...** to `docs\guide\sample-products.csv` in this folder, **Import**. | "Imported 3 products. 2 rows were not imported (see below)." Line 4: `Quantity "many" is not a whole number.` Line 6: `SKU AB-100 is already used.` **Back to products**: "5 products, 1 low on stock". |
| 12. **Restore from backup...** | Two copies, newest first: "Back up now" and "Daily, at start-up", with when they were made and their size. |
| 13. Select "Back up now", **Restore selected backup**. | A question explains what will happen. Press **Yes**: "Restored the backup from … Your data from just before is saved as inventory-…-before-restore.db." The list now has three copies. |
| 14. **Back to products**. | "2 products, 0 low on stock": the imported products are gone, as they were not in that backup. (To undo, restore the "Before a restore" copy.) |
| 15. Leave the app open and run the same `dotnet run` command again. | A message: "InventoryDesk is already open." Press **OK**; the second copy closes and the first is untouched. |
| 16. Close the app. Open `C:\Temp\InventoryDeskDemo`. | `inventory.db`, `usersettings.json`, `backups\` with a `daily`, a `manual` and a `before-restore` copy, and `logs\` with a line "InventoryDesk 1.0.0 starting. Data folder: C:\Temp\InventoryDeskDemo" for each start. |

Delete `C:\Temp\InventoryDeskDemo` when you are done. The UI tests do these same steps and check these same texts, so
this table stays true: `A_user_can_add_products_find_them_and_move_stock` (steps 1 to 14 and the files in 16),
`Products_are_still_there_after_a_restart` (the restart in 6) and
`A_second_copy_on_the_same_data_says_it_is_already_open_and_closes` (15).

The user guide for people who *use* the app is in [`docs/guide/`](docs/guide/README.md): one page per task.

| Import with problems listed | Choosing a backup to restore |
|---|---|
| ![Import result](docs/screenshots/07-import-result.png) | ![Restore](docs/screenshots/08-restore-choose.png) |

## Test it

```
dotnet test --filter "Category!=UI"      # unit and integration tests: a few seconds
dotnet test                              # everything, including the UI tests that start the real app (about 15 more seconds)
dotnet format --verify-no-changes        # the code style check CI runs; "dotnet format" fixes what it reports
```

| Tests | What they prove |
|---|---|
| `tests/InventoryDesk.Tests/Products`, `Stock` | Every business rule (fakes, no database), the CSV import (good rows, bad rows by line, cancel), and every screen's ViewModel (no window), including search-as-you-type running one search |
| `tests/InventoryDesk.Tests/Backups`, `Shell`, `Services` | The restore screen (nothing happens on No), the backup messages, and `usersettings.json` (saved, damaged file ignored) |
| `tests/InventoryDesk.Tests/Data` | Real SQL against SQLite, built with the real migrations: the unique SKU index, search, the list query, the stock transaction, backup-then-migrate, and backup files themselves: names with the reason, `PRAGMA integrity_check`, the daily rule, restore (including an older version's backup), damaged files refused |
| `tests/InventoryDesk.Tests/ArchitectureTests.cs` | The dependency rules: Core uses no WPF and no EF Core; only `App.xaml.cs` mentions Data; ViewModels use no WPF types |
| `tests/InventoryDesk.Tests/CompositionTests.cs` | The real DI container builds every screen; settings reach the backups through `IOptions`; the data folder and the one-copy rule |
| `tests/InventoryDesk.UiTests` | The real `.exe`, driven like a user: the tour above, a restart, and a second copy |

The UI tests need a signed-in Windows desktop, so CI skips them. They use UI Automation, not the mouse or keyboard, so
you can keep working while they run; just do not close the windows they open. To see every screen without building anything yourself, set
`INVENTORYDESK_UI_SCREENSHOTS` to a folder and run the UI tests: a picture of each step lands there
(the ones in `docs/screenshots` were made that way).

## Where things are, and why

```
InventoryDesk/
├── InventoryDesk.slnx              the solution: open this
├── Directory.Build.props           settings every project shares: nullable, warnings as errors, analyzers, version, company
├── .editorconfig                   code style, enforced by the build and by dotnet format; every rule turned down says why
├── .gitattributes  .gitignore      line endings (C# files are CRLF on every checkout) and what Git never stores
├── global.json                     the .NET SDK this repo builds with (10.0.100 or newer 10.0)
├── dotnet-tools.json               dotnet-ef pinned to 10.0.16: run "dotnet tool restore" once
├── CHANGELOG.md                    what changed in each release
├── docs/adr/                       why WPF, why SQLite, why feature folders: one page each
├── docs/guide/                     the user guide, and the sample CSV file the tour imports
├── .github/                        CI (format, build, test), release on a tag, the pull request checklist
├── src/
│   ├── InventoryDesk.App/          WPF: Views, ViewModels (the controllers), startup in App.xaml.cs
│   │   ├── Products/  Stock/       one folder per feature: View + ViewModel side by side (list, editor, import; stock)
│   │   ├── Backups/                the restore screen
│   │   ├── Shell/  Navigation/     the main window (header buttons, status line) and page switching
│   │   ├── Services/               AppPaths (where files go), UserSettingsStore, dialogs, the open-file dialog
│   │   ├── Converters/             how a value looks: UTC to local time, a backup's reason in words
│   │   ├── appsettings.json        shipped settings, read as IOptions<InventoryOptions>
│   │   └── App.xaml.cs             the composition root: one copy only, DI, logging, crash handlers, database upgrade
│   ├── InventoryDesk.Core/         the rules: entities, services, the CSV import, interfaces. No WPF, no EF Core
│   └── InventoryDesk.Data/         EF Core + SQLite: AppDbContext, repositories, the list query, migrations, backups
└── tests/
    ├── InventoryDesk.Tests/        unit, integration, architecture tests
    └── InventoryDesk.UiTests/      end-to-end tests of the real app
```

The arrows point inward: **App → Core ← Data**. Core declares what it needs (`IProductRepository`, `IProductQueries`,
`IBackupService`); Data provides it. The App references Data only so `App.xaml.cs` can register it.

**Where is the controller?** Each screen's ViewModel: `ProductEditorViewModel` is the product editor's controller. It holds
the fields and the commands, calls `IProductService`, and shows a broken rule's message. It never touches the database or a
WPF control, which is why it can be tested without a window.

**Reads and writes take different roads (CQRS-lite).** A change goes View → ViewModel → `ProductService` (the rules) →
`ProductRepository`. The list only reads, so it goes straight to `IProductQueries`, whose one `Select` returns the five
columns the grid shows as `ProductRow` records: no rules to run, no entities to track.

**Every async call can be canceled.** Each Core interface takes a `CancellationToken ct = default` and passes it down to
EF Core. The list uses it to drop a search when another key is pressed; the import uses it for its **Cancel** button.

## Follow one click through the code

**Save** on the product editor:

1. `ProductEditorView.xaml`: the button is bound to `SaveCommand`; it is disabled while the name is blank.
2. `ProductEditorViewModel.SaveAsync`: builds a `Product` from the fields and calls `IProductService.SaveAsync`.
3. `ProductService.SaveAsync` (Core): trims, upper-cases the SKU, checks every rule, throws `BusinessRuleException` with a
   message for the user if one is broken.
4. `ProductRepository.AddAsync` (Data): a short-lived `AppDbContext` from the factory, one `INSERT`.
5. Back in the ViewModel: on `BusinessRuleException`, show the message and stay; on success, navigate to the list.

**Restore selected backup** on the restore screen:

1. `RestoreViewModel.RestoreAsync` asks `IDialogService.Confirm` first; on **No** it stops there.
2. `BackupService.RestoreAsync` (Data) copies the chosen file aside and checks it (`PRAGMA integrity_check`, and that it
   has a `Products` table). A bad file is refused with a `BusinessRuleException`: nothing has changed yet.
3. It backs up the data as it is now (`before-restore`), lets go of every open connection, copies the backup over the
   database with SQLite's backup API, then migrates it, so a backup from an older version works with this one.
4. The ViewModel shows what happened and reloads the list of copies; the product list reads the restored data next time.

## Common changes

**Change a rule.** Edit the service in Core (`ProductService`, `StockService`), then add or change the test that proves it
(`ProductServiceTests`, `StockServiceTests`). The screens and the CSV import need no change: they show whatever message the
rule throws.

**Add a column.** Add the property to the entity in Core, map it in `Data/Configurations`, then:

```
dotnet tool restore
dotnet ef migrations add AddLocation --project src/InventoryDesk.Data --startup-project src/InventoryDesk.App
dotnet test --filter "Category!=UI"
```

`MigrationTests` fails if you change the model and forget the migration. The next start of the app backs up the database
(`before-migration`), then applies the migration (`DatabaseUpgrader`). To show it in the list, add it to `ProductRow` and
to the `Select` in `ProductQueries`.

**Add a screen.** A ViewModel and a View in the feature's folder, a `DataTemplate` in `Shell/MainWindow.xaml`, a
`AddTransient` line in `App.xaml.cs`, a line in `CompositionTests`, and tests for the ViewModel.

**Add a feature.** The *Suppliers* feature from module 09 is not built: it is left as practice. Build it the same way as
Products: `Core/Suppliers` (entity, interfaces, service, rules), `Data` (configuration, repository, migration),
`App/Suppliers` (views, ViewModels), tests for each.

## Release

`.github/workflows/release.yml` does the release when a version tag is pushed:

1. Move everything under **Unreleased** in `CHANGELOG.md` to a new heading, for example `## [1.1.0] - 2027-01-15`.
2. Set `<Version>1.1.0</Version>` in `Directory.Build.props` (the window title and the log show it).
3. Commit, merge to `main`, then `git tag v1.1.0` and `git push origin v1.1.0`.

The workflow checks the tag matches `<Version>`, runs the tests, publishes a self-contained `win-x64` build (users install
no .NET), zips it as `InventoryDesk-v1.1.0-win-x64.zip`, and creates a GitHub release with that zip and the version's
CHANGELOG section as its notes. To build the same folder on your PC:

```
dotnet publish src/InventoryDesk.App -c Release -r win-x64 --self-contained -o publish
```

## Package versions

Microsoft packages (EF Core, Microsoft.Extensions.\*) are pinned to the **10.0** line, the same major version as .NET 10, and
updated together. Without a version, `dotnet add package` now takes 11.x, which needs .NET 11 and fails with **NU1202**.
The course commands use `--version 10.0.*`; this repository pins the exact patch (10.0.16) so every build is identical.

## Learn each part in the course

| Course module | Where it is in this repository |
|---|---|
| [01 Start here](../../Part%201%20-%20Code%20like%20a%20professional/01%20-%20Start%20here%20-%20tools%20and%20your%20first%20app/index.html) | *What you need first* and *Run it* above: the SDK, `dotnet build`, `dotnet run`, `dotnet test` |
| [02 Git and GitHub](../../Part%201%20-%20Code%20like%20a%20professional/02%20-%20Git%20and%20GitHub%20-%20track%20every%20change/index.html) | `.gitignore`, `.gitattributes`, `.github/pull_request_template.md`, `.github/workflows/ci.yml` |
| [03 Clean code](../../Part%201%20-%20Code%20like%20a%20professional/03%20-%20Clean%20code%20in%20C%23/index.html) | `.editorconfig`, `dotnet format --verify-no-changes` in CI, `Directory.Build.props` (warnings are errors), names like `IsLowStock` |
| [04 SOLID and DI](../../Part%201%20-%20Code%20like%20a%20professional/04%20-%20SOLID%20and%20dependency%20injection/index.html) | `App.xaml.cs` (`BuildHost`), constructor injection everywhere, interfaces in Core, `IDialogService` and `IFileDialogService` |
| [05 Testing](../../Part%201%20-%20Code%20like%20a%20professional/05%20-%20Testing%20your%20code/index.html) | `tests/`: fakes, SQLite in memory and in files, ViewModel tests, UI tests |
| [06 UI technology](../../Part%202%20-%20Build%20Windows%20desktop%20apps/06%20-%20Pick%20the%20UI%20technology/index.html) | WPF, and why: `docs/adr/0001-wpf-and-mvvm.md` |
| [07 MVVM](../../Part%202%20-%20Build%20Windows%20desktop%20apps/07%20-%20MVVM%20-%20where%20the%20controller%20lives/index.html) | `*ViewModel.cs`, `[ObservableProperty]`, `[RelayCommand]`, `Navigation/`, search as you type in `ProductListViewModel` |
| [08 Architecture](../../Part%202%20-%20Build%20Windows%20desktop%20apps/08%20-%20Architecture%20-%20from%20layers%20to%20modules/index.html) | The three projects, feature folders, `ArchitectureTests.cs`, CQRS-lite: `IProductQueries` → `ProductRow` |
| [09 Three example apps](../../Part%202%20-%20Build%20Windows%20desktop%20apps/09%20-%20Three%20example%20apps%20-%20structured/index.html) | This is the medium app, InventoryDesk |
| [10 Desktop essentials](../../Part%202%20-%20Build%20Windows%20desktop%20apps/10%20-%20Desktop%20essentials/index.html) | `Services/AppPaths.cs` (`%LocalAppData%\Contoso\InventoryDesk`), `UserSettingsStore`, `InventoryOptions` + `appsettings.json`, the one-copy `Mutex` in `App.xaml.cs`, Serilog, the crash handlers, the CSV import with `Progress<T>` and `IncludeCancelCommand` |
| [11 Databases](../../Part%203%20-%20Data,%20docs%20and%20shipping/11%20-%20Choose%20a%20database/index.html) | `Data/`: EF Core, SQLite, context factory, repositories, `CancellationToken` down to every query |
| [12 Migrations](../../Part%203%20-%20Data,%20docs%20and%20shipping/12%20-%20Migrations%20-%20change%20the%20schema%20safely/index.html) | `Data/Migrations`, `DatabaseUpgrader.cs` (`before-migration` backup first), `MigrationTests.cs` |
| [13 Backups](../../Part%203%20-%20Data,%20docs%20and%20shipping/13%20-%20Backups%20and%20restore/index.html) | `Data/BackupService.cs` (online backup, reasons in names, daily, restore with checks), `Backups/RestoreViewModel.cs`, `BackupServiceTests.cs` |
| [14 Documentation](../../Part%203%20-%20Data,%20docs%20and%20shipping/14%20-%20Documentation%20that%20stays%20true/index.html) | This README, `CHANGELOG.md`, `docs/adr/`, `docs/guide/`, XML comments on the interfaces |
| [15 Release](../../Part%203%20-%20Data,%20docs%20and%20shipping/15%20-%20Build,%20version%20and%20release/index.html) | `.github/workflows/release.yml`, `<Version>`, tags, `dotnet publish` |
| [16 Capstone](../../Part%203%20-%20Data,%20docs%20and%20shipping/16%20-%20Capstone%20-%20build%20it,%20check%20it/index.html) | A finished version of what the capstone asks for, and more: compare after you build yours |
| [17 Work with an AI assistant](../../Part%204%20-%20AI%20on%20top%20of%20everything/17%20-%20Work%20with%20an%20AI%20assistant/index.html) | `AGENTS.md`: what an AI must know before it changes this app (its rules, commands and tests); the module's practice adds a rule to `StockService` |

## When something goes wrong

| You see | Do this |
|---|---|
| `NETSDK1045` or "The current .NET SDK does not support targeting .NET 10.0" | Install the .NET 10 SDK (see *What you need first*). `dotnet --list-sdks` should show a 10.0 line. |
| `NU1202: Package ... 11.0.x is not compatible with net10.0` | A package was added without a version. Use `--version 10.0.*`. |
| `dotnet ef`: "Could not execute because the specified command or file was not found" | Run `dotnet tool restore` in this folder. |
| CI fails at *Check formatting* | Run `dotnet format` in this folder and commit what it changed. |
| "InventoryDesk is already open." but no window is visible | An earlier copy is still closing, or hangs: end `InventoryDesk.App.exe` in Task Manager. |
| The app shows "could not update its database" and closes | Read the newest file in `%LocalAppData%\Contoso\InventoryDesk\logs`. The copy made just before is in `backups\` (`…-before-migration.db`). |
| You used version 1.0.0 and your products are missing | 1.0.0 kept its files in `%LocalAppData%\InventoryDesk\`. Close the app and move them into `%LocalAppData%\Contoso\InventoryDesk\`. |
| A UI test fails | The failure message names a screenshot and the test's data folder under `%TEMP%\InventoryDesk.UiTests`. That folder is kept when a test fails: the screenshot, the database and the app's log are in it. Did you use the computer while it ran? Run it again. |

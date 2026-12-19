---
name: improve-the-example
description: Change one of the C# example apps (Examples/TimeLog, Examples/InventoryDesk, Examples/ClinicSuite) the way the course teaches - a rule, a field, a screen, a whole feature, or a bug fix - with tests, and prove it with verification. Use for any change to C# code in this folder.
---

# Improve an example app (C#)

The course has three working examples. Learners read them to see how things should be done, so every change must be an
example worth copying.

## Which app

| App | Shape | Its data code | Needs |
|---|---|---|---|
| `Examples/TimeLog` | small: one WPF project, folders as layers | `TimeLog/Data/` | .NET 10 SDK |
| `Examples/InventoryDesk` | medium: `src/InventoryDesk.App` → `.Core` ← `.Data` | `src/InventoryDesk.Data` | .NET 10 SDK |
| `Examples/ClinicSuite` | large: WPF shell + modules → ApiClient → Web API (Controller → Service → Repository) → SQL Server | `src/Server/ClinicSuite.Data` (server only) | .NET 10 SDK and SQL Server LocalDB |

If the person did not say which app, ask, or use InventoryDesk. The recipes below are written for InventoryDesk; for the
other two, the same steps apply in their own places: each app's `AGENTS.md` says where code goes, and its README has a
**Common changes** (or **Where things are**) section with the exact files.

## Read first

1. The app's `README.md`: what is where, and one click followed through the code.
2. The app's `AGENTS.md`: commands and the rules in short.
3. `skills/reference/csharp-desktop-rules.md`: every rule, with why. **Follow all of them.**
4. The code you will change and its tests. Copy the shape of what is there: same names, same patterns.

## Commands

Run from the app's folder. If `dotnet --list-sdks` shows no `10.0` line, use the .NET 10 SDK that verification found (it
is named in `verification/VERIFICATION.md`), or ask the person to install it: `winget install Microsoft.DotNet.SDK.10`.
These are InventoryDesk's; each app's `AGENTS.md` lists its own (ClinicSuite has two programs to run: the API, then the Shell).

```
dotnet build                                   must end with 0 warnings
dotnet test --filter "Category!=UI"            fast tests (seconds)
dotnet test                                    all tests, including the real app (do not touch the mouse)
dotnet tool restore                            once, before dotnet ef
dotnet ef migrations add <Name> --project src/InventoryDesk.Data --startup-project src/InventoryDesk.App
dotnet run --project src/InventoryDesk.App -- --data-dir C:\Temp\inventory-try     try it without touching real data
```

## Recipes

### Change a business rule

1. Find the rule in the Core service (`ProductService`, `StockService`).
2. First change or add the test that states the new rule (`ProductServiceTests`, `StockServiceTests`). Run it: it fails.
3. Change the service. Run the tests: they pass.
4. If a limit changed (a length), use the constant (`ProductService.NameMaxLength`) everywhere, and check the database
   mapping in `Data/Configurations` uses it too. A mapping change needs a migration (next recipe).
5. `CHANGELOG.md`, under **Unreleased** → **Changed**.

### Add a field (for example `Location` on Product)

1. Core: the property on the entity, with an XML comment. Any rule for it in the service, with tests.
2. Data: map it in `Configurations/ProductConfiguration.cs` (required? max length?).
3. Migration: `dotnet ef migrations add AddProductLocation …` (command above). Read the generated `Up` method: does it do
   exactly what you meant? An existing database gets the column on next start (backed up first).
4. App: the field on the ViewModel (`[ObservableProperty]`), a labeled TextBox in the View with an `AutomationId`, copied into
   the `Product` in `SaveAsync`, loaded in `Show`, compared in `HasChanges`. A grid column if the list should show it.
5. Tests: the service rule, the ViewModel (field saved), the repository if a query uses it. `MigrationTests` proves the
   migration matches the model. Extend the UI test if the screen flow changed.
6. `CHANGELOG.md` → **Added**.

### Add a screen

1. In the feature's folder: `XxxViewModel.cs` (`ObservableObject`, commands, no WPF types) and `XxxView.xaml` (+ code-behind
   with only `InitializeComponent()`).
2. `Shell/MainWindow.xaml`: a `DataTemplate` from the ViewModel to the View.
3. `App.xaml.cs`: `builder.Services.AddTransient<XxxViewModel>();`. `CompositionTests`: one line resolving it.
4. Navigate to it from an existing ViewModel with `navigation.NavigateTo<XxxViewModel>()`, then call its load method.
5. ViewModel tests with fakes (`Tests/Fakes`). `AutomationId` on every control a test needs.

### Add a whole feature (for example Suppliers, the practice feature)

Build it as a vertical slice, each step green before the next:

1. **Core** `Suppliers/`: `Supplier.cs`, `ISupplierRepository.cs`, `ISupplierService.cs`, `SupplierService.cs` (rules:
   name required, unique; whatever the person asks), `SupplierServiceTests` with a `FakeSupplierRepository`.
2. **Data**: `Configurations/SupplierConfiguration.cs`, `Repositories/SupplierRepository.cs`, register it in
   `DependencyInjection.AddInventoryData`, a migration `AddSuppliers`, repository tests with `SqliteTestDatabase`.
3. **App** `Suppliers/`: list and editor ViewModels and Views, DataTemplates, registrations, a way to get there
   (for example a **Suppliers** button in the shell header), ViewModel tests, `CompositionTests` lines.
4. A UI test for the main path, if the person wants one.
5. README (*Where things are*, *Common changes* no longer calls Suppliers "not built"), `CHANGELOG.md`, and an ADR only if
   a big decision was made.

### Fix a bug

1. Reproduce it. Write a test that fails **because of the bug**, named for the right behavior.
2. Fix the cause. The test passes; all others still pass.
3. `CHANGELOG.md` → **Fixed**.

A test that fails only sometimes is usually a **race**: something the user (or the test) does while the app waits. Do not
add a sleep or a longer timeout. Find the wait, then hold it open on purpose so the test fails every time the bug is there:
TimeLog's `QueryGate` (an EF Core interceptor that pauses one query) and its `..._stays_picked_whichever_query_is_slow`
tests show how.

## Definition of done

- [ ] `dotnet build` with 0 warnings; every test passes, UI tests included (`skills\tools\verify.cmd` reports PASS for all checks)
- [ ] Every new or changed rule has a test named for its behavior
- [ ] Code is where `csharp-desktop-rules.md` section 1 says; `ArchitectureTests` still pass
- [ ] Model changed → a migration is included and was read
- [ ] `CHANGELOG.md` under **Unreleased**; README updated if how to run, test or use it changed
- [ ] If the change touches something a course page shows (a file name, a class, a command), that page still agrees, or
      tell the person which module now differs

## Never

- Business rules in ViewModels, Views, code-behind or converters. Database code outside the app's data code (table above);
  in ClinicSuite, any database access from the desktop at all.
- `using System.Windows` in a ViewModel. In InventoryDesk, a reference to Data from anything but `App.xaml.cs`; in
  ClinicSuite, a module referencing another module, or the desktop referencing a server project.
- `async void` (except event handlers), `.Result`, `.Wait()` on the UI thread. `catch (Exception) { }`.
- `EnsureCreated()`. Editing an existing migration. Microsoft packages from another major than 10.0.
- Disabling warnings or tests to get green.

Report to the person: what changed (files and why), what the tests now prove, and the verification result.

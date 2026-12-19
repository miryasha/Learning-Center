# C# desktop rules

The rules every change to a C# desktop app in this folder must follow. They are the course's rules in one list, so an AI
(or a person) can check work against them without reading seventeen modules. Each rule says **why** in one line, and which
module teaches it. The three working examples (`Examples/TimeLog`, `Examples/InventoryDesk`, `Examples/ClinicSuite`) follow
all of them: when unsure, copy what they do. The table below uses InventoryDesk, the shape most apps should have.

## 1. Where code goes

| The code... | Goes in | Example in InventoryDesk |
|---|---|---|
| decides what is allowed (a business rule) | a **service in Core** | `ProductService.SaveAsync` refuses a duplicate SKU |
| decides what a screen does (fields, commands, messages) | the screen's **ViewModel** in App | `ProductEditorViewModel` |
| decides how something looks | **XAML**, a style, or a converter | `Styles.xaml`, `UtcToLocalTimeConverter` |
| reads or writes the database | a **repository in Data** | `ProductRepository` |
| connects the pieces at startup | **`App.xaml.cs`** only | `BuildHost` |
| shows a message box or file dialog | an interface in App (`IDialogService`) | `DialogService` |

- **Never** put a business rule in a ViewModel, a View, code-behind or a converter. *Why:* rules there cannot be tested
  without a window, and get copied between screens. (Modules 07, 08)
- **Never** reference WPF types (`System.Windows.*`) in a ViewModel. *Why:* the ViewModel stops being testable without a
  window. `ArchitectureTests` checks this. (07)
- **Never** reference the Data project from anything but `App.xaml.cs`. Core references nothing. *Why:* the arrows point
  inward (App → Core ← Data), so storage can change without touching rules or screens. (08)
- Code-behind (`*.xaml.cs`) only calls `InitializeComponent()` and sets `DataContext`. (07)

## 2. MVVM with CommunityToolkit.Mvvm

- ViewModels are `partial` classes deriving from `ObservableObject`; properties use `[ObservableProperty]`, actions use
  `[RelayCommand]`. *Why:* no hand-written `INotifyPropertyChanged` boilerplate to get wrong. (07)
- A command that may not run says so: `[RelayCommand(CanExecute = nameof(CanSave))]`, and the properties it depends on carry
  `[NotifyCanExecuteChangedFor(nameof(SaveCommand))]`. *Why:* the button disables itself; no `if` in the click. (07)
- TextBox bindings that drive validation or `CanExecute` use `UpdateSourceTrigger=PropertyChanged`. (07)
- ViewModels change page through `INavigationService`; they never create Views. A `DataTemplate` maps each ViewModel to
  its View. (07)
- Every control a test or user needs gets `AutomationProperties.AutomationId`. *Why:* UI tests and screen readers find it. (05)

## 3. Rules and errors

- A broken business rule throws `BusinessRuleException` with a message written **for the user**. The ViewModel catches
  exactly that type and shows `ex.Message`. *Why:* one way to report rules; the message is safe to show. (03, 04)
- "Not found" is not an exception: return `null` (`FindAsync`) or `false`. (03)
- Catch only exceptions you expect and can handle (`IOException`, `DbException`, `BusinessRuleException`). Never
  `catch (Exception) { }`. Anything unexpected reaches the global crash handlers, which log it. (10)
- Validate in the service even if the screen also checks. *Why:* the screen's check is for speed; the service's is the
  guarantee. The database's constraints (unique index) are the last safety net. (11)

## 4. Async and the UI thread

- `async Task`, never `async void`, except event handlers. *Why:* exceptions from `async void` cannot be caught. (10)
- Never `.Result`, `.Wait()` or `.GetAwaiter().GetResult()` on the UI thread. *Why:* the window freezes, or deadlocks.
  (The one place InventoryDesk blocks is before any window exists, inside `Task.Run`.) (10)
- Plain `await` in ViewModels: the code after it must run on the UI thread. (10)
- Microsoft.Data.Sqlite's async methods run synchronously: wrap long SQLite work (backups, imports, big reports) in
  `Task.Run`. (10, 11)

## 5. Dependency injection and startup

- Constructor injection only; depend on interfaces declared where they are needed (Core declares `IProductRepository`). (04)
- Lifetimes: stateless services and repositories `Singleton`; ViewModels and windows `Transient`; `ShellViewModel` and
  `NavigationService` `Singleton`; EF Core through `AddDbContextFactory` with one short-lived `DbContext` per operation.
  *Why:* a long-lived `DbContext` grows, goes stale, and is not thread-safe. (04, 11)
- The host is built in `OnStartup`, started with `_host.Start()`, and disposed in `OnExit` (no `async void OnExit`). (04)
- `ValidateOnBuild = true`. Every new screen also gets a line in `CompositionTests`. (04, 05)

## 6. Data, migrations and backups

- Entities are plain classes in Core; mapping lives in `Data/Configurations` (`IEntityTypeConfiguration<T>`). (11)
- Every model change gets a migration: `dotnet ef migrations add <Name> --project src/InventoryDesk.Data --startup-project src/InventoryDesk.App`.
  Never edit a migration that others already have; add a new one. Never `EnsureCreated()` in the app. (12)
- The app backs up the database before applying migrations (`DatabaseUpgrader`). (12, 13)
- Store times as UTC (`DateTime.UtcNow` through `IClock`); convert to local time only on screen. (11)
- Search with `EF.Functions.Like` and escape `%` and `_` from user input. (11)

## 7. Logging, files, settings

- Log through `ILogger<T>` with message templates: `logger.LogInformation("Saved {Sku}", sku)`, never string
  concatenation. Never log passwords or personal data. (10)
- App data, logs and backups live under `%LocalAppData%\<Company>\<App>\` (the examples: `%LocalAppData%\Contoso\InventoryDesk\`),
  never next to the `.exe`. (10)
- Settings that ship go in `appsettings.json`; never a password or connection secret. (10)

## 8. Names and clean code

- Names say what, not how: `IssueAsync(productId, quantity)`, not `DoStock(int a, int b)`. Async methods end in `Async`.
  Private fields are `_camelCase`. (03)
- One reason to change per class; methods short enough to read without scrolling. (03)
- No magic numbers: `ProductService.NameMaxLength`, not `100` in three places. (03)
- XML comments on public interfaces: what it does and what it throws. (14)

## 9. Tests

- Every rule has a test, named as a sentence about behavior: `Issuing_more_than_is_on_hand_is_refused_and_changes_nothing`. (05)
- Arrange, act, assert, with a blank line between. One behavior per test. (05)
- Services: tested with hand-written fakes (`Tests/Fakes`). Repositories: tested against SQLite in memory built with the real
  migrations (`SqliteTestDatabase`). ViewModels: tested with fakes, no window. The app: UI tests with FlaUI. (05)
- A bug fix starts with a test that fails because of the bug. (05)
- Never delete, skip or loosen a test to make the build green. If a test is wrong, say why and change it in the same change
  as the code. (05)

## 10. Build, versions and docs

- Zero warnings: `TreatWarningsAsErrors` is on. Turning a rule down goes in `.editorconfig` **with a comment saying why**. (03)
- Microsoft packages (EF Core, Microsoft.Extensions.\*) stay on the same major version as .NET (10.0.x for .NET 10), and are
  updated together; `dotnet-ef` in `dotnet-tools.json` matches EF Core. *Why:* the next major needs the next .NET (NU1202). (15)
- Every user-visible change gets a line under **Unreleased** in `CHANGELOG.md`. A big decision gets an ADR in `docs/adr`. (14)
- Commits in Conventional Commits style: `feat: …`, `fix: …`, `docs: …`, `test: …`. (02)

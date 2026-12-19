# AGENTS.md: TimeLog

Instructions for any AI assistant changing this app. It is the course's small teaching example: every change must be
worth copying, and it must stay small. Read `README.md` first. When this folder sits inside the course folder,
`../../skills/` has the full guides and `../../skills/reference/csharp-desktop-rules.md` has every rule with its reason.

## Commands (from this folder; needs the .NET 10 SDK)

```
dotnet build                          must end with 0 warnings (warnings are errors here)
dotnet format --verify-no-changes     must report nothing (CI runs it); "dotnet format" fixes what it reports
dotnet test --filter "Category!=UI"   unit, integration and DI tests (seconds)
dotnet test                           also the UI tests: they start the real exe (build first), so do not close their windows
dotnet tool restore                   once, before dotnet ef or dotnet vpk
dotnet ef migrations add <Name> --project TimeLog --output-dir Data/Migrations
```

## Where code goes

- Business rules: `Services/TimeEntryService.cs`, `Services/ProjectService.cs`; a broken rule throws
  `BusinessRuleException("message for the user")`. Time comes from `IClock`, never `DateTime.Now` in a rule.
- Screen behavior: `ViewModels/` (`[ObservableProperty]`, `[RelayCommand]`); no WPF controls, no database.
- Looks: XAML in `Views/`, colors in `Themes/Light.xaml` and `Themes/Dark.xaml` (same keys, always `DynamicResource`),
  styles in `Themes/Styles.xaml`. Code-behind only `InitializeComponent()` (and `DataContext` in `MainWindow`).
- Database: `Data/` (`TimeLogDbContext`, migrations, upgrade, backups). Services use a short-lived context from
  `IDbContextFactory`. There is no repository layer on purpose: this is the small app.
- Wiring: `App.xaml.cs` (`BuildHost`) only.

## Rules

- Every new or changed rule, and every fixed bug, gets a test named for the behavior. Never delete, skip or loosen a test.
- A model change needs a migration (`MigrationTests` fails without one). Never edit an existing migration; never `EnsureCreated()`.
- Times are stored in UTC and shown in local time.
- No `async void` (except event handlers), no `.Result` / `.Wait()` on the UI thread, no `catch (Exception) { }`.
- Microsoft packages stay on 10.0.x, updated together; `dotnet-ef` in `dotnet-tools.json` matches EF Core.
- New controls get `AutomationProperties.AutomationId`; new screens get a `DataTemplate`, a registration and a `CompositionTests` line.
- Tests never touch the real data folder (`%LocalAppData%\Contoso\TimeLog`): use `TestFolder`, or `--data-dir` for the app.
- Update `CHANGELOG.md` under **Unreleased**; update `README.md` if running, testing or using the app changed.
- Done means: 0 warnings, `dotnet format --verify-no-changes` clean, every test passes (UI tests included), and you told the person what changed and why.

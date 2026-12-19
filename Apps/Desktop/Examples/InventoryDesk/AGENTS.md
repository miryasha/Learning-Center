# AGENTS.md: InventoryDesk

Instructions for any AI assistant changing this app. It is a teaching example: every change must be worth copying.
Read `README.md` first. When this repository sits inside the course folder, `../../skills/` has the full guides
(`improve-the-example`, `review-a-change`) and `../../skills/reference/csharp-desktop-rules.md` has every rule with its reason.

## Commands (from this folder; needs the .NET 10 SDK)

```
dotnet build                          must end with 0 warnings (warnings are errors here)
dotnet format --verify-no-changes     must report nothing (CI runs it); "dotnet format" fixes what it reports
dotnet test --filter "Category!=UI"   unit, integration, architecture and DI tests (seconds)
dotnet test                           also the UI tests: they start the real exe (rebuild the App first), so do not close their windows
dotnet tool restore                   once, before dotnet ef
dotnet ef migrations add <Name> --project src/InventoryDesk.Data --startup-project src/InventoryDesk.App
```

## Where code goes

- Business rules: Core services (`ProductService`, `StockService`); broken rule → `throw new BusinessRuleException("message for the user")`.
- Screen behavior: the ViewModel in the feature folder of App (`[ObservableProperty]`, `[RelayCommand]`); no WPF types.
- Looks: XAML, `Resources/Styles.xaml`, converters. Code-behind only `InitializeComponent()`.
- Database: Data (repositories with a short-lived `DbContext` from `IDbContextFactory`, configurations, migrations).
  Reads for a list go through a query interface (`IProductQueries`) that `Select`s a row record; changes go through the service.
- Wiring: `App.xaml.cs` only; it is the only App file that mentions Data.

## Rules

- Every new or changed rule, and every fixed bug, gets a test named for the behavior. Never delete, skip or loosen a test.
- A model change needs a migration (`MigrationTests` fails without one). Never edit an existing migration; never `EnsureCreated()`.
- No `async void` (except event handlers), no `.Result` / `.Wait()` on the UI thread, no `catch (Exception) { }`.
- Every async method in Core and Data takes `CancellationToken ct = default` and passes it on, down to EF Core.
- Microsoft packages stay on 10.0.x, updated together; `dotnet-ef` in `dotnet-tools.json` matches EF Core.
- New controls get `AutomationProperties.AutomationId`; new screens get a `DataTemplate`, a registration and a `CompositionTests` line.
- Tests never touch the real data folder (`%LocalAppData%\Contoso\InventoryDesk`): use `TempFolder`, or `--data-dir` for the app.
- Update `CHANGELOG.md` under **Unreleased**; update `README.md` if running, testing or using the app changed. Update `docs/guide/` if a screen's labels or steps changed.
- Done means: 0 warnings, `dotnet format --verify-no-changes` clean, every test passes (UI tests included), and you told the person what changed and why.

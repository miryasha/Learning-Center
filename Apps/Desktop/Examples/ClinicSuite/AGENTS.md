# AGENTS.md: ClinicSuite

Instructions for any AI assistant changing this app. It is a teaching example: every change must be worth copying.
Read `README.md` first. When this repository sits inside the course folder, `../../skills/` has the full guides
(`improve-the-example`, `review-a-change`) and `../../skills/reference/csharp-desktop-rules.md` has every rule with its reason.

## Commands (from this folder; needs the .NET 10 SDK and SQL Server LocalDB)

```
dotnet build                          must end with 0 warnings (warnings are errors here)
dotnet format --verify-no-changes     must report nothing (CI runs it); "dotnet format" fixes what it reports
dotnet test --filter "Category!=UI"   domain, ViewModel, composition and API tests (the API tests make their own LocalDB database)
dotnet test                           also the UI tests: they start the real API and desktop .exe files, so do not close their windows
dotnet tool restore                   once, before dotnet ef
dotnet ef migrations add <Name> --project src/Server/ClinicSuite.Data --startup-project src/Server/ClinicSuite.Api
dotnet ef database update --project src/Server/ClinicSuite.Data --startup-project src/Server/ClinicSuite.Api
```

## Where code goes

- Business rules: the Domain entity (`Patient`, `Appointment`, `Invoice`), or the feature's Service on the server when
  the rule needs the database. A broken rule → `throw new BusinessRuleException("message for the user")`; the API turns
  it into 409 + ProblemDetails and the desktop shows the message as written.
- HTTP: the feature's Controller only reads the request, calls one service method, and returns a status code.
- SQL and EF Core: the feature's Repository, or a read-only query class (`AppointmentQueries`) that projects into DTOs.
- Request and response shapes: `ClinicSuite.Contracts`, records with XML comments. No logic.
- Calling the server from the desktop: an interface and class in `ClinicSuite.ApiClient`.
- Screen behavior: the ViewModel in the module's feature folder (`[ObservableProperty]`, `[RelayCommand]`); no WPF types,
  no `HttpClient`. Looks: XAML and `Shared.UI/Styles/Theme.xaml`. Code-behind only `InitializeComponent()`.
- Going to another module's screen: `INavigationService.NavigateAsync(Routes.X, id)`. Telling the Shell something:
  `WeakReferenceMessenger.Default.Send(new StatusMessage(...))`.
- Wiring: each module's `Register` method; the Shell's `App.BuildHost`; the API's `Program.cs` and `Add<Feature>Feature()`.

## Rules

- A module never references another module; the desktop never references a server project; Domain and Contracts depend
  on nothing. `ArchitectureTests` enforces all three. Never weaken it: use a route, a message or a contract instead.
- Every new or changed rule, and every fixed bug, gets a test named for the behavior. Never delete, skip or loosen a test.
- A model change needs a migration (`MigrationTests` fails without one). Never edit an existing migration; never `EnsureCreated()`.
- Every async method takes `CancellationToken ct = default` and passes it on, down to EF Core and `HttpClient`.
- Times are stored and sent in UTC (`DateTime` with `Kind = Utc`); only Views show local time.
- Package versions live only in `Directory.Packages.props`. Microsoft packages stay on 10.0.x, updated together;
  `dotnet-ef` in `dotnet-tools.json` matches EF Core.
- No connection string with a password, and no secret, in any file. Development uses LocalDB with Windows sign-in.
- New controls get `AutomationProperties.AutomationId`; new screens get a `DataTemplate` in the module's `*Views.xaml`,
  a registration and a route (`CompositionTests` checks every route).
- Tests never use the developer database or the real data folder: the API tests and UI tests make their own database
  and delete it; the desktop gets `--data-dir`.
- Update `CHANGELOG.md` under **Unreleased**; update `README.md` if running, testing or using the app changed (the
  *What you should see* table is checked by the UI tests: keep both in step).
- Done means: 0 warnings, `dotnet format --verify-no-changes` clean, every test passes (UI tests included), and you told
  the person what changed and why.

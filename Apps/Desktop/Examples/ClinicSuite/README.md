# ClinicSuite

A clinic's front desk: register patients, book appointments without double-booking a doctor or a room, mark visits
completed, invoice them and record payments. It is the **large working example** for the course *Desktop Development in
C#: Best Practices from Scratch*: the third app of module 09, where several teams share one product. It has a **desktop
app made of modules** and an **ASP.NET Core Web API with controllers** in front of **SQL Server**, with tests that
prove it works end to end.

![Two patients booked at 16:00, one visit completed](docs/screenshots/06-calendar.png)

| | |
|---|---|
| **Stack** | C# on .NET 10 (LTS) · WPF + MVVM (CommunityToolkit.Mvvm) · ASP.NET Core Web API (controllers) · Windows sign-in · EF Core + Dapper · SQL Server (LocalDB on your PC) · Serilog · xUnit · NSubstitute · FlaUI |
| **Shape** | Desktop: a Shell hosting three modules (Patients, Scheduling, Billing) that talk to the server only through `ApiClient`. Server: Controller → Service → Repository per feature, over a Domain and a Data project. 16 projects in one solution. |
| **Status** | Builds with zero warnings; `dotnet format` finds nothing; 128 unit and integration tests and 2 end-to-end UI tests pass |

Why a server at all? Because many people work on the same patients at the same time, and a database password must not
sit on every reception PC. The desktop never sees the database: it asks the API, which checks who you are, applies the
rules and is the only thing that talks to SQL Server. Module 09 explains when your app needs this shape and when it does not.

## What you need first

| You need | Why | Check it |
|---|---|---|
| Windows 10 or 11 | WPF and Windows sign-in run on Windows | |
| The **.NET 10 SDK** | builds and runs both the desktop app and the API | `dotnet --list-sdks` shows a `10.0.` line |
| **SQL Server LocalDB** | a small SQL Server for one developer, started on demand; the API keeps its data there | `sqllocaldb versions` lists a version |
| (optional) Visual Studio 2026 (not 2022: it cannot build .NET 10), workloads *.NET desktop development* and *ASP.NET and web development* | an editor with a designer and a debugger; it can start the API and the desktop together | **Help › About** shows the version |
| (optional) Git | to clone this folder and follow modules 02 and 15 | `git --version` |

To install them:

- **.NET 10 SDK:** `winget install Microsoft.DotNet.SDK.10` (or download it from dot.net).
- **LocalDB**, one of these:
  - In the **Visual Studio Installer**: **Modify** → **Individual components** → search `LocalDB` → tick
    **SQL Server Express LocalDB** → **Modify**. (It is often already there with the *ASP.NET and web development* workload.)
  - Without Visual Studio: download **SQL Server Express** from microsoft.com/sql-server/sql-server-downloads, run it,
    choose **Download Media**, then **LocalDB**, and run the `SqlLocalDB.msi` it saves.

Nothing else is installed: the packages come down with the first build, and the `dotnet ef` tool is restored from
`dotnet-tools.json` in this folder. Already have SQL Server Express or another SQL Server? That works too: see
*Use another SQL Server* below.

## Run it

In this folder, once:

```
dotnet tool restore
dotnet ef database update --project src/Server/ClinicSuite.Data --startup-project src/Server/ClinicSuite.Api
```

The second line creates the database `ClinicSuite` in LocalDB (`(localdb)\MSSQLLocalDB`) with the real migrations,
including the three doctors and three rooms the clinic starts with.

Then two terminals, both in this folder:

```
dotnet run --project src/Server/ClinicSuite.Api          # terminal 1: the server, on http://localhost:5080
dotnet run --project src/Desktop/ClinicSuite.Shell       # terminal 2: the desktop app
```

Or in Visual Studio: open `ClinicSuite.slnx`, right-click the solution → **Configure Startup Projects** → **Multiple
startup projects** → set `ClinicSuite.Api` and `ClinicSuite.Shell` to **Start** → **OK**, then press F5.
`ClinicSuite.slnx` is the solution, the file that lists all sixteen projects: `.slnx` is the newer format the .NET 10 SDK
creates, so there is no `.sln` file. Open it with **Visual Studio 2026**: Visual Studio 2022 opens it but cannot build .NET 10 ("The current Visual Studio version does not support targeting .NET 10.0"), so install Visual Studio 2026 Community (free) next to it. File Explorer may show it as just **ClinicSuite**, of type *Microsoft Visual Studio Solution*,
because Windows hides file endings (**View › Show › File name extensions** shows them).

Where everything is:

| What | Where |
|---|---|
| The data | SQL Server database `ClinicSuite` on `(localdb)\MSSQLLocalDB`. Look inside with Visual Studio's **SQL Server Object Explorer** or SQL Server Management Studio. |
| The server's address (for the desktop) | `src/Desktop/ClinicSuite.Shell/appsettings.json`, `Api:BaseUrl`. For one run: `dotnet run --project src/Desktop/ClinicSuite.Shell -- --Api:BaseUrl http://other-pc:5080/` |
| The connection string (for the server) | Development: `src/Server/ClinicSuite.Api/appsettings.Development.json`. On a server: the environment variable `ConnectionStrings__Clinic`, never a file in Git. |
| The desktop's log | `%LocalAppData%\Contoso\ClinicSuite\logs\clinicsuite-YYYYMMDD.log`, the newest 14 kept. The desktop keeps nothing else: the data is on the server. `--data-dir` or `CLINICSUITE_DATA_DIR` choose another folder. |
| The server's log | Its console (terminal 1). A real server sends it to a log service. |

When you change the model later and forget the migration, the API refuses to start and its log says which command to
run. That is on purpose: a server must never run against a database it does not match.

## What you should see

A fifteen-minute tour that touches every feature. It expects an **empty database**: the first time, it is. To start
over later, stop the API and run:

```
dotnet ef database drop --force --project src/Server/ClinicSuite.Data --startup-project src/Server/ClinicSuite.Api
dotnet ef database update --project src/Server/ClinicSuite.Data --startup-project src/Server/ClinicSuite.Api
```

| Do this | You should see |
|---|---|
| 1. Terminal 1: `dotnet run --project src/Server/ClinicSuite.Api`. Then open http://localhost:5080/health in a browser. | Lines ending with `ClinicSuite API 1.0.0 starting in Development` and `Now listening on: http://localhost:5080`. The browser shows `ok`. |
| 2. Terminal 2: `dotnet run --project src/Desktop/ClinicSuite.Shell`. | The title **ClinicSuite 1.0.0**; top right **Signed in as** your Windows user name (no password: Windows already knows who you are); the Patients module with "0 patients"; at the bottom "Connected. Server version 1.0.0." |
| 3. **Register a patient**. First name `Ana`, Last name `Lopez`, Date of birth `12/04/1990`. | **Save** stays greyed out, and under the form: "Type the date of birth as yyyy-MM-dd, for example 1990-04-12." The desktop checks the shape of what you type, as you type. |
| 4. Change the date to `1990-04-12`, Phone `555-0100`, **Save**. | Ana's chart opens: "Patient 1 · born …". At the bottom: "Registered Ana Lopez as patient 1." |
| 5. **Patients**, **Register a patient**, the same name and date again, **Save**. | Red text from the server: "Ana Lopez, born 1990-04-12, is already registered. Search for them instead." The form stays. Press **Cancel**. |
| 6. **Register a patient**: `Ben`, `Okoro`, `1984-11-02`, **Save**. | Ben's chart. |
| 7. **Patients**, type `lop`, **Search**. Select the row, **Open chart**, **Book an appointment**. | "1 patient". The booking screen opens with Ana already chosen: the Patients module opened a Scheduling screen by its route, without referencing that module. |
| 8. Doctor **Dr. Amara Okafor**, Room **Room 1**, Start **16:00**, Reason `Check-up`, **Book**. | Today's calendar: "1 appointment", and at the bottom "Booked Ana Lopez with Dr. Amara Okafor on …". |
| 9. Open Ben's chart the same way (search `okoro`), **Book an appointment**: Dr. Amara Okafor, **Room 2**, 16:00, **Book**. | "Dr. Amara Okafor already has an appointment at that time. Choose another time or another doctor." The server checked inside one database transaction, so two receptionists booking at the same moment cannot both win. |
| 10. Change the doctor to **Dr. Lukas Weber**, **Book**. | "2 appointments". |
| 11. Select Ana's row, **Mark completed**. | Her status is **Completed**; at the bottom "Marked Ana Lopez's appointment as completed." |
| 12. **Billing**. Under *Completed appointments without an invoice*, select Ana's visit. Amount `85`, **Create invoice**. | "Created INV-1001 for Ana Lopez: $85.00." (in your currency). The number comes from a SQL Server sequence, so two people never get the same one; the invoice is due 30 days later. |
| 13. Select **INV-1001**, **Record payment**. Paid with **Cash**, **Record payment**. | "Payment for INV-1001", then "INV-1001 is paid (cash)." and the button greys out: an invoice is paid once. |
| 14. Start a second desktop app (terminal 3, the same command). Open Ana's chart in both. In the first, change the phone and **Save contact**. Then change it in the second and **Save contact**. | The first says "Saved." The second says "Someone else changed this patient after you opened it. Reload the patient, then make your change again." **Reload** shows the first person's number. Nobody's change is lost without them knowing. |
| 15. Close both apps. Stop the API (Ctrl+C in terminal 1). Start the desktop app again. | A red bar: "Cannot reach the ClinicSuite server at http://localhost:5080/. Check that it is running and that you are on the clinic network, then try again." and **Not connected**. |
| 16. Start the API again, then press **Retry**. | Connected, without restarting the desktop app. |
| 17. Open `%LocalAppData%\Contoso\ClinicSuite\logs`. | `clinicsuite-YYYYMMDD.log` with a line "ClinicSuite 1.0.0 starting. Server: http://localhost:5080/" for each start. The second copy from step 14 wrote to `clinicsuite-YYYYMMDD_001.log`, because the first copy had the file open. |

The UI tests do these steps with the same texts, so this table stays true:
`A_receptionist_registers_books_completes_and_bills_a_visit` (steps 2 to 13) and
`When_the_server_is_down_the_app_says_so_and_retry_connects_once_it_is_up` (15 and 16). Step 14 is checked by the API
test `Saving_over_someone_elses_change_is_refused` and by `PatientChartViewModelTests`.

| The server refuses a double booking | A payment recorded |
|---|---|
| ![Double booking refused](docs/screenshots/05-double-booking-refused.png) | ![Payment recorded](docs/screenshots/08-payment-recorded.png) |

### Talk to the API directly

The desktop is one client of the API; you can be another. `curl.exe` comes with Windows. `--negotiate -u :` means
"sign in as me, with Windows". With the API running:

```
curl.exe http://localhost:5080/api/doctors                              → 401: no sign-in, no data
curl.exe --negotiate -u : http://localhost:5080/api/me                  → {"name":"YOURPC\\you","serverVersion":"1.0.0"}
curl.exe --negotiate -u : http://localhost:5080/api/doctors             → the three doctors, as JSON
curl.exe --negotiate -u : "http://localhost:5080/api/patients?query=lop"
```

To send data, put it in a file, for example `cara.json` containing
`{"firstName":"Cara","lastName":"Diaz","dateOfBirth":"1975-06-30","phone":"555-0142"}`, then:

```
curl.exe -i --negotiate -u : -H "Content-Type: application/json" -d @cara.json http://localhost:5080/api/patients
```

You get `201 Created` and a `Location` header with the new patient's address. Send it again: `409` with a
**ProblemDetails** body whose `detail` is the sentence the desktop shows. Send an empty first name: `400` with the field
in `errors`. Every error from this API has that same shape, which is why the desktop can show any of them.
(With `-i` you also see a first `401`: that is the Windows sign-in handshake, not an error.)

## Test it

```
dotnet test --filter "Category!=UI"      # everything except the UI tests: about 10 seconds
dotnet test                              # also the UI tests, which start the real API and the real app (about 20 more seconds)
dotnet format --verify-no-changes        # the code style check CI runs; "dotnet format" fixes what it reports
```

| Tests | What they prove |
|---|---|
| `tests/ClinicSuite.Domain.Tests` | Every business rule on its own, in milliseconds: names and dates of birth, appointment length and UTC times, overlaps, what can be completed or cancelled, invoices (only completed visits, amounts, paid once, overdue). Also `ArchitectureTests`: no module references another; the desktop never references the server's projects; Domain and Contracts depend on nothing; package versions live in one file. |
| `tests/ClinicSuite.Api.Tests` | The real API in memory (`WebApplicationFactory`) on a **new SQL Server database per run**, built by the real migrations and deleted afterwards. Routes, status codes (201, 400, 401, 403, 404, 409), ProblemDetails, the double-booking rule, invoice numbers, a stale `rowversion` refused, the audit trail. Sign-in is swapped for a test scheme, so roles can be tried. `BillingServiceTests` uses a fake clock for "overdue". |
| `tests/ClinicSuite.Modules.Patients.Tests`, `.Scheduling.Tests` | Each screen's ViewModel with **hand-written fakes** of the API and navigation: what is enabled when, what is sent, what is shown when the server says no. A fake clock fixes "today". |
| `tests/ClinicSuite.Modules.Billing.Tests` | The same kind of tests with **NSubstitute**, the other way to fake, so you can compare. |
| `tests/ClinicSuite.Shell.Tests` | The composition root builds and every route opens a screen; the server address and data folder settings; the Shell's start, Retry and status bar. In `Ui/`: the end-to-end tests (`Category=UI`): a fresh database, the real `ClinicSuite.Api.exe`, the real `ClinicSuite.Shell.exe`, driven like a user. |

The API tests and the UI tests need LocalDB. To use another SQL Server for them, set `CLINICSUITE_TEST_SQL`, for example
`Server=.\SQLEXPRESS;Integrated Security=true;TrustServerCertificate=true`. The UI tests also need a signed-in Windows
desktop, so CI skips them. They use UI Automation, not the mouse or keyboard, so you can keep working while they run;
just do not close the windows they open. To see every screen without building anything, set `CLINICSUITE_UI_SCREENSHOTS`
to a folder and run the UI tests: a picture of each step lands there (the ones in `docs/screenshots` were made that way).

## Where things are, and why

```
ClinicSuite/
├── ClinicSuite.slnx                   the solution: 16 projects in folders src/Server, src/Shared, src/Desktop, tests
├── Directory.Build.props              settings for every project: nullable on, warnings are errors, analyzers, version
├── Directory.Packages.props           every package version, once (central package management)
├── .editorconfig  .gitignore  .gitattributes  global.json  dotnet-tools.json
├── .github/
│   ├── CODEOWNERS                     which team reviews which folder
│   ├── pull_request_template.md
│   └── workflows/  desktop-ci.yml  api-ci.yml  release.yml
├── docs/  architecture.md  adr/  runbooks/  screenshots/
├── src/
│   ├── Server/
│   │   ├── ClinicSuite.Domain/        the rules, no dependencies: Patient, Appointment, Invoice, BusinessRuleException
│   │   ├── ClinicSuite.Data/          EF Core for SQL Server: ClinicDbContext, Configurations/, Migrations/
│   │   └── ClinicSuite.Api/           ASP.NET Core Web API
│   │       ├── Program.cs             sign-in, permissions, error format, routing; checks the database at startup
│   │       ├── Common/                current user, audit log, the 409 for broken rules
│   │       └── Features/
│   │           ├── Patients/          PatientsController → PatientsService → PatientsRepository
│   │           ├── Scheduling/        AppointmentsController → AppointmentsService → AppointmentsRepository
│   │           ├── Billing/           InvoicesController → BillingService → BillingRepository (Dapper for the list)
│   │           └── Session/           MeController: who am I
│   ├── Shared/
│   │   └── ClinicSuite.Contracts/     the request and response shapes both sides agree on (DTOs). No logic.
│   └── Desktop/
│       ├── ClinicSuite.Shell/         the .exe: App.xaml.cs hosts the modules; MainWindow has the menu and the page
│       ├── ClinicSuite.Shared.UI/     what modules share: IClinicModule, routes, navigation, dialogs, theme, converters
│       ├── ClinicSuite.ApiClient/     typed HttpClients: PatientsApi, SchedulingApi, BillingApi, SessionApi
│       ├── ClinicSuite.Modules.Patients/     Search/  Register/  Chart/
│       ├── ClinicSuite.Modules.Scheduling/   Calendar/  Booking/
│       └── ClinicSuite.Modules.Billing/      Invoices/  Payments/
└── tests/   Domain.Tests  Api.Tests  Modules.Patients.Tests  Modules.Scheduling.Tests  Modules.Billing.Tests  Shell.Tests
```

Why each boundary is there:

- **Controller → Service → Repository** on the server. The *controller* only speaks HTTP: it reads the request, calls one
  service method and turns the answer into a status code. The *service* is the use case: it checks, calls the domain,
  saves, writes the audit. The *repository* is the only place with SQL or EF Core. So a rule is never hidden in a
  controller, and the HTTP layer can change without touching a rule.
- **Contracts** are shared, **Domain** is not. The desktop and the API agree on `PatientDto`; only the server knows
  `Patient` and its rules. So the database can change shape without breaking every desktop.
- **Modules never reference each other.** Scheduling opens a patient's chart by asking for the route `patients/chart`
  with an id. So the Patients team can rename every class in their module and Scheduling still builds.
  `ArchitectureTests` fails the build if anyone adds such a reference.
- **The desktop never references the server's projects**, again checked by a test. It cannot reach the database even by
  accident.

### Follow one click through the code

What happens when the receptionist presses **Book**:

1. `Modules.Scheduling/Booking/BookingView.xaml`: the button is bound to `BookCommand`.
2. `BookingViewModel.BookAsync`: turns the chosen local day and time into UTC and calls `ISchedulingApi.BookAsync`.
3. `ApiClient/SchedulingApi.cs`: `POST api/appointments` with a `BookAppointmentRequest`, signed in as the Windows user.
4. `Api/Features/Scheduling/AppointmentsController.Book`: `[Authorize(Policy = ClinicStaff)]` already checked the user;
   ASP.NET Core already checked the request's fields (a bad one returns 400 before this line).
5. `AppointmentsService.BookAsync`: the patient, doctor and room exist? Then `Appointment.Book(...)` in the Domain
   checks length, UTC and reason.
6. `AppointmentsRepository.AddIfFreeAsync`: in a **serializable** transaction, loads the doctor's and the room's
   appointments around that time, asks the Domain whether any `Blocks` the new one, and saves only if none does.
7. Back up the chain: `201 Created` with an `AppointmentDto`, or a `BusinessRuleException` that
   `BusinessRuleExceptionHandler` turns into `409` + ProblemDetails.
8. `ApiClientBase` turns a 409 into an `ApiException` whose message is the server's sentence; the ViewModel puts it in
   `Error`, and the red text appears.

### Common changes

| You want to | Change, in this order |
|---|---|
| Add a field to patients (say, email) | `Domain/Patients/Patient.cs` (and its rule) → `Data/Configurations/PatientConfiguration.cs` → `dotnet ef migrations add AddPatientEmail --project src/Server/ClinicSuite.Data --startup-project src/Server/ClinicSuite.Api` → `Contracts` (DTO and request) → `PatientMapping.cs` → the ViewModel and View → a test at each layer you touched |
| Add an endpoint | A method on the feature's service interface and class, then an action on its controller, then a method on the matching `ApiClient` interface and class, then an API test |
| Add a module (say, Pharmacy) | A new WPF class library `ClinicSuite.Modules.Pharmacy` with a class implementing `IClinicModule` and its routes in `Routes.cs`; one line in `App.Modules()`; a `Modules.Pharmacy.Tests` project; a line in `.github/CODEOWNERS` |
| Let only some users do something | A new policy in `Program.cs` and `[Authorize(Policy = ...)]` on the action; an API test with a user outside the group |

## Release

Two things ship, separately: the **API** (with its database migrations) to a server, and the **desktop app** to the
reception PCs. Tag `v1.2.0` and `.github/workflows/release.yml` builds both, runs the tests, and attaches to a GitHub
release: the API folder, a **migration bundle** (`efbundle.exe`, which upgrades the database without the SDK), an
idempotent SQL script for review, and the desktop app. The order on release day, and how to roll back, are in
[`docs/runbooks/release.md`](docs/runbooks/release.md). The database is backed up before every upgrade:
[`docs/runbooks/restore-database.md`](docs/runbooks/restore-database.md).

## Use another SQL Server

LocalDB is for one developer. Any SQL Server works:

- **SQL Server Express** on your PC: in `src/Server/ClinicSuite.Api/appsettings.Development.json` use
  `Server=.\SQLEXPRESS;Database=ClinicSuite;Integrated Security=true;TrustServerCertificate=true`.
- **A real server**: set the environment variable `ConnectionStrings__Clinic` on the API's machine, and `Auth:StaffGroup`
  (for example `Auth__StaffGroup=CONTOSO\ClinicStaff`) to the Windows group whose members may use the app. Outside
  Development the API refuses to start without it.

## Package versions

Every version is in `Directory.Packages.props`; the `.csproj` files name packages without versions. To add one:
`dotnet add src/Server/ClinicSuite.Api package Some.Package --version 10.0.*` writes the version there for you. Always
give `--version 10.0.*` for Microsoft packages: without it you get the newest (11.x), which does not work on .NET 10.

## Learn each part in the course

| Course module | Where it is in this repository |
|---|---|
| [01 Start here](../../Part%201%20-%20Code%20like%20a%20professional/01%20-%20Start%20here%20-%20tools%20and%20your%20first%20app/index.html) | *What you need first* and *Run it* above: the SDK, LocalDB, `dotnet run` for two projects at once |
| [02 Git and GitHub](../../Part%201%20-%20Code%20like%20a%20professional/02%20-%20Git%20and%20GitHub%20-%20track%20every%20change/index.html) | `.gitignore`, `.gitattributes`, `.github/CODEOWNERS` (each team reviews its own folders), `pull_request_template.md`, two CI workflows with path filters |
| [03 Clean code](../../Part%201%20-%20Code%20like%20a%20professional/03%20-%20Clean%20code%20in%20C%23/index.html) | `.editorconfig`, `Directory.Build.props` (warnings are errors), `dotnet format --verify-no-changes` in CI, small controllers and named rules |
| [04 SOLID and DI](../../Part%201%20-%20Code%20like%20a%20professional/04%20-%20SOLID%20and%20dependency%20injection/index.html) | `IClinicModule` (add a module without changing the Shell), `App.BuildHost`, `AddPatientsFeature()` in the API, `TimeProvider` instead of `DateTime.Now`, typed HttpClients |
| [05 Testing](../../Part%201%20-%20Code%20like%20a%20professional/05%20-%20Testing%20your%20code/index.html) | `tests/`: domain tests, hand-written fakes and NSubstitute side by side, `FakeTimeProvider`, `WebApplicationFactory` on real SQL Server, UI tests |
| [06 UI technology](../../Part%202%20-%20Build%20Windows%20desktop%20apps/06%20-%20Pick%20the%20UI%20technology/index.html) | WPF, and why: `docs/adr/0001-modular-desktop-and-a-web-api.md` |
| [07 MVVM](../../Part%202%20-%20Build%20Windows%20desktop%20apps/07%20-%20MVVM%20-%20where%20the%20controller%20lives/index.html) | Every `*ViewModel.cs`; `ObservableValidator` in `PatientRegistrationViewModel`; `StatusMessage` through the messenger; routes and `INavigationAware`; `IsRunning` driving the busy indicator |
| [08 Architecture](../../Part%202%20-%20Build%20Windows%20desktop%20apps/08%20-%20Architecture%20-%20from%20layers%20to%20modules/index.html) | Modules on the desktop, feature folders with Controller → Service → Repository on the server, `Contracts`, `ArchitectureTests`, CQRS-lite (`AppointmentQueries` and the Dapper invoice list read straight into DTOs), [`docs/architecture.md`](docs/architecture.md) |
| [09 Three example apps](../../Part%202%20-%20Build%20Windows%20desktop%20apps/09%20-%20Three%20example%20apps%20-%20structured/index.html) | This is the large app, ClinicSuite |
| [10 Desktop essentials](../../Part%202%20-%20Build%20Windows%20desktop%20apps/10%20-%20Desktop%20essentials/index.html) | `ShellPaths` (`%LocalAppData%\Contoso\ClinicSuite`), `appsettings.json` + command-line override, Serilog file log, crash handlers and regional settings in `App.xaml.cs`, cancellable commands, the "server down" bar with Retry |
| [11 Databases](../../Part%203%20-%20Data,%20docs%20and%20shipping/11%20-%20Choose%20a%20database/index.html) | SQL Server behind an API (many users), `Data/`: EF Core, `rowversion` for "someone else changed it", a sequence for invoice numbers, a serializable transaction against double-booking, UTC everywhere, Dapper where SQL is clearer |
| [12 Migrations](../../Part%203%20-%20Data,%20docs%20and%20shipping/12%20-%20Migrations%20-%20change%20the%20schema%20safely/index.html) | `Data/Migrations`, `DatabaseStartupCheck.cs` (refuse to start on a stale database), `MigrationTests.cs`, the migration bundle in `docs/runbooks/release.md` |
| [13 Backups](../../Part%203%20-%20Data,%20docs%20and%20shipping/13%20-%20Backups%20and%20restore/index.html) | `docs/runbooks/restore-database.md`: full, differential and log backups, restore to a point in time, `DBCC CHECKDB`, a restore drill |
| [14 Documentation](../../Part%203%20-%20Data,%20docs%20and%20shipping/14%20-%20Documentation%20that%20stays%20true/index.html) | This README, `CHANGELOG.md`, `docs/architecture.md`, `docs/adr/`, `docs/runbooks/`, XML comments on every contract |
| [15 Release](../../Part%203%20-%20Data,%20docs%20and%20shipping/15%20-%20Build,%20version%20and%20release/index.html) | `.github/workflows/release.yml`, `<Version>` in `Directory.Build.props`, `dotnet publish`, the migration bundle, `docs/runbooks/release.md` |
| [16 Capstone](../../Part%203%20-%20Data,%20docs%20and%20shipping/16%20-%20Capstone%20-%20build%20it,%20check%20it/index.html) | A bigger version of the capstone's checklist: compare after you build yours |
| [17 Work with an AI assistant](../../Part%204%20-%20AI%20on%20top%20of%20everything/17%20-%20Work%20with%20an%20AI%20assistant/index.html) | `AGENTS.md`: what an AI must know before it changes this app (its rules, commands, and the LocalDB the tests need) |

## When something goes wrong

| You see | Do this |
|---|---|
| `NETSDK1045` or "The current .NET SDK does not support targeting .NET 10.0" | Install the .NET 10 SDK (see *What you need first*). `dotnet --list-sdks` should show a 10.0 line. |
| "A network-related or instance-specific error" mentioning `(localdb)` | LocalDB is not installed, or not started yet. Run `sqllocaldb versions`; if it lists nothing, install LocalDB. Then `sqllocaldb start MSSQLLocalDB` and try again. |
| The API stops at once with "The database is missing 1 migration(s)" | Run `dotnet tool restore`, then the `dotnet ef database update ...` line from *Run it*. |
| `dotnet ef`: "Could not execute because the specified command or file was not found" | Run `dotnet tool restore` in this folder. |
| The desktop shows "Cannot reach the ClinicSuite server" | The API is not running, or `Api:BaseUrl` points somewhere else. Start it (terminal 1), then press **Retry**. |
| "You are not allowed to do this. Ask your administrator..." | The API runs outside Development and your Windows account is not in `Auth:StaffGroup`. On your PC, run it with `dotnet run` (Development). |
| "Failed to bind to address http://localhost:5080: address already in use" | An earlier API is still running: close it, or end `ClinicSuite.Api.exe` in Task Manager. |
| `NU1202: Package ... 11.0.x is not compatible with net10.0` | A package was added without a version. Use `--version 10.0.*`. |
| CI fails at *Check formatting* | Run `dotnet format` in this folder and commit what it changed. |
| A UI test fails | The failure message names a screenshot and the API's log, in a folder under `%TEMP%\ClinicSuite.UiTests` that is kept when a test fails. |

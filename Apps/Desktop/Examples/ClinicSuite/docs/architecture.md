# ClinicSuite architecture

One page for a new developer: the pieces, who may talk to whom, and where a request goes. The decisions behind it are
in [`adr/`](adr/); how to ship and recover it is in [`runbooks/`](runbooks/).

## The pieces

```mermaid
flowchart LR
    subgraph PC["Reception PC (one per desk)"]
        Shell["ClinicSuite.Shell<br/>menu, page, status"]
        P["Modules.Patients"]
        S["Modules.Scheduling"]
        B["Modules.Billing"]
        UI["Shared.UI<br/>IClinicModule, routes"]
        AC["ApiClient<br/>typed HttpClients"]
        Shell --> P & S & B
        P & S & B --> UI
        P & S & B --> AC
    end
    subgraph Server["Clinic server"]
        API["ClinicSuite.Api<br/>Controllers → Services → Repositories"]
        DOM["Domain<br/>the rules"]
        DATA["Data<br/>EF Core, migrations"]
        API --> DOM
        API --> DATA
        DATA --> DOM
    end
    DB[("SQL Server<br/>ClinicSuite")]
    C["Contracts<br/>DTOs both sides agree on"]
    AC -- "HTTPS + Windows sign-in" --> API
    DATA --> DB
    AC -.-> C
    API -.-> C
```

Arrows are project references (solid) or the network (labelled). What has **no** arrow matters as much:

| Never | Why | Checked by |
|---|---|---|
| A module → another module | Teams change their module without breaking another's. They meet through routes and messages. | `ArchitectureTests.A_module_never_references_another_module` |
| Desktop → Api, Domain or Data | The desktop cannot reach the database, even by mistake, and the server can change its insides freely. | `ArchitectureTests.The_desktop_never_references_the_server_side` |
| Server → any desktop project | The server does not know WPF exists. | `ArchitectureTests.The_server_never_references_the_desktop` |
| Domain or Contracts → anything | The rules and the shared shapes stay small and stable. | `ArchitectureTests.Domain_and_contracts_depend_on_nothing` |

## A request, end to end

Booking an appointment, the most important write in the app:

```mermaid
sequenceDiagram
    actor R as Receptionist
    participant VM as BookingViewModel
    participant AC as SchedulingApi (ApiClient)
    participant C as AppointmentsController
    participant SV as AppointmentsService
    participant D as Appointment (Domain)
    participant RP as AppointmentsRepository
    participant DB as SQL Server
    R->>VM: Book
    VM->>AC: BookAsync(request with UTC start)
    AC->>C: POST /api/appointments (Windows sign-in)
    Note over C: [Authorize(ClinicStaff)] and field checks (400) happen first
    C->>SV: BookAsync(request)
    SV->>D: Appointment.Book(...) checks length, UTC, reason
    SV->>RP: AddIfFreeAsync(appointment)
    RP->>DB: serializable transaction: read neighbours, insert if free
    alt doctor and room free
        RP-->>SV: Booked
        SV-->>C: AppointmentDto
        C-->>AC: 201 Created
        AC-->>VM: AppointmentDto
        VM-->>R: calendar for that day + status line
    else someone is busy
        SV-->>C: BusinessRuleException("Dr. ... already has an appointment ...")
        C-->>AC: 409 + ProblemDetails
        AC-->>VM: ApiException(message)
        VM-->>R: red text with the server's sentence
    end
```

## Where each concern lives

| Concern | Desktop | Server |
|---|---|---|
| Who the user is | Windows: `ApiClient` sends the signed-in user's identity (`CredentialCache.DefaultCredentials`) | `Program.cs`: Negotiate sign-in; policy `ClinicStaff` = signed in + member of `Auth:StaffGroup` |
| Is this field filled in and shaped right? | `ObservableValidator` attributes, for fast feedback | `[Required]`, `[StringLength]`, `[Range]` on the Contracts records: 400 before the controller runs |
| Is this allowed by the clinic's rules? | Never decided here; only shown | Domain entities and Services: 409 with the reason |
| Two people at once | Shows the server's message | `rowversion` on patients (stale saves refused), a serializable transaction for bookings, a sequence and a unique index for invoice numbers |
| Errors | `ApiException` with a message for the user; the Shell's red bar when the server is unreachable | `ProblemDetails` for every error; `BusinessRuleExceptionHandler` maps rule breaks to 409 |
| Logs | `%LocalAppData%\Contoso\ClinicSuite\logs` (Serilog, daily file) | Console (Serilog); the host collects it |
| Time | `TimeProvider` for "today"; converts local ↔ UTC at the edges | `TimeProvider`; UTC in the database (`UtcDateTimeConverter`) |
| Reads for lists | ViewModels show DTOs as they come | `AppointmentQueries` (EF Core projection) and the invoice list (Dapper), straight into DTOs: CQRS-lite |

# 1. A modular WPF desktop in front of an ASP.NET Core Web API

- **Status:** Accepted
- **Date:** 2026-12-18

## Context

Several receptionists, doctors and billing staff work on the same patients at the same time, on Windows PCs in one
clinic. Three teams build the product: Patients, Scheduling, Billing. Patient data is sensitive: we must know who saw
what, and a database password must not be copied onto every PC. The staff want a fast desktop app with keyboard
shortcuts, not a web page.

## Decision

- **Desktop:** WPF with MVVM (CommunityToolkit.Mvvm), as one Shell hosting **modules**. Each module is a class library
  owned by one team, implementing `IClinicModule`. Modules never reference each other: they open each other's screens by
  route (`patients/chart` + an id) and announce events with messages.
- **Server:** an **ASP.NET Core Web API with controllers**, one feature folder per module (Controller → Service →
  Repository), over a Domain project (the rules) and a Data project (EF Core). It is the only thing that talks to the
  database.
- **Between them:** a Contracts project of request and response records, referenced by both sides, and an ApiClient
  project of typed HttpClients on the desktop.

## Consequences

- The database is reachable only from the server, so its password stays there; every rule and every audit entry is
  applied in one place, whichever client calls.
- Two things to deploy instead of one, and the desktop cannot work while the server is down (the Shell says so and
  offers **Retry**). A clinic with one PC and no sharing would not need this: see TimeLog and InventoryDesk.
- Teams change their module without coordinating, as long as routes and contracts stay compatible. `ArchitectureTests`
  keeps the boundaries.
- Changing a contract means changing the desktop and the API together, and thinking about desktops not yet updated.

# 3. SQL Server with EF Core, Dapper where SQL is clearer

- **Status:** Accepted
- **Date:** 2026-12-18

## Context

Many people write at the same time: two receptionists can try to book the same doctor in the same minute, and two can
edit the same patient. Invoice numbers must never repeat. The clinic's IT already backs up SQL Server databases. Each
developer needs a database on their own PC without installing a full server.

## Decision

- **SQL Server**, through **EF Core** with migrations. Developers use **LocalDB** (`(localdb)\MSSQLLocalDB`, Windows
  sign-in, so no password in `appsettings.Development.json`); servers use SQL Server, with the connection string in the
  environment variable `ConnectionStrings__Clinic`.
- Concurrency, in the database, where it cannot be bypassed:
  - patients have a `rowversion`; a save with an old version is refused with a message to reload;
  - a booking checks and inserts inside one **serializable** transaction;
  - invoice numbers come from a **sequence**, with a unique index as a second guard.
- Times are stored in **UTC**; a value converter marks them as UTC when read.
- Reads for lists project straight into DTOs (CQRS-lite). The invoice list, a join with a filter, is written in SQL with
  **Dapper** inside `BillingRepository`, to show where plain SQL is the clearer tool.
- Central package management (`Directory.Packages.props`) keeps every project on the same EF Core version.

## Consequences

- Real concurrency rules, tested against real SQL Server: the API tests create a new database per run with the real
  migrations and delete it afterwards. They need LocalDB locally and a SQL Server container in CI.
- Migrations are SQL Server–specific. Releases ship a migration bundle and an idempotent script
  (`docs/runbooks/release.md`); the API refuses to start against a database that is behind.
- Backups and restores are the SQL Server way: full, differential and log backups
  (`docs/runbooks/restore-database.md`).
- Dapper SQL is not checked by the compiler: `BillingEndpointTests` covers it.

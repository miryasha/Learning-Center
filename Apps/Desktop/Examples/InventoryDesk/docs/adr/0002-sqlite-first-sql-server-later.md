# 2. SQLite first, SQL Server when data is shared

- **Status:** Accepted
- **Date:** 2026-12-18

## Context

Today each user keeps their own stock list on their own PC; no data is shared. Installing and running a database server
for one user would be cost and work with no benefit. We use EF Core, so the provider can change later.

## Decision

We store data in **SQLite** through **EF Core**, one file per user under `%LocalAppData%\Contoso\InventoryDesk\inventory.db` (1.0.0 used
`%LocalAppData%\InventoryDesk\`; the CHANGELOG says how to move the files).
Schema changes are **EF Core migrations**. Before applying migrations at startup, the app makes a backup with SQLite's
online backup. Repositories create one short-lived `DbContext` per call from `IDbContextFactory`.

## Consequences

- Nothing to install; backups are file copies the user can see.
- Microsoft.Data.Sqlite's async methods run synchronously, so long work (backups, imports) goes in `Task.Run`.
- Search uses `LIKE`, which ignores case for A to Z in SQLite. On SQL Server, case depends on the column's collation.
- The day several people need the same data, we move to **SQL Server** (directly on the LAN, or behind an ASP.NET Core Web
  API). Migrations are provider-specific, so that move starts a new migration history. That will be ADR 0004.

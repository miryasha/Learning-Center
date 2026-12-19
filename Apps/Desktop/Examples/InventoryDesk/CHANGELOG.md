# Changelog

All notable changes to InventoryDesk. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the
version numbers follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added

- Import products from a CSV file (**Import CSV...** on the product list): a progress bar, a working **Cancel**, and every
  row that was not imported listed with its line number and the reason. Each row is checked by the same rules as the
  editor. A sample file is in `docs/guide/sample-products.csv`.
- Restore from inside the app (**Restore from backup...** in the header): pick a copy, confirm, done. The current data is
  backed up first ("Before a restore"), a damaged or foreign file is refused before anything changes, and a backup from
  an older version is upgraded as it is restored.
- A daily backup at start-up when the newest copy is more than a day old. Backup file names now say why they were made:
  `inventory-YYYYMMDD-HHMMSS-daily.db`, `-manual`, `-before-migration`, `-before-restore`.
- Search as you type: the list waits for a short pause in the typing and runs one search, canceling the one before.
- The **Low stock only** filter is remembered between starts, in `usersettings.json` in the data folder.
- Only one copy of the app runs per data folder; a second one says "InventoryDesk is already open." and closes.
- A user guide in `docs/guide/`: one page per task.
- CI checks formatting (`dotnet format --verify-no-changes`); a release workflow builds, zips and publishes a GitHub
  release when a `v*` tag is pushed.

### Changed

- The data folder is now `%LocalAppData%\Contoso\InventoryDesk\` (company, then product). **Moving from 1.0.0:** close the
  app and move the files from `%LocalAppData%\InventoryDesk\` into the new folder.
- How many backups and log files to keep is read from `appsettings.json` through `IOptions<InventoryOptions>`.
- The product list reads through its own query (`IProductQueries`), which selects only the columns it shows.
- Every Core and Data method takes a `CancellationToken` and passes it on to EF Core.
- Company and copyright in the file properties are now Contoso.

### Fixed

- `.gitignore` hid every `Backups/` source folder (the pattern `Backup*/` was meant for Visual Studio upgrade folders at
  the root only), so a fresh clone could not build. It is now `/Backup*/`.
- C# files now have the line endings `.editorconfig` asks for (CRLF, kept by a new `.gitattributes`), and the few style
  and naming issues `dotnet format` reported are fixed.
- A backup or restore could fail with "database is locked" when it started in the moment SQLite held the file (for
  example while another connection closed). It now waits up to 5 seconds for the file.

## [1.0.0] - 2026-12-18

### Added

- Products: list with search by name or SKU, a *Low stock only* filter and low-stock rows tinted; an editor with fast
  feedback (Save is off while the name is blank) and the rules' messages shown on screen.
- Product rules: name required (up to 100 characters); SKU required, unique, stored trimmed and in upper case;
  quantity and reorder level never negative.
- Stock: receive and issue for a product, with an optional note and the history, newest first. Issuing more than is on
  hand is refused. Quantity changes only through stock movements.
- Database: SQLite through EF Core, two migrations (`InitialCreate`, `AddStockMovements`). At startup the database is
  backed up before any pending migration is applied.
- Backups: **Back up now** in the header; the newest 10 copies are kept.
- Logging to a daily file (newest 14 kept), the app version at startup, and handlers so no error closes the app silently.
- Tests: rules, ViewModels, real SQL against SQLite in memory, architecture rules, the DI container, and two end-to-end
  UI tests of the real app.

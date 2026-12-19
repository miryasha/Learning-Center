# Changelog

All notable changes to TimeLog. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the
version numbers follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Fixed

- A project you pick while the timer or projects page is still loading stays picked. Before, on a busy PC, the load
  could clear your choice a moment later, and **Start** and **Add entry** went grey again.

## [1.0.0] - 2026-12-18

### Added

- A timer: pick a project, **Start**, **Stop**. Only one timer runs at a time, and it keeps running if you close the app.
- **Add time you forgot**: a day, a start and an end. Entries never overlap; times round to the nearest 5 minutes
  (`RoundToMinutes` in `appsettings.json`); an entry cannot end in the future.
- Projects with a name and a color: add, rename, archive and restore. Names are unique whatever the capitals. An
  archived project leaves the timer's list; its time stays in the reports.
- A weekly report: time per project, Monday to Sunday, in your time zone, with the week's total. Export it as CSV or JSON.
- **File › Back up my data...**: a full copy of the database (SQLite `VACUUM INTO`) where you choose.
- A light and a dark theme, remembered with the last project in `usersettings.json`.
- **Help › Open log folder**, **Help › Check for updates** and **Install update and restart** (Velopack).
- The data folder `%LocalAppData%\Contoso\TimeLog\`, or another one with `--data-dir` or `TIMELOG_DATA_DIR`. Only one
  copy of the app runs per data folder.
- The database is upgraded at start, after a backup copy in `backups\`, and runs in WAL mode.
- `build\release.ps1` makes the installer with `vpk pack`; CI checks formatting, builds and runs the tests.

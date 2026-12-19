# Changelog

Every change people would notice, newest first. The format is [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and versions follow [Semantic Versioning](https://semver.org/). The release workflow copies a version's section into its
GitHub release, so write for the clinic's staff and its IT person, not for the compiler.

## [Unreleased]

## [1.0.0] - 2026-12-18

### Added

- Patients: search by name, register (with a check that the same person is not registered twice), a chart with the
  appointment history, and contact changes that cannot silently overwrite someone else's.
- Scheduling: a day calendar for the whole clinic; booking that refuses a doctor or a room already in use at that time;
  marking visits completed; cancelling with a confirmation.
- Billing: invoices for completed visits, numbered by the database (INV-1001, INV-1002, ...), due in 30 days, flagged when
  overdue; recording a payment by card, cash or insurance, once.
- Windows sign-in: no passwords. On a server, only members of the staff group (`Auth:StaffGroup`) may use the app.
- An audit trail of who viewed, registered or changed which patient.
- A red bar with **Retry** when the server cannot be reached, instead of an error box.
- The API refuses to start against a database that is missing migrations, and says which command fixes it.
- Releases ship the API, the desktop app, a migration bundle (`efbundle.exe`) and the same migrations as a SQL script.

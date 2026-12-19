# Runbook: release a new version of ClinicSuite

For whoever ships a version: a developer with the clinic's IT person. Course module 15 explains the reasons; this page
is the order of the steps. A release has two parts that ship separately: the **API** (and its database changes) on the
server, then the **desktop app** on the reception PCs.

## 1. Make the release (developer)

1. In `CHANGELOG.md`, rename **Unreleased** to the new version with today's date, for example `## [1.1.0] - 2027-02-03`,
   and write what staff will notice.
2. In `Directory.Build.props`, set `<Version>1.1.0</Version>`. Both programs show it: the desktop's title bar, `/api/me`,
   and both logs.
3. Commit, then `git tag v1.1.0` and `git push origin v1.1.0`.
4. `.github/workflows/release.yml` tests everything again (the API against a real SQL Server), and creates a GitHub
   release with:

   | File | What it is |
   |---|---|
   | `ClinicSuite-Api-v1.1.0-win-x64.zip` | the API, for the server |
   | `efbundle.exe` | applies the new migrations to a database; needs nothing installed |
   | `migrate.sql` | the same migrations as an idempotent SQL script, for the DBA to read before release day |
   | `ClinicSuite-Desktop-v1.1.0-win-x64.zip` | the desktop app, with its own .NET runtime |

   If the version, the tag and the CHANGELOG do not agree, the workflow stops and says which to fix.

## 2. Before release day (developer and IT)

- The DBA reads `migrate.sql`. Anything that drops or renames a column, or rewrites a big table, gets a plan: run it
  out of hours, or split it over two releases (add the new column now, remove the old one next time).
- Check the release can run with **old desktops** still connected for a while: new endpoints and new optional fields
  are fine; a removed field or endpoint breaks every desktop not yet updated. If it breaks them, say so in the
  release notes and update every desktop the same day.

## 3. Release day: the server (IT)

1. Tell staff: the app is unavailable for about 10 minutes from a set time.
2. Back up the database, outside the normal schedule:
   ```sql
   BACKUP DATABASE ClinicSuite TO DISK = N'\\backup01\sql\ClinicSuite_before_v1.1.0.bak' WITH COPY_ONLY, CHECKSUM, INIT;
   RESTORE VERIFYONLY FROM DISK = N'\\backup01\sql\ClinicSuite_before_v1.1.0.bak' WITH CHECKSUM;
   ```
3. Stop the API. (IIS: put an `app_offline.htm` file in the API folder; the site answers "unavailable" until it is removed.)
4. Upgrade the database, as an account allowed to change the schema:
   ```
   efbundle.exe --connection "Server=sql01;Database=ClinicSuite;Integrated Security=true;TrustServerCertificate=true"
   ```
   It prints each migration it applies, then `Done.` Run it again: `No migrations were applied. The database is already
   up to date.` If it fails, stop here and roll back (below).
5. Replace the API's files with the new zip's contents. Keep the server's settings: they are environment variables, not
   files in the zip (`ConnectionStrings__Clinic`, `Auth__StaffGroup`; in IIS, under the site's *Configuration Editor* →
   `system.webServer/aspNetCore` → `environmentVariables`).
6. Start the API (remove `app_offline.htm`). Its log says `ClinicSuite API 1.1.0 starting in Production`;
   `https://<server>/health` says `ok`.

If the API refuses to start with "The database is missing ... migration(s)", step 4 did not run against this database.

## 4. Release day: the desktops (IT)

1. Unzip `ClinicSuite-Desktop-v1.1.0-win-x64.zip` to the shared install location, or push it with your software
   deployment tool. Keep each PC's `appsettings.json` (`Api:BaseUrl`, for example `https://clinic-server/`).
2. On one PC: start ClinicSuite. The title says **ClinicSuite 1.1.0** and the top right **Signed in as** that person.
   Search a patient, open today's calendar.
3. Tell staff they can work again.

## Roll back

| What went wrong | Do this |
|---|---|
| The migration (step 3.4) failed | Do not guess how far it got. Restore `ClinicSuite_before_v1.1.0.bak` over `ClinicSuite` (`WITH REPLACE`), put the old API back, start it, and give the error to the developers. |
| The new API misbehaves, and the database changes were only additions (new tables, or new columns that allow nulls or have a default) | Put the previous release's API files back and start them. The old API ignores what it does not know. |
| The new API misbehaves, and the migration removed or changed something the old API needs | Restore `ClinicSuite_before_v1.1.0.bak` and put the old API back. Work entered since the upgrade is lost: tell the staff what to re-enter. This is why removals wait for a later release. |
| One desktop misbehaves | Put the previous desktop zip back on that PC. |

Write down what happened in the release's GitHub page, and add a test for whatever broke.

## Where the API runs

The zip is a normal ASP.NET Core app (it includes `web.config` for IIS). On a Windows server: install the
**ASP.NET Core Hosting Bundle** for .NET 10, create an IIS site on the folder with an HTTPS binding, and in the site's
**Authentication** turn on **Windows Authentication** (leave Anonymous on, for `/health`); the API's Windows sign-in
then uses IIS's. Set the two environment variables above. If your IT runs ASP.NET Core apps another way, use that.

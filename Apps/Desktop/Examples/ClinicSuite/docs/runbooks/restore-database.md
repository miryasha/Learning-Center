# Runbook: back up and restore the ClinicSuite database

For the clinic's IT person. The method and the reasons are in course module 13; this page is the clinic's own plan,
with ClinicSuite's names filled in. Keep it next to the server's other runbooks, and follow it as written.

## What was agreed

| | |
|---|---|
| **RPO** (data we may lose) | 15 minutes, agreed with the practice manager |
| **RTO** (time we may be down) | 2 hours |
| **Database** | `ClinicSuite` on the clinic's SQL Server, **FULL** recovery model |
| **Where backups go** | `\\backup01\sql\` (another machine), copied every hour to immutable off-site storage |

The developer database in LocalDB uses the SIMPLE model and has no backups: it can be rebuilt with
`dotnet ef database update`. Only the server's database holds real patients.

## Once, when the server is set up

```sql
ALTER DATABASE ClinicSuite SET RECOVERY FULL;   -- log backups, and restores to a point in time, need FULL
```

## The schedule (SQL Server Agent jobs; each alerts someone when it fails)

```sql
-- Weekly full, Sunday 01:00
BACKUP DATABASE ClinicSuite
  TO DISK = N'\\backup01\sql\ClinicSuite_full_20261213.bak'
  WITH CHECKSUM, COMPRESSION, INIT;

-- Nightly differential, Monday to Saturday 01:00
BACKUP DATABASE ClinicSuite
  TO DISK = N'\\backup01\sql\ClinicSuite_diff_20261216.bak'
  WITH DIFFERENTIAL, CHECKSUM, COMPRESSION, INIT;

-- Transaction log, every 15 minutes
BACKUP LOG ClinicSuite
  TO DISK = N'\\backup01\sql\ClinicSuite_log_20261216_1415.trn'
  WITH CHECKSUM, COMPRESSION, INIT;
```

The jobs put the date and time in each file name. SQL Server Express has no Agent and no compression: leave out
`COMPRESSION` and run the same statements with `sqlcmd` from Windows Task Scheduler.

## Before every release

The release runbook (`release.md`) takes one extra full backup that does not disturb the schedule:

```sql
BACKUP DATABASE ClinicSuite
  TO DISK = N'\\backup01\sql\ClinicSuite_before_v1.1.0.bak'
  WITH COPY_ONLY, CHECKSUM, INIT;
RESTORE VERIFYONLY FROM DISK = N'\\backup01\sql\ClinicSuite_before_v1.1.0.bak' WITH CHECKSUM;
```

## Restore: someone deleted or changed the wrong rows

Do **not** restore over the live database: everyone's work since the mistake is in it. Restore a copy under another
name, stopped just before the mistake, then copy the right rows back.

1. Stop nobody: the clinic keeps working.
2. Find the files' logical names (once per backup set):
   ```sql
   RESTORE FILELISTONLY FROM DISK = N'\\backup01\sql\ClinicSuite_full_20261213.bak';
   -- ClinicSuite (data) and ClinicSuite_log (log)
   ```
3. Restore the full, the latest differential, then each log backup after it, in order, stopping one second before the
   mistake. The audit trail (`dbo.AuditEntries`: who, what, when, in UTC) tells you when it happened.
   ```sql
   RESTORE DATABASE ClinicSuite_Copy
     FROM DISK = N'\\backup01\sql\ClinicSuite_full_20261213.bak'
     WITH MOVE N'ClinicSuite'     TO N'D:\Data\ClinicSuite_Copy.mdf',
          MOVE N'ClinicSuite_log' TO N'D:\Data\ClinicSuite_Copy_log.ldf',
          NORECOVERY;
   RESTORE DATABASE ClinicSuite_Copy
     FROM DISK = N'\\backup01\sql\ClinicSuite_diff_20261216.bak' WITH NORECOVERY;
   -- every log backup after the differential, in order ...
   RESTORE LOG ClinicSuite_Copy
     FROM DISK = N'\\backup01\sql\ClinicSuite_log_20261216_1000.trn' WITH NORECOVERY;
   RESTORE LOG ClinicSuite_Copy
     FROM DISK = N'\\backup01\sql\ClinicSuite_log_20261216_1015.trn'
     WITH STOPAT = '2026-12-16T10:04:59', RECOVERY;   -- STOPAT is the server's local time
   ```
4. Compare, then copy back only what is missing, with an `INSERT … SELECT` or `UPDATE … FROM` against
   `ClinicSuite_Copy`. Have a second person check the rows. Patients carry a `rowversion`: copy the data columns, never
   `RowVersion` itself.
5. `DROP DATABASE ClinicSuite_Copy;` and write down what happened and how long it took.

## Restore: the server or its disk is gone

1. Tell the staff the app is down. Their desktops show the red "Cannot reach the ClinicSuite server" bar; nothing is
   lost on their side, because the desktop keeps no data.
2. If the server still runs but the data disk died, first back up the tail of the log so nothing since the last log
   backup is lost: `BACKUP LOG ClinicSuite TO DISK = N'\\backup01\sql\ClinicSuite_tail.trn' WITH NO_TRUNCATE;`
3. On the repaired or new server: restore the full, the latest differential and every log backup (the tail last), as
   above but under the real name `ClinicSuite`, the last one `WITH RECOVERY` and no `STOPAT`.
4. Install the API of the **same version** as before (the release's zip), point it at the database, start it. It checks
   the database's migrations at startup and refuses to run against a mismatch.
5. Check `https://<server>/health` says `ok`, then sign in from one desktop, search a patient and open today's calendar.
   Then tell the staff to press **Retry**.

## Test a restore every month

1. Restore last night's backups to a **test** server, never over production, exactly as above, as `ClinicSuite_RestoreTest`.
2. Check it is healthy and recent:
   ```sql
   DBCC CHECKDB (ClinicSuite_RestoreTest) WITH NO_INFOMSGS;   -- no output means no corruption found
   SELECT (SELECT COUNT(*) FROM ClinicSuite_RestoreTest.dbo.Patients)     AS Patients,
          (SELECT MAX(AtUtc) FROM ClinicSuite_RestoreTest.dbo.AuditEntries) AS LatestChange,   -- close to the backup time
          (SELECT TOP 1 MigrationId FROM ClinicSuite_RestoreTest.dbo.__EFMigrationsHistory
           ORDER BY MigrationId DESC)                                     AS LatestMigration;  -- matches the release
   ```
3. Drop the test copy. Write down how long the restore took: that is the real RTO. If it is longer than 2 hours,
   change the plan.

These commands were tried on SQL Server LocalDB with ClinicSuite's real schema (a full backup with `CHECKSUM`,
`VERIFYONLY`, `FILELISTONLY`, a restore with `MOVE`, `CHECKDB` and the query above). Log backups and `STOPAT` need the
FULL model on a real server; practise them in the monthly test.

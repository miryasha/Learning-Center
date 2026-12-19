# 2. Windows sign-in, and a Windows group for permission

- **Status:** Accepted
- **Date:** 2026-12-18

## Context

Every member of staff already signs in to a Windows domain account on a clinic PC. We need to know who each request
comes from (for the audit trail and permissions) without making people type another password, and without the desktop
storing any token or password.

## Decision

- The API uses **Windows authentication (Negotiate)**. The desktop's HttpClients send the signed-in user's identity
  (`CredentialCache.DefaultCredentials`); nobody types anything.
- One authorization policy, `ClinicStaff`: signed in, and a member of the Windows group named in `Auth:StaffGroup`
  (for example `CONTOSO\ClinicStaff`). Every controller requires it; only `/health` is open.
- Outside Development, the API refuses to start if `Auth:StaffGroup` is empty, so a forgotten setting cannot open the
  data to every domain user.
- In Development the group is not required, so a developer's own account works on their PC.

## Consequences

- No passwords or tokens in the app, its settings or its logs. Leaving the clinic means disabling one Windows account.
- It works on the clinic's network and domain only. Staff working from home would need a VPN, or a different sign-in
  (Microsoft Entra ID with tokens); that would be a new ADR.
- Tests cannot use Negotiate in memory, so `ClinicApiFactory` swaps it for a test scheme that reads the user and group
  from headers: the same policy is tested, including the 401 and 403 answers.
- On a server the API must run over HTTPS (it redirects and sends HSTS outside Development).

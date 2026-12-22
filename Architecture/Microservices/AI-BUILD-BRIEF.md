# DeskOps: build brief for an AI coding assistant

> **For the human.** Put this file at the root of a new, empty Git repository and start your assistant there (Claude
> Code, GitHub Copilot in agent mode, or another agent). Paste the prompt from section 9. The assistant builds one phase at
> a time and stops for you to check its proof. Fill in the two choices at the top of section 2 (the languages) and change
> anything else in section 2 *before* you start; the rest follows from it.
> The course *Microservices on Your Own Servers* (Learning Center, `Architecture/Microservices/`) explains every choice
> below; module numbers in brackets point at it, for example [07].

> **For the assistant.** This is your specification. Read all of it before writing anything. Where it is silent, choose
> the simplest option that keeps every rule in section 0, and say what you chose in your phase report.

---

## 0. Rules for the assistant

1. **One phase at a time.** Build only the phase you were asked for. At its end, run every check listed for it, show the
   real output, and stop. Never start the next phase until the human says so.
2. **Proof, not claims.** A check passed only if its output is shown. If a check fails, say so, show the output, and fix
   the cause. Never delete, skip or weaken a test or a check to make it pass.
3. **Ask first** before: adding a package or tool not named in this brief; changing anything in section 2; anything with a
   commercial or unclear license; deleting files; touching anything outside this repository; `git push`.
4. **Always runnable.** After every commit, `docker compose up` still starts the whole system and `make build` has zero
   warnings (warnings are treated as errors) with the linter clean.
5. **No cloud provider services.** Everything must run on the human's own machines: a laptop for development, their own
   virtual machines for production.
6. **No secrets in Git.** Only `deploy/compose/.env.example` with placeholders is committed; `.env` is ignored.
7. **Small commits** in Conventional Commits style (`feat(devices): …`, `fix(jobs): …`, `docs: …`), one concern each.
8. **Keep the docs true.** Each service has a `SERVICE.md` (its canvas [01]); `README.md` says how to run everything.
   Update both in the same commit as the change they describe.
9. In phase 0, copy these rules into `AGENTS.md` at the repository root (and a `CLAUDE.md` containing `@AGENTS.md`).

---

## 1. What we are building

**DeskOps** installs, configures and watches a company's desktop software on about **2,000 Windows PCs** (offices and home
workers) from **one web control panel**, running entirely on the company's own servers. [01]

| Part | Runs on | What it does |
|---|---|---|
| **DeskOps Agent** | every PC, as a Windows service (LocalSystem) | Keeps one outbound connection to the server; runs allow-listed jobs; applies policies; reports inventory and health [09] [10] |
| **DeskOps Tray** | every PC, in each signed-in user's session | Shows status and notifications; lets the user sign in for self-service; talks to the agent only through a named pipe [10] |
| **DeskOps Console** | the IT team's browser | The control panel: devices, jobs, software, policies, live status [09] |
| **Services** | the company's VMs, in containers | `devices`, `jobs`, `agent-gateway`, `console-bff` (phases 0–2); `software`, `policies` (phase 3); `telemetry`, `notifications`, `audit` (phase 4) [03] |
| **Platform** | the company's VMs, in containers | Traefik, Keycloak, PostgreSQL, RabbitMQ, Valkey, OpenTelemetry Collector, Prometheus, Loki, Tempo, Grafana [07] |

**Not in scope** for this brief: macOS or Linux agents, several customers (multi-tenancy), running arbitrary scripts on
PCs, remote screen control, mobile apps.

### What each service owns (and nobody else may read its database) [03] [05]

| Service | Owns | Database | Phase |
|---|---|---|---|
| `devices` | Enrollment tokens, enrollment, the device registry, device groups, inventory, last seen; **issues device tokens** | `devices_db` | 0–1 |
| `jobs` | One-off commands to devices, their targets and results | `jobs_db` | 2 |
| `agent-gateway` | The agents' WebSocket connections; routes jobs to the right PC; forwards agent reports to the broker | none (connection map in Valkey) | 1 |
| `console-bff` | Serves the console; the user's session (cookie); calls services with the user's token; live updates to the browser | none (sessions in Valkey) | 1 |
| `software` | Package catalog, versions, package files, signed manifests, rollouts in rings | `software_db` + package files | 3 |
| `policies` | Desired configuration per device group | `policies_db` | 3 |
| `telemetry` | Health and usage reports, alerts | `telemetry_db` | 4 |
| `notifications` | Email and chat webhooks | `notifications_db` | 4 |
| `audit` | Every state-changing action, append-only (built from the events all services already publish) | `audit_db` | 4 |

---

## 2. The stack (defaults: change them here, before phase 0)

### Choose before you start

The design below works in any mainstream language. Fill in these two lines; in phase 0 the assistant turns every
capability in the table into one library for your choice.

- **LANGUAGE** (every service, `building-blocks` and `tools/agent-sim`; one language for all of them): `__________`
- **DESKTOP LANGUAGE** (the agent, the tray app and the updater): `__________`. It must build a Windows service and a
  tray app; one that also builds for macOS and Linux keeps agents for those systems possible later. It may be the same
  as LANGUAGE.

If a line is empty, the assistant asks before phase 0 and suggests two or three options with their trade-offs.

| Concern | Choice | Notes |
|---|---|---|
| Services | **LANGUAGE**, with an HTTP API framework that has a long-term-support release | One shared build for all services; warnings as errors; a linter; one shared list of library versions. |
| Inside a service | Endpoint → service (business rules) → data access; a broken business rule returns HTTP 422 | Business rules live in the service layer, not in endpoints or SQL. Errors as RFC 9457 problem details. |
| Data | **PostgreSQL** (17 or newer), **one server, one database and one login per service**; the language's PostgreSQL driver; a migration tool that runs as a one-shot command; migrations per service | Keycloak gets its own `keycloak_db` on the same server. [05] |
| Messages | **RabbitMQ** (4.x); one topic exchange per owning service; durable quorum queues per consumer | A small event-bus module in `building-blocks` over the language's AMQP 0-9-1 client (RabbitMQ's own client where one exists). **Transactional outbox** and **inbox** tables in each service. Prefer the plain client to a messaging framework; some frameworks became commercial. [04] [05] |
| Cache, sessions, connection map | **Valkey** | `agent-gateway`'s connection map (which instance holds which PC) and pub/sub to reach the right instance; `console-bff`'s sessions. |
| Edge | **Traefik** v3, Docker provider | Only Traefik publishes ports (443, and 80 redirecting to 443). [07] |
| Identity | **Keycloak** (current release), realm `deskops`, imported from `platform/keycloak/deskops-realm.json` | Users only. Devices get tokens from `devices`. [11] [12] |
| Console | **React + TypeScript** (Vite), served by `console-bff` as static files | Talks only to `console-bff` (same origin). No tokens in the browser. [12] |
| BFF | The language's OpenID Connect client (confidential client, authorization code + PKCE) and an HttpOnly session cookie; a reverse-proxy module that forwards `/api/{service}/…` with the user's access token; a WebSocket (or Server-Sent Events) endpoint for live updates | Check the license of any ready-made BFF library: some are commercial. [12] |
| Agent | **DESKTOP LANGUAGE**, run as a Windows service; WebSocket client with a long-polling fallback; **SQLite** local store under `%ProgramData%\Contoso\DeskOps\` | Key pair in the machine certificate store (CNG; TPM-backed with the Microsoft Platform Crypto Provider when available). [10] |
| Tray | **DESKTOP LANGUAGE**, any UI toolkit that can show a tray icon and notifications | Named pipe `\\.\pipe\Contoso.DeskOps` to the agent; user sign-in in the system browser with PKCE and a loopback redirect (an OpenID Connect client for native apps, RFC 8252). [10] [12] |
| Installer | **WiX Toolset** MSI (phase 3) | Check the WiX Toolset's current license and maintenance-fee terms for commercial use. |
| Observability | The **OpenTelemetry** SDK for each language, in every service and the agent → **OpenTelemetry Collector** → Prometheus, Loki, Tempo → **Grafana** | A second Compose file, `compose.observability.yaml`, started with the first (`-f compose.yaml -f compose.observability.yaml`). [06] |
| Resilience | The language's HTTP resilience library (timeouts, retries with jitter for idempotent calls, circuit breakers) | [06] |
| Tests | The language's usual unit-test framework; API tests that run the service in-process; **Testcontainers** for PostgreSQL and RabbitMQ (it has modules for most languages); JSON Schema checks for event contracts | [08] |
| Commands | **make**: a `Makefile` at the root and in every service and desktop part, with the same targets: `build`, `lint`, `test`, `run`, `image` | The root targets run every part's. On Windows, run make from Git Bash or WSL. [08] |
| Local run | **Docker Compose** | `docker compose up -d` starts everything. [08] |
| CI (phase 4) | Forgejo Actions on a self-hosted runner (or GitHub Actions with a self-hosted runner) | One workflow per service, path filters. [08] |
| Production (phase 4) | Rung 1: Docker Compose on one VM; rung 2: k3s on three VMs | [07] |

Every container image comes from the project's **official** image (`postgres`, `rabbitmq`, `valkey/valkey`,
`quay.io/keycloak/keycloak`, `traefik`, `otel/opentelemetry-collector-contrib`, `grafana/*`, `prom/prometheus`). **No
Bitnami images or charts.** Pin every image to a version tag, never `latest`.

**Libraries (agreed in phase 0).** Before writing code, the assistant lists one library for each capability, for
LANGUAGE and for DESKTOP LANGUAGE, with its license and whether it is actively maintained, and waits for the human's OK:
the HTTP API framework; the PostgreSQL driver; the migration tool; the AMQP 0-9-1 client; OpenID Connect and JWT
validation; the OpenTelemetry SDK; HTTP resilience; unit tests and Testcontainers; the WebSocket server and client; the
desktop OpenID Connect client with PKCE; running as a Windows service; named pipes with an explicit security descriptor.
Prefer actively maintained libraries with an open-source (OSI-approved) license. The agreed list goes into `README.md`.

---

## 3. Repository layout

```
/
├─ AGENTS.md, CLAUDE.md          rules for AI assistants (phase 0, from section 0)
├─ AI-BUILD-BRIEF.md             this file
├─ README.md                     how to run, test and find things
├─ Makefile, .editorconfig, .gitignore, the shared build settings and library versions for LANGUAGE
├─ building-blocks/              the shared library, in LANGUAGE: auth (two token issuers), OpenTelemetry, health
│                                checks, problem details, event bus, outbox, inbox, event envelope, correlation
├─ contracts/
│  ├─ events/                    one JSON Schema per event, e.g. devices.device-enrolled.v1.json
│  └─ openapi/                   one OpenAPI file per service (generated at build, committed)
├─ services/
│  ├─ devices/                   src/, tests/, migrations/, Makefile, Dockerfile, VERSION, SERVICE.md
│  ├─ jobs/                      (phase 2)
│  ├─ agent-gateway/
│  ├─ console-bff/
│  └─ software/, policies/ (phase 3); telemetry/, notifications/, audit/ (phase 4)
├─ console/                      React + TypeScript (Vite)
├─ desktop/                     in DESKTOP LANGUAGE; each part has its tests and a Makefile
│  ├─ agent/                     the DeskOps Agent: a Windows service
│  ├─ tray/                      the DeskOps Tray: the tray app
│  ├─ updater/                   installs a new agent version, watches it, rolls back (phase 3)
│  ├─ shared/                    pipe messages, sign-in helper
│  └─ installer/                 WiX (phase 3)
├─ tools/
│  ├─ agent-sim/                 runs N simulated agents against the stack (load and end-to-end tests)
│  └─ dev-certs.ps1, dev-certs.sh   mkcert certificates for *.deskops.test
├─ platform/
│  ├─ traefik/  keycloak/  postgres/init/  rabbitmq/  otel/  grafana/
└─ deploy/
   ├─ compose/compose.yaml, compose.observability.yaml, .env.example
   └─ k3s/                       (phase 4)
```

Inside a service's `src/`: feature folders (`features/enrollment/`, `features/registry/`), `data/` (entities and data
access), `messaging/` (handlers for the events it listens to), and one entry point that wires them together. Follow
LANGUAGE's usual naming for folders and files.

---

## 4. Conventions (every service follows them)

- **Hostnames** (development; add them to the hosts file, certificates from `tools/dev-certs`):
  `deskops.test` → `console-bff`; `id.deskops.test` → Keycloak; `agents.deskops.test` → `/connect` and `/poll` to `agent-gateway`,
  `/enroll`, `/device-token` and `/.well-known/jwks.json` to `devices`; `grafana.deskops.test` → Grafana;
  from phase 2, `api.deskops.test` → the services' APIs for desktop apps and scripts (each path prefix, `/devices`,
  `/jobs`, …, to its service; desktop apps hold their own user token and need no BFF); from phase 4,
  `registry.deskops.test` → the self-hosted container registry.
  Nothing else is reachable from outside the Compose network. RabbitMQ's and Grafana's admin pages are for development only.
- **Health**: `GET /health/live` (the process works) and `GET /health/ready` (its database and broker are reachable).
  Compose health checks use them. [06]
- **Tokens**: every service validates every request's token itself: signature, issuer, audience, lifetime. Two issuers
  are trusted: Keycloak's realm `deskops` (users and service clients) and `devices` (device tokens, 10 minutes, ES256).
  Each service has its own audience, its service name (`devices`, `jobs`, …). Roles: `deskops-admin`, `deskops-operator`,
  `deskops-helpdesk`, `deskops-viewer` (mapped from the AD groups `DeskOps-Admins`, `DeskOps-Operators`,
  `DeskOps-Helpdesk`, `DeskOps-Viewers`; in development, set directly on the two test users). An operator's device groups
  arrive in the `device_groups` claim (from AD groups `DeskOps-Scope-<Group>`); the services check them, not the gateway.
  A revoked device's open connection is dropped at once (`device-revoked`) and its tokens stop within 10 minutes. [11] [12]
- **Events**: routing key and schema name `<service>.<event>.v<N>`; an envelope with `id` (UUIDv7), `type`, `source`,
  `time` (UTC), `subject`, `traceparent`, `data`. Additive changes only; a breaking change is a new version published next
  to the old one. Every handler is idempotent: the inbox table remembers processed event ids. [04]
- **Writes**: every state-changing API call writes its rows and its event in **one local transaction** (outbox); a
  background relay publishes. A `POST` that creates something accepts an `Idempotency-Key` header. [04] [05]
- **Ids and time**: ids are UUIDv7; times are UTC, written in ISO 8601 (RFC 3339).
- **Versions**: each service's version is in `services/<name>/VERSION` (semantic version); images are tagged with that
  version and the Git SHA. Environments are development, staging and production.
- **Logs**: structured, to stdout, with trace id and span id; no passwords, tokens or personal data beyond a user id.
- **Configuration**: defaults in a settings file committed with the service, environment variables per environment, secrets only from `.env`
  (development) or Docker secrets / Kubernetes Secrets (production).
- **Agent actions** are an allow-list: `collect-inventory`, `run-health-check`, `restart-agent` (phase 2),
  `install-package`, `uninstall-package` (phase 3). Anything else is refused and logged. [10]

### Events in this brief

| Event | Published by | Phase |
|---|---|---|
| `devices.device-enrolled.v1`, `devices.device-went-offline.v1`, `devices.device-came-online.v1`, `devices.device-revoked.v1` | `devices` | 1 |
| `agent-gateway.heartbeats-received.v1` (a batch every 10 seconds) | `agent-gateway` | 1 |
| `jobs.job-requested.v1`, `jobs.job-completed.v1` | `jobs` | 2 |
| `agent-gateway.job-result-received.v1` | `agent-gateway` | 2 |
| `software.rollout-started.v1`, `software.rollout-ring-completed.v1`, `software.rollout-paused.v1` | `software` | 3 |
| `policies.policy-changed.v1` | `policies` | 3 |
| `telemetry.alert-raised.v1` | `telemetry` | 4 |

---

## 5. The phases

Each phase lists what to build, then the checks that prove it. **Done = every check run and its output shown.**

### Phase 0: the skeleton and the platform (no business features)

Build:
- **First**, the library list of section 2 ("Libraries"), for LANGUAGE and DESKTOP LANGUAGE. Stop and wait for the
  human's OK before writing code.
- The repository layout of section 3, `AGENTS.md`, `CLAUDE.md`, `README.md`, `.editorconfig`, `.gitignore`, the
  `Makefile`s, and LANGUAGE's shared build settings (warnings as errors, the linter, one list of library versions).
- `deploy/compose/compose.yaml`: Traefik, PostgreSQL (an init script creates one database and one login per service, plus
  `keycloak_db`), RabbitMQ, Valkey, Keycloak (imports the realm on start); `compose.observability.yaml` with the
  OpenTelemetry Collector, Prometheus, Loki, Tempo and Grafana (a data source for each, provisioned from files).
- `platform/keycloak/deskops-realm.json`: realm `deskops`; the four roles; clients `deskops-console` (confidential,
  authorization code + PKCE, redirect `https://deskops.test/auth/callback`), `deskops-desktop` (public, PKCE, a loopback
  redirect on `http://127.0.0.1` with any port, as RFC 8252 asks; check how the Keycloak version in use matches loopback
  ports, and if it cannot, fix one port and say so), `svc-devices`, `svc-jobs`, `svc-agent-gateway` (client credentials). Two development
  users, `admin` and `helpdesk`, with passwords taken from `.env` (development only).
- `building-blocks`: token validation for the two issuers, OpenTelemetry (traces, metrics, logs over OTLP), health checks,
  problem details, the event envelope, the event bus, outbox and inbox (their tables and the relay).
- `services/devices`, `services/agent-gateway`, `services/console-bff`: each starts, has health endpoints, telemetry, token
  validation and an empty feature folder; `devices` has its database and first migration.
- `tools/dev-certs.ps1` and `.sh`: mkcert certificates for `*.deskops.test`; the README lists the hosts-file lines.

Checks:
1. `make build` → 0 warnings (warnings treated as errors), 0 errors; `make lint` → clean; `make test` → all pass (at
   least one test per service and per desktop part).
2. `docker compose -f deploy/compose/compose.yaml up -d`, then `docker compose ps` → every container `healthy`.
3. `https://id.deskops.test` shows Keycloak's sign-in page for realm `deskops`, trusted by the browser.
4. `curl -i https://deskops.test/health/ready` → `200 OK`.
5. With `compose.observability.yaml` also up, a request to `devices` appears as a trace in Grafana (Tempo) and its log line
   (Loki) carries the same trace id. Show a screenshot or the query output.
6. `git log --oneline` shows small Conventional Commits.

### Phase 1: enroll PCs and see them in the console

Build:
- `devices`: enrollment tokens (an admin creates one with an expiry, a use count, and optionally "new PCs wait for
  approval in the console"); `POST /enroll` (enrollment token,
  public key, hostname, OS, hardware) → device id; `POST /device-token` (a short assertion signed with the device's
  private key) → a device token (JWT, 10 minutes); `GET /.well-known/jwks.json`; the device registry and device groups
  (static groups) with role checks; last seen from heartbeat batches; `device-went-offline` when not seen for 3 minutes,
  `device-came-online` when seen again.
- `agent-gateway`: a WebSocket endpoint `/connect` (and `/poll`, the long-polling fallback for proxies that block
  WebSockets) that requires a device token; messages are small JSON objects (`type`, `id`, `body`); device → connection
  map in Valkey with the gateway instance id, and a message for a PC held by another instance goes through Valkey
  pub/sub, so several instances work; heartbeats every 60 seconds, forwarded in batches every 10 seconds.
- `desktop/agent`: on first start, enroll with `ENROLLMENT_TOKEN` (from configuration; the MSI sets it in phase 3);
  make and keep the key pair; get device tokens and renew them before expiry; connect, reconnect with backoff and jitter;
  heartbeat; send inventory (installed software from the registry's Uninstall keys) on connect and daily. Runs from the
  command line (`make -C desktop/agent run`) for development and as a Windows service when installed.
- `tools/agent-sim`: starts N simulated agents (each with its own key pair) against the stack.
- `console-bff` + `console`: sign in with Keycloak (BFF: cookie only in the browser); pages: device list (online/offline,
  last seen, group), device details (inventory), enrollment tokens. Online/offline changes appear live (pushed by
  `console-bff` over WebSocket or Server-Sent Events) without a refresh.

Checks:
1. Integration tests (Testcontainers) for enrollment, device-token issue and refusal (wrong key, expired, revoked device),
   and for the outbox publishing `device-enrolled`.
2. Run the real agent with `make -C desktop/agent run` → the PC appears in the console within 10 seconds of starting.
3. Stop the agent → the console shows it offline within 3 minutes, live.
4. `tools/agent-sim --count 500` → 500 devices online; the console still answers in under a second.
5. One agent's connection is a single trace across `agent-gateway` and `devices` in Grafana.
6. Signing in as `helpdesk` can view but not create enrollment tokens (403 shown).

### Phase 2: jobs (one-off commands)

Build:
- `services/jobs`: `POST /jobs` (targets: device ids or a group; an allow-listed action; a deadline; `Idempotency-Key`)
  → stores the job and one row per target, publishes `job-requested` through the outbox; results update each target;
  `job-completed` when every target is done or the deadline passes. `GET /jobs/{id}` with per-device status.
- `agent-gateway`: consumes `job-requested`, pushes the job to each connected target; on connect, the agent asks for its
  pending jobs, so offline PCs get them later; publishes `job-result-received`.
- Agent: runs `collect-inventory`, `run-health-check`, `restart-agent`; reports results; never runs the same job id twice
  (local inbox in SQLite).
- `desktop/tray` (DeskOps Tray): shows the agent's status and recent jobs through the named pipe; the pipe checks the caller and allows
  only `GetStatus`, `GetRecentJobs`, `GetNotifications` and `AcknowledgeNotification`. Nothing that changes the PC
  ever goes through the pipe.
- Console: create a job for a group; watch each PC's status change live.

Checks:
1. Unit tests for the job state machine (pending → delivered → succeeded / failed / expired).
2. Contract tests: every published event validates against its JSON Schema in `contracts/events/`.
3. End to end with `agent-sim`: a job to 200 devices, 50 of them offline; the 150 finish; the 50 finish after they
   reconnect; expired targets show as expired after the deadline.
4. The same `job-requested` delivered twice → each agent runs it once (show the test).
5. The same `POST /jobs` with the same `Idempotency-Key` twice → one job.
6. Stop RabbitMQ for one minute during a job → no event is lost once it is back (outbox).

### Phase 3: software, policies, the installer and self-update

Build:
- `services/software`: upload a package (MSI); store the file; compute SHA-256; a manifest signed with the server's key
  (ECDSA P-256); rollouts in rings (ring 0 IT, ring 1 pilot ~5 %, ring 2 everyone) as an orchestrated saga that creates
  jobs ring by ring and **pauses by itself** when failures pass a threshold. [05] [09]
- `services/policies`: required packages and settings per device group; `policy-changed` events; the agent reconciles
  every 30 minutes and on `policy-changed` (desired state). [09]
- Agent: `install-package` and `uninstall-package` verify the manifest signature, the SHA-256 and the Authenticode
  signature before running `msiexec` silently; it reports the exit code and log.
- `desktop/installer`: one MSI for agent + tray; silent install
  `msiexec /i DeskOpsAgent.msi /qn ENROLLMENT_TOKEN=…`; the agent updates itself through a rollout of its own package.
  A small separate updater process (never the running agent itself) installs it, watches the new agent's health for
  10 minutes, and rolls back to the cached previous version when it fails. [10]
- Self-service: the tray signs the user in (system browser, PKCE) and calls `software` at `api.deskops.test` with the
  user's token; the server checks the user may install that package on that PC and creates a job. [10] [12]
- Console: catalog, rollouts with ring progress and pause/resume, policies per group.

Checks:
1. On a clean Windows VM: the silent install enrolls the PC; it appears in the console.
2. A rollout of a test package: ring 0 installs, then ring 1 after approval.
3. A package that fails on purpose: the rollout pauses at the threshold; nothing is installed in the next ring.
4. A tampered package (one byte changed) is refused by the agent, and the refusal is reported.
5. A new agent version rolls out to ring 0 and the agents come back on the new version; a broken version rolls back.
6. A policy that requires a package installs it on a new PC in that group without any job being created by hand.

### Phase 4: production readiness

Build: CI per service (build, test, image tagged with the Git SHA and the version, pushed to the self-hosted registry);
a staging environment; backups of every database with a **tested restore**; Grafana dashboards and alerts on symptoms
(error rate, latency, agents offline); `telemetry`, `notifications` and `audit` services; k3s manifests for rung 2;
a security review against section 6. Agree the details with the human before starting: this phase depends on their
servers.

---

## 6. Security checklist (every phase)

- [ ] Every service validates every token (signature, issuer, audience, lifetime); the gateway's check is only an extra layer.
- [ ] PCs accept no inbound connections; the agent only connects out on 443.
- [ ] The agent runs only allow-listed actions; installs only signed, hash-checked packages.
- [ ] The device's private key is non-exportable; a disabled device's tokens stop working within 10 minutes.
- [ ] No secret in Git, in an image, or in a log.
- [ ] PostgreSQL, RabbitMQ and Valkey are reachable only on the internal network; each service has its own database login
      with rights to its own database only.
- [ ] The browser never holds an access or refresh token (BFF); cookies are HttpOnly, Secure, SameSite.
- [ ] Every state-changing action publishes an event, so the audit trail can be rebuilt.

---

## 7. The phase report (what the assistant shows at the end of each phase)

1. **Built**: what exists now, in a few lines, and the files that matter.
2. **Run it**: the exact commands.
3. **Checks**: each check of the phase, its command, and its real output (trimmed to what proves it).
4. **Decisions**: anything this brief did not say and how you chose.
5. **Gaps and risks**: what is not done or not proven.
6. **Next**: what the next phase needs from the human (for example a Windows VM for phase 3).

---

## 8. If you change the stack

Change section 2 first (the two language lines at its top, or any row of the table), then keep everything else: the service boundaries, one database per service, the outbox and
inbox, events with versions, two token issuers, the BFF, outbound-only agents, allow-listed actions, signed packages,
the phases and their checks. Those are the design; the stack is only how it is typed. [13]

---

## 9. The prompt to start

```
You are building DeskOps, described in AI-BUILD-BRIEF.md at the root of this repository.
Read the whole brief before you write anything.
If LANGUAGE or DESKTOP LANGUAGE at the top of section 2 is empty, ask me first.
Then build Phase 0 only, following section 0's rules, starting with the library list.
Ask me before anything section 0 says to ask about.
At the end, run every Phase 0 check, show me the real output, write the phase report
(section 7), and stop.
```

For the next phases: *"Phase N of AI-BUILD-BRIEF.md, same rules. Start by listing what you will build and how you will
check it; wait for my OK."* To review a phase: *"Review the last phase against AI-BUILD-BRIEF.md sections 4, 5 and 6.
List every gap with the file and line; do not fix anything yet."*

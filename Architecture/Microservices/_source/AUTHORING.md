# Authoring the course: page anatomy, diagrams and shared facts

Edit only `_source/`. Then run `node "_source/build.mjs"` (from anywhere) and `node tools/check-pages.mjs` (it opens every
page in Edge or Chrome, plays every diagram and game, and checks that every diagram's text fits inside its box).
While working on one module: `node tools/check-pages.mjs --only "04 - " --shots <a folder>` checks only that page and
saves a PNG of each of its diagrams, all steps lit, so you can look at them.
This course is self-contained: the generator, the look and the checker live in this folder, and nothing here depends on
another Learning Center course. The start page's facts come from `hubSpec` in `course.json`; progress is saved in the
browser under its own key (`msv.progress.v1`), so it never mixes with another course's progress.

| File | Holds |
|---|---|
| `course.json` | Title, the six parts, and each module's folder, title, card, standfirst, minutes, level, tags, spec, learn outcomes |
| `pages/<id>.html` | Each module's body (sections only; the header, spec, outcomes, done box and prev/next are added by the build) |
| `pages/hub.html` | The start page's introduction and the big map |
| `template/` | The shared look and every interactive component |

The model page is `pages/big-picture.html`: copy its shape.

## Audience and voice

A developer who can build one app (desktop or web) and now has to design, build and run a system of services, on
**their own virtual machines, with no cloud provider**. Plain words, short sentences, picture first, American spelling.
**Diagrams carry the teaching**: every module has at least one step-through diagram (`.stepper`) and several static ones.
Say what to do and why in one line; long explanations go in a folded section.

**Concepts and the way it must work come first; technology second.** Name technologies, but always after the job they do
("a message broker, such as RabbitMQ"). Do not write long manual setup: this course explains how it works and what to
choose; the build brief (module 13, `AI-BUILD-BRIEF.md`) hands the typing to an AI assistant. A how-to card describes the
steps and the result in words, with at most a short config or code excerpt.

Every decision is between **exactly two** options, one marked as the default. **No quizzes and no scores** (the build and
the browser check refuse them). Teach with steppers, sorting games, simulators, how-to cards and exercises.

## Module shape

```html
<section id="picture">  <div class="tnum">The picture</div> <h2>…</h2>  .stepper diagram  </section>
<section id="rules">    <div class="tnum">The rules</div>   <h2>What to remember</h2> <div class="rules">6–8 .rule cards</div></section>
<section id="…">        topic sections, each led by a diagram (see "Section ids" below for the ids other modules link to)</section>
<section id="how-to">   <div class="tnum">How it works</div> <h2>…</h2> <div class="tasks"> 4–7 details.task cards </div></section>
<section id="play">     (optional) sorting game or simulator </section>
<section id="decide">   one or more .choice2 (+ optional .decide helper) </section>
<div class="deephead">More detail: open what you need</div>
<section id="…" class="deep"><details><summary><div class="tnum">Label</div><h2>Title</h2></summary> … </details></section>
```

Section ids feed the left navigation and the chips under the page header. Ids must be unique in the page; task ids start
`task-`, decision ids start `dec-`, sorter ids start `sort-`.

## Components (HTML only; styled and wired by the template)

- **Rule card:** `<div class="rule do|never|why|watch|tip"><span class="k">Do|Never|Why|Watch out|Tip</span>One line.</div>`
- **Task card:** `<details class="task" id="task-…"><summary><span class="tk">How it works</span><h3>…</h3></summary><ol><li>…</li></ol><div class="res"><b>Result:</b> …</div><div class="note">…</div></details>`
  (use `<span class="tk">How to</span>` when the card is something to do, `How it works` when it explains a mechanism).
- **Code:** `<pre class="code" data-lang="json|yaml|sh|sql|xml" data-file="path">`; write `&lt;` `&gt;` `&amp;` inside (the build refuses a raw `<`).
  No tags inside code blocks (the coloring reads plain text). Terminal commands: `<pre class="code term" data-lang="sh">`.
  `yaml` colors `#` comments and strings (use it for Compose files, Kubernetes files, service canvases and settings).
  Use `sh` (it colors `#` comments) for HTTP exchanges and plain-words outlines of what code does. No code in one
  programming language: see "Examples are language-neutral" below.
- **Tabs:** `<div class="tabs"><div class="tab" data-t="Label" [data-tone="good|bad"]>…</div>…</div>`
- **Decision (exactly two options; the closing comment is required):**
  `<div class="choice2" id="dec-…"><p class="cq">Question?</p><div class="opts2"><div class="opt2 def"><h4>Default</h4><span class="when">Choose it when</span><ul><li>…</li></ul></div><div class="opt2"><h4>Other</h4><span class="when">Choose it when</span><ul><li>…</li></ul></div></div><p class="rule-of-thumb"><b>Rule of thumb:</b> …</p></div><!--/choice2-->`
- **Decision helper:** `<div class="decide" data-a="A" data-b="B" data-default="a"><div class="dh">Answer for your system</div><div class="dq" data-yes="b" data-no="a" [data-must="yes"]><span>Question?</span><span data-why-yes>…</span><span data-why-no>…</span></div><div class="dres"></div></div>`
- **Sorting game:** `<div class="sorter" id="sort-…"><div class="sh"><span>Title</span></div><div class="bins"><button type="button" data-bin="a">A</button>…</div><ol class="items"><li data-bin="a">Item<div class="why">Why.</div></li></ol></div>`
- **Simulator:** `<div class="sim" id="sim-…"><div class="sh">Title</div><div class="ctl">buttons</div>…<div class="log"></div></div>` plus a page `<script>` that works only inside that container (wrap it in an IIFE; no globals).
- **Callouts:** `<div class="callout key|info|warn|good|bad"><span class="lbl">Label</span><p>…</p></div>`
- **Tables:** `<table class="data">`; wrap wide ones in `<div class="tw">`.
- **File tree** (click a name to see its note): `<div class="tree"><ul class="ft"><li><span class="nm">folder/</span><div class="nt"><p>What goes here.</p></div><ul><li>…</li></ul></li></ul><div class="ftnote">Shown before anything is clicked.</div></div>`
- **Checklist that remembers:** `<ul class="checklist" id="cl-…"><li>Item</li></ul>`
- **Exercise:** `<div class="exercise"><span class="h">Practice</span><h3>…</h3><ol>…</ol><details><summary>Show a solution</summary>…</details></div>`
- **Links:** `{{link:module-id}}`, `{{link:module-id#section|text}}`, `{{href:module-id}}`; files in this course folder
  outside `_source`: `{{root:AI-BUILD-BRIEF.md|the build brief}}` (the build checks that the file exists; add an anchor
  after the placeholder, outside it, when needed). Do not link to other Learning Center courses: this one stands alone.

## Diagrams (the most important part of every page)

- `svg.diagram` with a `viewBox` **at most 780 wide** (it is drawn about 1:1 on a laptop). Big maps may be up to 960 wide.
  Give every svg `role="img"` and an `aria-label` that says what it shows in one sentence.
- **One color = one kind of thing, on every page:**

  | Class | Means | Legend item |
  |---|---|---|
  | `d-in` | Clients: the control panel in a browser, desktop apps, the desktop agent, other systems | `<span><i class="l-in"></i>Clients</span>` |
  | `d-calc` | Your services (code you write) | `<span><i class="l-calc"></i>Your services</span>` |
  | `d-set` | Platform pieces you install, not write: gateway, broker, identity provider, orchestrator, observability | `<span><i class="l-set"></i>Platform (installed)</span>` |
  | `d-tot` | Data: databases, caches, files, queues at rest | `<span><i class="l-tot"></i>Data</span>` |
  | `d-warn` | A failure, a risk, or a security boundary to watch | (describe it in the text) |
  | `d-off` | Optional, later, or outside your control | `<span><i class="l-off"></i>Optional or later</span>` |

  End a diagram with a `<div class="legend">` listing the colors it uses.
- Boxes: `<g class="d-calc"><rect x y width height/></g>` then the texts. Text classes: `t` (title, 12.5px, about 7px a
  character), `s` (subtitle, 10.5px, about 5.7px a character), `m` (mono 10.5px, about 6.4px a character), `zt` (zone
  label, caps). **Every text must fit inside its box with at least 6px to spare on each side** (`tools/check-pages.mjs`
  measures it in a real browser and fails the page otherwise). Two lines in a 46px-high box: `t` at top+20, `s` at top+36.
- Groups of boxes (a PC, a VM, the internal network): `<rect class="zone" …/>` (dashed) or `class="zone acc"`, with a
  `zt` label inside the zone's top-left corner.
- Arrows: `<path class="arrow [acc|good|bad]" d="M… L…" marker-end="url(#ah|#aha|#ahg|#ahb)"/>`; dashed with
  `style="stroke-dasharray:5 4"`. Stop an arrow about 4px before the box it points at. Arrows never pass through a box.
- Arrow labels are `s` texts placed beside the arrow, never on top of a box.
- **Steppers:** wrap the `svg` and an `<ol class="steps">` in `<div class="stepper">`; give shapes `data-on="1 2 3"` (the
  steps where they are lit). For a diagram that builds up, list every step from the one where a shape appears to the
  last. 5 to 10 steps; the last step usually shows everything and says what to remember.

## Shared facts (every module agrees on these)

### The running example: DeskOps

**DeskOps** is Contoso's platform for installing, configuring and watching the company's desktop software on about
**2,000 Windows PCs** (three offices plus people working from home), from **one web control panel** used by the IT team
and the help desk. Every module uses it; module 01 introduces it, module 03 draws its service map, modules 09 and 10 its
hybrid side, modules 11 and 12 its sign-in, module 13 its build brief.

**On each PC**

| Part | What it is |
|---|---|
| DeskOps Agent | A Windows service, running as LocalSystem because installing software needs it. Keeps one outbound connection to the agent gateway; runs jobs; applies policies; reports inventory and health. Keeps its data in SQLite under `%ProgramData%\Contoso\DeskOps\` (only SYSTEM and Administrators can read it). |
| DeskOps Tray | A small tray app (any desktop UI toolkit) in each signed-in user's session (starts at sign-in): shows status and notifications, lets the user sign in for self-service (install approved software). Talks to the agent only through the named pipe `\\.\pipe\Contoso.DeskOps`, which allows only `GetStatus`, `GetRecentJobs`, `GetNotifications`, `AcknowledgeNotification`. Self-service never goes through the pipe: the tray calls `software` at `api.deskops.test` with the user's token and the server creates a job. Per-user settings under `%LocalAppData%\Contoso\DeskOps\`. |
| DeskOps Updater | A small separate process that installs a new agent version (the running agent never replaces itself), watches its health for 10 minutes, and rolls back to the cached previous version on failure. |
| Business desktop apps | Contoso's own desktop apps (any language) that call DeskOps's or other services' APIs with the signed-in user's token. |

**On the servers** (the service name is also its folder, container and database name prefix)

| Service | Owns | Database |
|---|---|---|
| `devices` | Enrollment, the device registry, hardware and software inventory, last seen; issues **device tokens** | `devices_db` |
| `jobs` | One-off commands to devices ("install now", "collect logs", "restart service"), their status and results | `jobs_db` |
| `software` | The package catalog, versions, signed package files, rollouts in rings | `software_db` + package files in object storage |
| `policies` | Desired configuration per device group (required software, settings) | `policies_db` |
| `telemetry` | Health and usage reports from agents, alerts | `telemetry_db` |
| `notifications` | Emails and chat webhooks; live updates to the console | `notifications_db` |
| `audit` | Who did what, when (append-only) | `audit_db` |
| `agent-gateway` | The agents' persistent connections (WebSocket endpoint `/connect`); routes commands to the right PC; forwards reports to the broker. **No business data** (its connection map is in Valkey). | none |
| `console-bff` | The control panel's back end for front end: serves the console, holds the user's session cookie, calls services with the user's token, pushes live updates to the browser | none (sessions in Valkey) |

The control panel is **DeskOps Console**: a React + TypeScript single-page app served by `console-bff`.

**Platform (installed, not written)**: **Traefik** (edge reverse proxy: TLS and routing), **Keycloak** (identity
provider), **RabbitMQ** (message broker), **PostgreSQL** (one server, **one database per service**, each with its own
login), **Valkey** (cache, sessions, and the gateways' connection map and pub/sub; the open-source fork of Redis), **OpenTelemetry Collector** →
**Prometheus** (metrics), **Loki** (logs), **Tempo** (traces) → **Grafana** (dashboards, alerts), a container registry
(**Forgejo**'s built-in registry; **Harbor** when bigger), object storage for package files (an S3-compatible store such as
**Garage** or **SeaweedFS**; a plain disk volume to start).

**Events** (RabbitMQ: one topic exchange per owning service; routing key and contract name `<service>.<event>.v<N>`):
`devices.device-enrolled.v1`, `devices.device-went-offline.v1`, `jobs.job-requested.v1`, `jobs.job-completed.v1`,
`software.rollout-started.v1`, `software.rollout-ring-completed.v1`, `policies.policy-changed.v1`,
`telemetry.alert-raised.v1`. The build brief (`AI-BUILD-BRIEF.md`, section 4) adds the plumbing events
`devices.device-came-online.v1`, `devices.device-revoked.v1` (`agent-gateway` drops that PC's connection at once),
`agent-gateway.heartbeats-received.v1` (a batch every 10 seconds),
`agent-gateway.job-result-received.v1` and `software.rollout-paused.v1`; keep the two lists in step.

**Hostnames** (`.test` is reserved for testing; TLS from a local CA made with mkcert in development, the company CA or
Let's Encrypt in production): `deskops.test` (console), `id.deskops.test` (Keycloak), `agents.deskops.test` (agent
gateway), `api.deskops.test` (the services' APIs for desktop apps and scripts: Traefik routes each path prefix,
`/devices`, `/jobs`, …, to its service; desktop apps need no BFF, they hold their own user token), `grafana.deskops.test`,
`registry.deskops.test` (the self-hosted container registry). Environments: development, staging, production. Each
service's version lives in `services/<name>/VERSION`; images are tagged with it and the Git SHA.

**Identity** (module 11 explains, module 12 shows the flows):
- Users sign in at **Keycloak**, realm `deskops`, federated to **Active Directory** (LDAP for users and groups, Kerberos
  for silent sign-in on domain PCs), or brokered to the company's cloud directory if it has one.
- Realm roles: `deskops-admin`, `deskops-operator`, `deskops-helpdesk`, `deskops-viewer`, mapped from the AD groups
  `DeskOps-Admins`, `DeskOps-Operators`, `DeskOps-Helpdesk`, `DeskOps-Viewers`. **Device groups** limit what an operator
  may touch: a Keycloak mapper puts the user's device groups in a `device_groups` claim (from AD groups named
  `DeskOps-Scope-<Group>`, e.g. `DeskOps-Scope-Finance`); the services check it, not the gateway.
- Keycloak keeps its own data in `keycloak_db` on the shared PostgreSQL server.
- Keycloak clients: `deskops-console` (confidential; used only by `console-bff`), `deskops-desktop` (public, PKCE,
  loopback redirect; used by DeskOps Tray and business desktop apps), one client per service for client credentials
  (`svc-jobs`, `svc-software`, …).
- **Devices are not users.** At enrollment the agent makes a key pair (private key non-exportable, in the Windows
  certificate store, TPM-backed where available) and registers the public key with `devices`. Afterwards it proves
  itself by signing a short assertion; `devices` returns a **device token** (a JWT, valid 10 minutes). `agent-gateway`
  and the services check device tokens with `devices`'s public keys, exactly as they check user tokens with Keycloak's.
- Every service checks every token itself (issuer, audience, expiry, signature); the gateway's check is an extra layer.

**The agent connection** (module 09): outbound only, HTTPS on port 443 to `agents.deskops.test`; a **WebSocket** at
`/connect` carrying a small JSON message protocol (each message has `type`, `id` and `body`, e.g. `job`, `job-result`,
`heartbeat`); when a proxy blocks WebSockets the agent falls back to **long polling** (`/poll`) by itself; heartbeat
every 60 seconds; reconnect with backoff and jitter. With several gateway instances, Valkey records which instance holds
which PC, and commands reach the right instance through Valkey pub/sub (sticky sessions are needed only for long polling). A command is always
stored in `jobs` first, so an offline PC gets it when it reconnects (on connect the agent asks for its pending jobs).
**Policies are desired state** (the agent compares and corrects every 30 minutes and on `policies.policy-changed.v1`);
**jobs are one-off commands** with an idempotency key and a deadline.

**Updates** (modules 09 and 10): packages are Authenticode-signed MSI files with a SHA-256 in a signed manifest. Rollouts
go in **rings**: ring 0 = IT's own PCs, ring 1 = pilot (about 5%), ring 2 = everyone; a rollout pauses by itself when
failures pass a threshold. The agent is installed with a silent MSI (built with the **WiX Toolset**):
`msiexec /i DeskOpsAgent.msi /qn ENROLLMENT_TOKEN=…`, rolled out by Group Policy, Intune, Configuration Manager or a
script, and updates itself afterwards.

**Hosting ladder** (module 07):
- **Rung 1:** one VM, Docker Compose. Development, staging, and a small production. Starter VM: 4 vCPU, 16 GB RAM, 150 GB SSD,
  Ubuntu Server LTS. Backups go to a different machine.
- **Rung 2:** three or more VMs, **k3s** (a small, certified Kubernetes) with three server nodes for a highly available
  control plane. Traefik is k3s's built-in ingress. Data services as replicated sets.
- **Rung 3:** separate clusters per environment, deploys by **GitOps** (Argo CD), databases run by an operator
  (CloudNativePG), RabbitMQ with quorum queues on three nodes, Keycloak on two or more nodes.
- Any hypervisor works: Hyper-V, Proxmox VE, VMware, or bare metal.

**Examples are language-neutral.** DeskOps's services, agent and tray app can be written in any mainstream language; the
course never shows code in one programming language and never links to another course. Show the shape instead: pictures,
a folder tree, settings (YAML, JSON), messages (JSON), HTTP exchanges, SQL, shell commands, or a plain-words outline of
what the code does. Name capabilities, not one language's library ("your language's resilience library", "a migration
tool that runs as a one-shot command"); when a name helps, give several languages' options and say "check the license".
Ids are UUIDv7; times are UTC in ISO 8601. Say once per module, where it matters, that any mainstream language works. The
build brief (`AI-BUILD-BRIEF.md`, section 2) asks the person to choose the language before the AI starts.

### Watch-outs that must stay true (as of December 2026)

- Do not build on **Bitnami** container images or Helm charts: the free catalog was frozen in 2025. Use each project's
  official images (`postgres`, `rabbitmq`, `quay.io/keycloak/keycloak`, `traefik`, `valkey/valkey`) or an operator.
- The Kubernetes community **ingress-nginx** controller was retired in March 2026. On Kubernetes use Traefik (k3s's
  default) or another Gateway API implementation.
- **Licenses changed** for some popular pieces: Redis (use Valkey), HashiCorp Vault, Consul and Nomad (Business Source
  License; OpenBao is the open-source fork of Vault), MinIO (its community edition is no longer maintained as before; use
  Garage or SeaweedFS), Liquibase (source-available since 2025). Some messaging and identity libraries also became
  commercial (MassTransit from v9, Duende's IdentityServer and BFF). Say "check the license" when naming a library.

### Which module owns which decision (each decision appears once; other modules link to it)

| Module | Decisions (id: default vs alternative) |
|---|---|
| 01 big-picture | `dec-start`: modular monolith first **vs** microservices from day one |
| 02 styles | `dec-flow`: choreography (events) **vs** orchestration (a coordinator); `dec-mesh`: plain services + libraries **vs** a sidecar runtime or service mesh |
| 03 boundaries | `dec-split`: split by business capability **vs** split by volatility/team; `dec-size`: fewer, bigger services **vs** more, smaller services |
| 04 communication | `dec-sync-async`: message **vs** call (per conversation); `dec-rest-grpc`: HTTP + JSON **vs** gRPC; `dec-broker`: RabbitMQ **vs** Kafka |
| 05 data | `dec-db-layout`: one server, one database per service **vs** a server per service; `dec-saga`: choreographed saga **vs** orchestrated saga |
| 06 reliability | `dec-resilience`: resilience in code (a library) **vs** in the platform (a mesh); `dec-obs`: Grafana stack (Prometheus, Loki, Tempo) **vs** an all-in-one OpenTelemetry backend |
| 07 self-host | `dec-orchestrator`: Docker Compose **vs** k3s; `dec-edge`: Traefik **vs** NGINX; `dec-vm-split`: everything on one VM **vs** data on its own VM |
| 08 delivery | `dec-repo`: mono-repo **vs** a repository per service; `dec-deploy`: pipeline pushes **vs** GitOps pulls |
| 09 hybrid | `dec-channel`: persistent connection **vs** polling; `dec-state`: desired state **vs** one-off commands (both are used; per kind of action); `dec-reach`: public agent endpoint **vs** VPN only |
| 10 desktop-agent | `dec-split-pc`: service + tray app **vs** one app; `dec-installer`: MSI **vs** MSIX |
| 11 identity | `dec-idp`: Keycloak **vs** Authentik; `dec-directory`: federate Active Directory **vs** users only in the identity provider |
| 12 sso-flows | `dec-console-tokens`: BFF with a cookie **vs** tokens in the browser; `dec-device-id`: key pair + device token **vs** client certificate (mTLS); `dec-s2s`: pass the user's token on (token exchange) **vs** the service's own token |

### Section ids other modules may link to

| Module | Ids |
|---|---|
| big-picture | `picture`, `rules`, `spectrum`, `deskops`, `costs`, `how-to`, `play`, `decide` |
| styles | `picture`, `rules`, `styles`, `compare`, `mix`, `play`, `decide` |
| boundaries | `picture`, `rules`, `capabilities`, `ownership`, `size`, `smells`, `how-to`, `decide` |
| communication | `picture`, `rules`, `sync-async`, `gateway`, `commands-events`, `contracts`, `idempotency`, `how-to`, `decide` |
| data | `picture`, `rules`, `per-service`, `saga`, `outbox`, `read-models`, `reports`, `how-to`, `decide` |
| reliability | `picture`, `rules`, `resilience`, `health`, `observability`, `trace`, `how-to`, `decide` |
| self-host | `picture`, `rules`, `ladder`, `pieces`, `network`, `rung-1`, `rung-2`, `backups`, `how-to`, `decide` |
| delivery | `picture`, `rules`, `repo`, `local-dev`, `tests`, `pipeline`, `rollout`, `how-to`, `decide` |
| hybrid | `picture`, `rules`, `connection`, `enroll`, `command`, `desired-state`, `rings`, `offline`, `how-to`, `decide` |
| desktop-agent | `picture`, `rules`, `service-and-tray`, `ipc`, `local-queue`, `updates`, `install`, `security`, `how-to`, `decide` |
| identity | `picture`, `rules`, `possible`, `protocols`, `tokens`, `federation`, `roles`, `how-to`, `decide` |
| sso-flows | `picture`, `rules`, `console`, `desktop-app`, `agent-identity`, `service-to-service`, `logout`, `how-to`, `decide` |
| ai-build | `picture`, `rules`, `brief`, `phases`, `checks`, `how-to`, `adapt` |

# Security and Threat Model

- Status: **Proposed** — a pre-implementation baseline, not a certification or a production security policy
- As of: 2026-12-26
- Scope: AppFoundation repository, its .NET libraries and three UI hosts, local validation data, and the planned GitHub CI/CD path
- Related documents: [Product principles](PRODUCT.md) · [Design principles](DESIGN.md) · [Framework blueprint](framework-blueprint.md) · [Industrial integration assessment](industrial-integration.md) · [Dependency and offline baseline](dependencies.md) · [CI/CD baseline](ci-cd.md)

> **Scope review pending (D14/D15).** The business scope now includes PLC equipment, MES, customer file servers, HIVE, motion control, vision, and an integrated HMI. The owner has also confirmed that tablets will access the device through Blazor across machines and that multiple UIs may read and write the same device concurrently. HMI requirements now include role-based access, local SQLite password-hash login, and persistent recipes/alarms/parameters with alarm delivery to HIVE over HTTP. The assumptions below describe the **local validation slice** only. Production authentication/authorization, password/session security, TLS/network boundaries, concurrent-command safety, OT/IT boundaries, customer credentials, HMI write safety, and alarm-delivery integrity need an owner decision; see the [industrial integration assessment](industrial-integration.md) and [HMI access control](hmi-access-control.md). None of this document's controls should be read as approval to expose the validation host to a production network.

## Purpose and current reality

This document defines the assets, trust boundaries, threats, and required baseline controls for AppFoundation. It is intentionally written before implementation so that security decisions are made with the architecture rather than patched in afterward.

**No application code, CI workflow, release artifact, or production service exists yet.** Every control below is a requirement for implementation. “Planned” does not mean “already enforced”.

The first validation slice is local-only and uses non-sensitive demonstration data. It is **not production-ready** and must not be exposed to untrusted users, untrusted networks, or real sensitive data.

## Security objectives

1. Preserve the **integrity and confidentiality** of local user data, source code, credentials, and build artifacts.
2. Preserve **availability** for the local user: malformed data or a bad input must produce a controlled, recoverable failure rather than a crash, hang, or lost file.
3. Preserve **trust in the supply chain**: only reviewed, pinned, and approved dependencies and CI actions enter the build.
4. Make **no unexpected network connections**, collect no telemetry, and keep the first validation slice independent of online services.
5. Keep failures **honest and diagnosable** without leaking secrets or sensitive data to UI, logs, issues, or commits.
6. Apply **least privilege** and safe defaults for processes, file access, CI tokens, and future deployment credentials.

## Assets

| Asset | Examples | Why it matters |
|---|---|---|
| User/business data | Work-item JSON, any future local data store, imported files | Integrity, availability, and privacy of the user's work |
| Local configuration and logs | Data directory, error details, diagnostic output | Could leak paths or content or enable tampering |
| Source and commits | Git history, branches, pull requests, documentation | Integrity of the code and decisions |
| Credentials | GitHub session, tokens, future deployment secrets, signing keys | Account, repository, and release compromise |
| Build and release artifacts | binaries, packages, installers, release notes, symbols | Users execute these; tampering is high impact |
| Dependency inputs | NuGet packages, transitive dependencies, offline `.nupkg` archive, SDK | Code execution at build or runtime; supply-chain trust |
| CI/CD definitions and tokens | GitHub Actions workflows, `GITHUB_TOKEN`, environments, OIDC settings | Unauthorized modification or deployment |
| Trust and reputation | Public docs, releases, issue handling | User safety and confidence |

## System context and trust boundaries

```text
Desktop host (Avalonia on macOS, WPF on Windows)
  user -> View -> shared ViewModel -> Business -> port -> Driver -> local file / OS data
  one local user process, normal user privileges, no runtime network dependency

Web validation host (Blazor Web App, Interactive Server)
  local browser --loopback HTTP/WebSocket--> server-side View -> shared ViewModel
                                                  -> Business -> port -> Driver
                                                  -> server-local file / host information

Build and delivery path (planned)
  maintainer / pull request -> GitHub Actions -> NuGet locked restore -> build/test
  -> reviewed artifact (future) -> release or deployment (future)
```

The most important boundaries are:

1. **Browser → Blazor server.** During validation this must remain loopback-only and unauthenticated; it is not a public service.
2. **Untrusted input → application.** Files, form fields, persisted records, and any externally supplied text cross into trusted processing.
3. **External package/action → repository and build.** Restoring or running a dependency executes third-party code on a maintainer or CI machine.
4. **Repository/CI → release artifact.** A change in source or workflow can affect what users run.
5. **Application → local filesystem/OS.** Drivers act with the user's privileges and must stay inside their intended responsibility and locations.

## Assumptions, scope, and exclusions

- The first validation slice runs under a normal local OS user account, not as administrator/root. Desktop data is stored in that user's application-data area.
- The Blazor validation host is bound to `localhost` only, is used by the local owner, and has no authentication or authorization. Loopback is **not** a sufficient security boundary for an untrusted multi-user or public deployment.
- The validation slice is single-writer for its local JSON file. It does not claim safe concurrent access from multiple processes or users.
- Local data is not encrypted at rest by the application in the first slice; the baseline relies on the operating-system user profile's access controls. It must not hold real secrets or sensitive production data.
- Out of primary scope: a compromised OS account or administrator, physical attackers, malicious same-user processes, hardware attacks, and distributed denial of service. This exclusion does not justify making a secret world-readable.
- There is no production identity system, authorization model, multi-tenancy, payment flow, remote update channel, or signed release in the baseline. These require a separate design and threat-model review.
- This document makes no claim of legal/regulatory compliance or formal certification.

## Threat actors and motivations

- A user or external author who can supply a **malformed or malicious file or input**.
- A **malicious or compromised dependency, transitive package, test SDK, build tool, or CI action**.
- A **careless contributor** who leaks a secret, adds an unreviewed package, weakens error handling, or exposes the local web host.
- A **network attacker or hostile web page** when the Blazor validation host is misconfigured beyond loopback or an unauthenticated localhost service is treated as secure.
- A person with **access to the repository or CI** who tries to change a workflow, token permission, or artifact.
- An ordinary **user mistake** that causes data loss or unsafe actions.

## Threat model

All controls are requirements for the implementation; none is verified yet.

| ID | Threat and path | Potential impact | Required baseline controls | Residual risk / review trigger |
|---|---|---|---|---|
| T-01 | Corrupt or hostile persisted data (large file, deeply structured JSON, wrong types, excessive record counts) enters the JSON driver. | Crash, memory/CPU exhaustion, corrupt state, lost work. | Treat local data as untrusted; bound file size, item count, and field lengths; use explicit DTOs without polymorphic type resolution; catch format errors; fuzz with M2; never silently overwrite a corrupt file. | A new data format, import path, or size increase reopens the review. |
| T-02 | A filesystem path escapes the intended data directory (string-built path, traversal, unexpected configuration). | Read or overwrite files outside the application's data area. | The composition root selects the data root; no remote input supplies arbitrary paths; resolve and verify the full path stays under the permitted root; keep temporary files in the same permitted directory; test the boundary. | Any user-selectable file location or future import/export feature requires a new review. |
| T-03 | Blazor validation host is bound to a non-loopback address, exposed publicly, or treated as if loopback implied authentication; cross-site/hostile local pages can reach an unauthenticated service. | Another party reads or changes local data or triggers actions. | Bind to loopback only for validation; treat the host as non-production; before any non-loopback use, design authentication, authorization, HTTPS, Origin/CSRF protection, cookie/session security, anti-forgery behavior, and rate limits. | This is a hard gate for any remote exposure or real user data. |
| T-04 | User-controlled content is rendered as markup/HTML/script in Blazor or otherwise interpreted by a host UI. | Cross-site scripting, content injection, data disclosure. | Rely on Razor output encoding; never pass untrusted text to `MarkupString`; do not support arbitrary HTML/scripts; avoid inline untrusted handlers; use local assets; evaluate CSP with any future web deployment. | A rich-text/HTML preview feature requires explicit review. |
| T-05 | A compromised, typosquatted, or unreviewed NuGet package, transitive dependency, CI action, or tool executes during restore/build/runtime. | Code execution in the developer or CI account, backdoored artifacts, data exposure. | Explicit package/action approval; exact versions in central package management; locked restore; committed lock files; review transitive closure; only approved and GitHub-maintained actions; pin action references as required by the CI baseline; verify offline package hashes; no silent upgrades. | Any new package, version bump, action, plugin, or package-source change reopens review. |
| T-06 | Unreviewed pull-request code runs in CI with write tokens or secrets, or a compromised workflow publishes an artifact. | Repository compromise, secret theft, malicious release. | Default `GITHUB_TOKEN` read-only; no deployment secrets in PR-triggered builds; do not use privilege-escalating pull-request triggers; do not export secrets to untrusted code; add deployment credentials only with protected environments and least privilege; review workflow diffs like production code. | Enabling CD, environments, OIDC, or branch-protection bypasses requires a new review. |
| T-07 | Secrets or sensitive data leak through source, logs, issue text, stack traces, UI errors, or build output. | Account/repository compromise or user data disclosure. | No secrets in the repository or docs; `.gitignore` sensitive local files; do not log full data or credentials; keep raw exception detail for local developer diagnostics only; provide a safe UI message; add secret scanning/review when the GitHub repository exists; never put credentials in prompts or commits. | Any logging/telemetry change or new error surface requires checking what enters the message. |
| T-08 | Crash or interrupted write leaves a partial file, or two writers race. | Lost or corrupted user data; misleading success state. | Write to a temporary file in the same directory and replace after a successful write; report corrupt files rather than overwriting; clearly document the single-writer assumption; test failure paths. | Multi-process or multi-user support requires a real concurrency design. |
| T-09 | Oversized input, repeated command invocation, or long-running work exhausts resources or freezes the UI. | Unresponsive app, misleading state, duplicate actions. | Enforce business and boundary limits; make async work non-blocking; expose busy state and prevent duplicate invocation; use cancellation where meaningful; add regression tests from fuzzing; never show an indefinite loading state as “success”. | New long-running operations or higher limits reopen the review. |
| T-10 | A future driver runs a process, invokes a shell, uses P/Invoke, or asks for elevated rights. | Command injection, privilege escalation, unintended system changes. | No process or elevated-privilege driver is part of the first slice. Any such driver needs explicit scope, an argument-array API rather than shell concatenation, an allow-listed command set where applicable, least privilege, a threat-model update, and owner confirmation. | This is a new security-relevant capability, not a routine driver addition. |
| T-11 | Unexpected network access, CDN loading, analytics, or remote error reporting leaks metadata or creates a remote attack path. | Privacy loss, inconsistent offline behavior, external dependency. | No telemetry, CDN, remote fonts, or runtime network dependency by default. A future online feature needs a named purpose, explicit configuration, secure failure when offline, privacy/security review, and confirmation. Localhost-only browser traffic is not an exception to this rule. | Any new HTTP client, telemetry, update check, or remote content is a review trigger. |

## Required baseline controls

### Data and input handling

- Validate at both the UI boundary and the Business layer; no Business rule is delegated to a driver or a view.
- Bound lengths, counts, and file sizes before allocating or storing large data.
- Use explicit data types and explicit mapping at the driver boundary. Do not enable type-name-based polymorphic deserialization.
- Never trust file contents because they were written by the same application earlier. Files can be edited, truncated, or replaced.
- Preserve the original corrupt file and report its location rather than silently replacing it with an empty document.

### Filesystem and local data

- Use a user-scoped application-data directory selected by the composition root, not a directory supplied by a remote user.
- Resolve paths and confirm they remain under the allowed data root before reading or writing.
- Write via a temporary file in the same directory and replace only after the write succeeds. A failed write must leave the existing valid file intact where possible.
- Do not broaden filesystem permissions or use elevation for convenience. Do not claim encryption or strong separation between same-user processes.

### Web validation host

- The Blazor Web App validation profile listens on `localhost` only. The UI must make clear that data and host information are on the server host, not in the browser.
- The validation host has no authentication and is therefore **not** a production deployment. Do not publish it or bind it to a LAN interface.
- Razor output encoding is the default; do not render untrusted input as HTML or script. Treat any future rich-text or HTML support as a separate security design.
- Before adding external access, multi-user use, real sensitive data, or internet hosting, complete an authentication/authorization, transport security, anti-forgery, origin, session, and rate-limit review.

### Dependencies and supply chain

- Only dependencies and versions in the confirmed baseline are allowed. Adding, removing, upgrading, or downgrading any direct or transitive package or tool requires explicit owner confirmation.
- Use exact versions, central package management, and committed lock files. Do not add floating versions or automatic upgrade bots before the owner agrees.
- CI uses GitHub-maintained actions only unless another action is explicitly approved. Workflows have read-only permissions by default and receive no secrets unless a later, separately confirmed deployment design requires them.
- When the GitHub repository is available, protect the default branch with the CI checks that the owner approves. Do not silently change repository permissions or secrets.
- The offline NuGet archive is a delivery aid, not an alternative trust anchor. Record hashes and verify them; do not accept an unreviewed package just because it is offline.

### Secrets and credentials

- Never commit tokens, passwords, private keys, signing certificates, or environment files. Do not paste credentials into issues, prompts, logs, or documentation.
- Use the developer's existing authenticated GitHub session or a controlled credential flow. For future CD, prefer short-lived credentials through GitHub Environments/OIDC over long-lived PATs, subject to a separate design review.
- If a secret is exposed, stop using it, revoke/rotate it, preserve relevant evidence, and report the event to the owner. Do not attempt to hide the incident by rewriting history without an agreed response.

### Logging, errors, and privacy

- User-facing errors are specific, brief, and safe. Raw exception text and stack traces remain developer diagnostics, never default UI copy.
- Do not log file contents, tokens, or personal data. Log only what is needed to diagnose, preferably locally.
- The first slice collects no telemetry and does not call remote logging. A future telemetry design needs explicit opt-in/decision, data minimization, and a privacy review.

### CI/CD

- Build jobs use locked restore and no deployment secrets. CD is deferred until the real business, artifact type, hosting target, and owner approval exist.
- Treat workflow changes as security-sensitive changes. Restrict who can change them, review them, and avoid patterns that expose secrets to fork pull requests.
- Release artifacts, signing keys, and deployment environments are future work; do not create release/deployment steps with guessed endpoints or credentials.

## Security review triggers

Update this threat model and obtain owner confirmation before merging a change that introduces any of the following:

- a new NuGet package, tool, DSH plugin, MCP server, or CI action;
- a new runtime network connection, telemetry, remote content, update check, or cloud service;
- authentication, authorization, cryptography, credential storage, or multi-user behavior;
- a new driver that launches a process, uses P/Invoke, requires elevation, or accesses files outside its configured data directory;
- exposing the Blazor host beyond loopback, adding a deployment target, or putting real personal/sensitive data into the application;
- storing secrets, changing logging to include additional user data, or changing error surfaces that could reveal sensitive detail.

Routine code review still applies to every change. “Security review later” is not an acceptable answer for a new trust boundary.

## Vulnerability reporting and response

The GitHub repository does not exist yet. Before any public release, enable GitHub private vulnerability reporting (or another private maintainer channel) and record the exact reporting link here. Until then, report security concerns privately to the repository owner; do not open a public issue containing exploit details.

No versions are released or supported yet. Before the first public release, define the supported-version policy. In the meantime, no response-time SLA is promised. When a report is received: preserve enough evidence to reproduce, limit further exposure, fix the root cause, add a regression test where possible, and communicate the outcome in proportion to the risk.

## Known gaps and acceptance criteria

- No code, tests, CI workflow, or release exists yet; all controls are unverified.
- The validation slice is unauthenticated local software. It is acceptable only for local validation with demonstration data.
- File encryption at rest, secure multi-process concurrency, public web hardening, update signing, and production deployment security are not implemented.
- These gaps must remain explicit in the documentation until a later, separately approved scope closes them. No one may describe the first slice as “production-ready” or “secure for public use”.

This threat model must be reviewed again when real business requirements arrive, before enabling GitHub CI/CD beyond the baseline, and before any external release or deployment.

## Review checklist

- Is every new input bounded, validated, and safe to fail?
- Are paths fixed to the allowed data root, and are writes atomic and non-destructive on failure?
- Is the Blazor host still loopback-only and clearly non-production?
- Could untrusted text become markup, a command, or a script anywhere?
- Are any new dependencies, actions, secrets, network calls, or elevated operations involved, and have they been explicitly confirmed?
- Does any new error message or log line expose data, paths, or stack traces to the wrong audience?
- Are the threat-model assumptions, residual risks, and documentation still true after this change?

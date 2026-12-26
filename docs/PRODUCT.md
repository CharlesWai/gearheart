# Product Principles

- Status: **Proposed** — awaiting confirmation together with the framework blueprint
- As of: 2026-12-26
- Audience: project owner, maintainers, contributors, and downstream teams
- Related documents: [Framework blueprint](framework-blueprint.md) · [Design principles](DESIGN.md) · [Security and threat model](SECURITY.md) · [Industrial integration assessment](industrial-integration.md) · [Confirmation checklist](confirmation-checklist.md)

> **Scope review pending (D14).** The real business scope now includes PLC equipment, MES, customer file servers, HIVE, motion control, and vision. The industrial assessment records where the current validation-slice assumptions must change before production. In particular, P4's runtime-offline wording and P7's local-only security baseline require an owner decision; this document has not silently rewritten itself.

## Purpose

This document is the product-level decision filter for AppFoundation. The framework blueprint describes *how* the foundation is structured; this document describes *what the product is for*, whom it serves, and which trade-offs win when requirements conflict. When a proposal is not settled by the blueprint, prefer the principles here and record the decision.

`AppFoundation` is a working name. The product is a **global-facing .NET application foundation**: a team implements business behavior once, shares the same presentation logic, and delivers native experiences through Avalonia on macOS, WPF on Windows, and Blazor in a browser.

## Product in one paragraph

AppFoundation should make a small, understandable .NET codebase trustworthy enough to grow into a real product. Business rules live in one place. A shared ViewModel drives three host-specific UIs. Each external responsibility is isolated in its own driver. The result is easy to reason about, test, debug offline, and verify on the platforms it claims to support.

It is not a low-code platform, a UI kit, a business domain, or a bundle of generic enterprise abstractions.

## Who we serve

- **The project owner and maintainers** need a foundation they can understand, operate, and change without hidden magic.
- **Developers using the foundation** need clear boundaries, predictable build/test feedback, and safe extension points.
- **End users of applications built on it** need clear, accessible, reliable software that respects their language, locale, data, and device.
- **Contributors and reviewing agents** need explicit rules they can verify against the source, tests, and CI data.

## North star

> One business truth. Native host experiences. Offline by default. Evidence over assumptions.

## Product principles

### P1 — One business truth, multiple native experiences

- Business rules, validation, and use-case logic are implemented once in the Business layer.
- The shared ViewModel consumes business services; each UI displays state and sends commands. A host may adopt its platform's conventions, but it must not change the business outcome.
- Do not duplicate a service, rule, or “small fix” in another host. Shared ViewModels are not shared views, and XAML/Razor views are not forced into one visual toolkit.

### P2 — Start from the real use case; earn every abstraction

- Build the thin slice that proves the need. Do not create speculative `Core`, `Common`, `Manager`, generic repository, unit-of-work, mediator, or object-mapping layers.
- Add a port only at a real boundary that needs substitution or testing. Add a driver only for a real external responsibility, and keep that driver independent.
- When the real business is introduced, design from its language and workflows rather than stretching a demo domain to fit.

### P3 — Explicit, local, and inspectable

- Module registration is an explicit `AddXxx()` extension owned by the module. The composition root composes modules; there is no assembly scanning, reflection-based discovery, global service locator, or hidden startup magic.
- Prefer boring code that is easy to read and debug offline. Every important behavior should have a visible source path and a visible failure path.
- The same code must not behave differently because a debugger, a random reflection order, or an unseen cache is present.

### P4 — Offline first; network access is an explicit product choice

- After the initial SDK and package setup, a developer must be able to read, build, test, and debug the foundation without Internet access.
- Runtime features do not depend on CDNs, remote fonts, online telemetry, or third-party APIs. The Blazor validation host listens on loopback only.
- A future online feature needs a named use case, explicit configuration, a privacy/security review, failure behavior when offline, and owner confirmation. “It downloads automatically” is not a design.

### P5 — Evidence over symmetry

- Do not claim a platform is verified just because another platform passes. Avalonia and Blazor are observed on macOS; WPF runtime verification happens on Windows.
- Prefer actual build/test results, repeated test runs, CI evidence, and measured size/time data over confidence or symmetry.
- When a check cannot run, record the gap and its impact. A green local build must not be presented as proof of an unrun platform or runtime test.

### P6 — A small dependency surface; confirmation is required

- The owner has explicitly required `CommunityToolkit.Mvvm` and Avalonia. Every other NuGet package, test SDK, tool package, CI action, DSH plugin, or MCP integration requires explicit confirmation before adoption.
- Prefer BCL features where they are sufficient. Make direct and transitive dependencies visible, pin exact versions, use lock files, and never silently upgrade or add a package through a “development-only” path.
- A package that is convenient today must not make the source harder to read, the offline story weaker, or the trust boundary unclear.

### P7 — Secure and private by default

- Treat every UI input, file, and persisted record as untrusted until validated. No telemetry, no unapproved outbound connection, and no secret in source, logs, or the repository.
- Apply least privilege and safe defaults. The first validation slice is local-only and must not be presented as a production-ready multi-user service.
- The [Security and threat model](SECURITY.md) is part of the product baseline, not an appendix added after release.

### P8 — Global-ready and accessible by default

- English is the reference language for the three founding documents (Product, Design, Security), public documentation, code identifiers, and resource keys. Localized user interfaces may use any language; translations must not fork business logic.
- Keep user-visible text behind localizable boundaries. Do not assemble sentences from fragments, encode grammar in business code, or rely on one language's word order. Plan for text expansion, plural forms, right-to-left layouts, and locale-specific formatting.
- Store and exchange dates, times, numbers, and identifiers in unambiguous, culture-invariant forms. Store instants in UTC; format them for the user's locale at the presentation boundary. Treat text as Unicode.
- Accessibility is a requirement, not a theme: keyboard access, visible focus, meaningful labels, sufficient contrast, non-color-only status, and screen-reader semantics. A locale or UI host is claimed as supported only after it has been exercised.

### P9 — Clear, calm, and honest user experience

- Users should always be able to tell what the application is doing, what failed, and what they can do next. Showing a busy state, an empty state, and a recoverable error state is part of the feature, not polish added later.
- Do not hide failures behind indefinite spinners, silent retries, empty tables, or vague “something went wrong” screens when a specific, safe message is possible.
- Prefer platform conventions and predictable behavior over visual novelty. Destructive or irreversible actions need clear intent, and the user should not be surprised by background work.

### P10 — Maintainability is a product feature

- The foundation should remain small enough to debug. Remove dead code, fix flaky tests at the root, improve slow CI from measurements, shrink artifacts deliberately, and keep documentation in sync.
- The fixed maintenance plan in [AGENTS.md](../AGENTS.md) and the root-cause thinking mode are part of how this product stays trustworthy; they are not optional cleanup after the “real work”.
- Never trade correctness, security, accessibility, platform verification, or offline capability for a short-lived convenience without an explicit owner decision.

## How to resolve trade-offs

When principles conflict, use this order:

1. **Safety, security, and data integrity** first.
2. **Correct, shared business behavior** next.
3. **Verified target-platform behavior** before broad but unverified symmetry.
4. **Small, explicit, offline-capable design** before convenience from extra dependencies or online services.
5. **Clear evidence** before speed of delivery or confident claims.

Raise the conflict explicitly. If the situation repeats, record the decision in the blueprint or an ADR, and get the owner's confirmation when it changes scope, dependencies, platform support, or user-visible behavior.

## Global product commitments

- The authoritative language of `PRODUCT.md`, `DESIGN.md`, and `SECURITY.md` is English so that a global audience reads one source of truth.
- Public product documentation must be English-first; releasing another language requires an actual translated artifact rather than a promise.
- Localization and accessibility work is planned with the feature. The first validation slice may ship only one language, but its implementation must not make later localization structurally difficult.
- A “supported locale” claim requires real UI verification of the full core flow in that locale; a translated string file alone is not enough.
- No regional legal or regulatory compliance is claimed by this document. Any such claim requires a separate review against the actual target market, data, and deployment.

## Non-goals for the first milestone

- A production business domain, authentication/authorization, database, multi-tenancy, cloud sync, or real hardware driver.
- A generic UI kit or pixel-identical apps across all hosts.
- A plugin marketplace, background update service, installer/signing pipeline, or CD pipeline with guessed deployment targets.
- Full localization or a complete design system before real use cases exist.
- Additional NuGet packages, DSH plugins, or MCP servers beyond the explicitly approved baseline.

The detailed first-round scope and exclusions live in the [framework blueprint](framework-blueprint.md).

## How we know the product is on track

- The same core validation scenario passes in Avalonia, Blazor, and Windows-hosted WPF using the shared ViewModel and Business layer.
- Replacing a concrete driver with a test double requires no change to Business or Presentation logic.
- A fresh environment can follow the documented setup and build/test offline after the approved package deliverable is prepared.
- Build/test/CI results are reported without inflated claims; flaky-test and maintenance records are based on real evidence.
- New dependencies, platform claims, and user-visible scope changes have an explicit decision trail.
- A new contributor can locate the relevant module, registration extension, test, and decision document without tribal knowledge.

## Changing these principles

Principle changes are architectural decisions. State the reason, affected users, alternatives, and consequences; update this document and any affected companion documents in the same change. Substantive changes to scope, supported platforms, security posture, or dependencies require the owner's explicit confirmation before implementation.

# Design Principles

- Status: **Proposed** — awaiting confirmation together with the framework blueprint
- As of: 2026-12-26
- Audience: maintainers, contributors, reviewers, and UI implementers
- Related documents: [Product principles](PRODUCT.md) · [Framework blueprint](framework-blueprint.md) · [Security and threat model](SECURITY.md) · [Industrial integration assessment](industrial-integration.md)

## Purpose

This document records the design values and review criteria for both the software and the experiences built with AppFoundation. The [framework blueprint](framework-blueprint.md) defines the concrete project shape; this document explains the reasoning that should survive refactoring.

The framework is global-facing. Its foundational documents are in English, and user-facing experiences must be designed so they can be localized and made accessible without rewriting business logic.

## Design stance

Design for **clarity, correctness, and replaceability**. Make the common path obvious, the dependency direction visible, the failure state honest, and the behavior verifiable on the platform where it runs.

Prefer a small explicit design that a developer can debug offline over a generic mechanism that hides control flow. Prefer a native platform experience with shared semantics over pixel-identical screens that fight three UI toolkits.

## Software design principles

### D1 — Dependency direction is a contract

- The runtime path is **View → ViewModel → Business service → Business-owned port → concrete Driver**.
- `Business` defines the port it needs. A driver references the business contract and implements it. The UI composition root binds the concrete driver through an extension method.
- `Business` does not reference drivers. `Presentation` does not reference drivers or any UI framework. A driver does not reference Presentation, another driver, or UI types.
- `UI.*` projects reference presentation types for views. References to Business or driver projects are confined to the composition root and registration code. Views and ViewModels do not bypass the layers.
- Drivers are not permitted to call each other. When two external capabilities must cooperate, the Business service orchestrates them explicitly.

See [Framework blueprint §2–3](framework-blueprint.md#2-分层与调用方向) for the project responsibilities.

### D2 — Share logic, not views

- Share the ViewModel, Business, and driver contracts. Keep Avalonia `.axaml`, WPF `.xaml`, and Blazor `.razor` views separate and idiomatic.
- Shared ViewModels contain no `Window`, `Dispatcher`, `NavigationManager`, `IJSRuntime`, Avalonia, WPF, or Blazor types.
- Do not introduce a cross-platform XAML compatibility layer or copy a “small” business rule into another host to make that host's view simpler.
- Each host may lay out the same task differently. The semantic state, available actions, validation rules, and outcome remain the same.

### D3 — Compose explicitly at the edge

- Each module exposes its own `IServiceCollection` extension method. The composition root calls those methods; it does not scatter registrations for concrete types.
- No assembly scanning, convention-based auto-registration, static global service locator, or ViewModel locator. Constructor injection is the normal path.
- Keep lifetimes explicit and intentional: stateless services and drivers are singletons; ViewModels are scoped per window or Blazor circuit. A shared singleton must not hold current-user or current-screen state.
- When a real external dependency needs an argument such as a data directory, pass it through the registration extension or a simple configuration value owned by the composition root. Do not build a generic plugin/options framework for a hypothetical need.

### D4 — One driver, one external responsibility

- A driver translates one external resource or technology into a business-owned port: for example, one JSON file store or one system-information reader.
- The driver owns technical concerns such as path handling, serialization, temporary-file replacement, I/O errors, or OS capability reads. It does not own business rules, user feedback, or UI flow.
- Do not create an “Infrastructure” project that mixes unrelated technologies, and do not introduce a generic repository or unit-of-work abstraction to disguise simple file access.
- Keep driver-specific records inside the driver. Do not leak serialization DTOs into Business or Presentation. Map explicitly at the boundary where the translation is real.
- A driver that is not needed yet is not added “for later”. The first internal clock uses the BCL date/time API instead of adding a drive-by abstraction.

### D5 — MVVM with a small, predictable toolkit surface

- Use `CommunityToolkit.Mvvm` for observable state and commands: `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`/`[AsyncRelayCommand]`, and `ObservableValidator` where it adds value.
- ViewModels expose UI-facing state (`Items`, selection, validation, `IsBusy`, `ErrorMessage`, command availability) and call business service interfaces. They do not touch files, JSON, OS APIs, or concrete drivers.
- Use `ObservableCollection<T>` and update bindable state on the UI context. Keep UI-framework-specific code out of the shared assembly.
- Do not default to a message bus or event aggregator. Direct commands and service calls are easier to follow; use a messenger only for a specific decoupling need that has been discussed.
- Register ViewModels through `AddAppFoundationPresentation()`, not through view code-behind or static singletons.

### D6 — State and errors are first-class

- Every asynchronous user action exposes a truthful busy state, resets it in `finally`, and prevents accidental duplicate submission while the operation is active.
- Validate input in the ViewModel for immediate feedback, and enforce the same invariants in Business. Drivers do not own business validation.
- Show a specific, actionable error where the user can see it. Never present an indefinite spinner, an empty screen, or a silent failure as success.
- Expected business-rule failures use a small, explicit business error type rather than crashing the process. Unexpected exceptions stop at the ViewModel command boundary, become a safe user-facing message, and keep their diagnostic detail for the developer.
- Do not catch and discard exceptions, expose raw stack traces in the UI, or turn every failure into “Something went wrong” when a precise safe message is available.
- Never use `async void` except for actual UI event handlers. Pass cancellation tokens where cancellation is a real user or lifecycle concern.

### D7 — Local data is bounded and handled with intent

- Treat everything read from disk as untrusted input. Apply size and shape limits, handle malformed data, and surface a readable error.
- The composition root chooses the data directory. A remotely supplied path must never select a filesystem location. Keep reads and writes inside the permitted directory.
- Write through a temporary file and replace only after a successful write. If an existing file is corrupt, report the problem instead of silently overwriting it.
- The first slice assumes a single writer process. That limitation must be stated wherever data is described; do not imply database-grade concurrency.
- In Blazor, user data and system information belong to the **server host**, not the browser device. Label that fact in the UI.

### D8 — Async, cancellation, and concurrency follow the user's view

- Long-running work never blocks the UI thread. The ViewModel's command state reflects work the user started.
- If a user action becomes irrelevant when a newer action starts, cancel it explicitly where the underlying API supports cancellation. Do not “cancel” by hiding the old result after side effects have already happened.
- Services and drivers remain UI-free. Their correctness must not depend on a particular synchronization context, although their public operations must be safe for the lifetimes chosen in D3.
- When a command is busy, repeated UI events must not submit duplicate business operations. Disable the action and keep the rule testable.

### D9 — Boring, inspectable code beats clever abstraction

- Use small focused types with names from the business or the real external boundary. A name must make its role or action clear without a comment; fix the name before writing an explanatory comment. Avoid `Manager`, `Helper`, `BaseService`, and marker layers unless they express a specific responsibility.
- Do not keep mutable process-wide state in static fields or properties. Prefer an instance registered with an explicit DI lifetime. Static extension methods and pure functions are allowed when they hold no state.
- No runtime code generation, dynamic proxies, hidden reflection discovery, or IL weaving for ordinary module wiring or mapping. Explicit mapping and explicit `AddXxx()` calls are acceptable when they make the path readable.
- Do not suppress warnings, swallow exceptions, or use blanket `try/catch` to get a green build. A warning is either fixed or narrowly and knowingly suppressed with a reason.
- Keep source comments short and focused on *why*; clear names and small functions should explain the *what*. When background, trade-offs, or data flow need a longer explanation, write a focused Markdown document linked from the documentation tree instead of an essay in code.

## Experience and interface design principles

### U1 — Make state visible

Design every task screen around a small, explicit state model:

- **Initial/loading** — the user can tell work is in progress and what is loading.
- **Empty** — describe what “empty” means and offer the next useful action. Distinguish “nothing exists yet” from “nothing matches the filter”.
- **Ready** — show the active data and the actions that are currently valid.
- **Busy** — show the operation in progress; prevent duplicate submission; keep the rest of the screen understandable.
- **Error** — state what failed, whether the previous state was preserved, and what the user can do next.
- **Success** — make the result visible without a noisy confirmation pattern that blocks the next action.

An uncaught exception or indefinite spinner is never a designed error state.

### U2 — One clear primary action

- Give each state one visually primary action, and keep secondary actions secondary.
- Keep action labels specific: “Create work item”, “Mark as done”, “Retry loading” rather than “Submit” or “OK” in isolation.
- Use the platform's native controls, keyboard conventions, and window behavior. Consistent semantics across hosts matters more than identical window chrome.
- For potentially destructive or irreversible actions, require clear intent appropriate to the platform. The initial validation slice should avoid adding such an action merely to demonstrate dialogs.

### U3 — Errors and validation help the user recover

- Put field-level validation next to the field and announce it programmatically, not only by color.
- Preserve user input after a failed operation unless keeping it would itself be unsafe or misleading.
- A business-rule message must say what the rule is in plain language. A technical problem must include a safe, useful summary and a path to retry or inspect the local data where appropriate.
- Do not display raw exception messages, stack traces, file contents, tokens, or other sensitive detail to the user. Keep those details in developer diagnostics.

### U4 — Accessibility is part of the default design

- Every interactive control is reachable and usable from the keyboard, with a visible focus indicator and a logical focus order.
- Each input has a persistent visible label and an accessible name. Placeholder text is not a label.
- Status, priority, and validation state are never conveyed by color alone. Use text, shape, or another programmatic signal.
- Support operating-system text scaling/zoom, and avoid fixed pixel sizes that cause clipping. Respect reduced-motion settings where motion is used.
- Give controls accessible names, states, and descriptions. Icon-only controls need an accessible name and a tooltip; decorative images are hidden from assistive technology.
- Aim for WCAG 2.2 AA-level contrast and behavior for new UI where the host platform makes the criterion applicable. Whether a screen actually passes is verified by testing, not assumed from the theme.

### U5 — Global-ready content and layout

- All user-visible text comes from a localizable boundary. Do not hard-code copy in Business, drivers, XAML code-behind, or Blazor markup where it would need to be translated separately in every host.
- Use semantic resource keys and format patterns, not concatenated fragments. Handle plural forms and grammatical roles through resource formatting, not English word-order assumptions.
- Apply `CultureInfo`/locale formatting at the presentation boundary. Use invariant formats for serialized or persisted values and UTC for stored instants. Display local time and the user's locale format only in the UI.
- Design for text expansion, longer translated labels, right-to-left flow, and locale-specific digits or date formats. Avoid fixed widths and text baked into images.
- Use language names, not flags, when a language choice exists. Do not assume the user's geographic location from their language or vice versa.
- Do not claim a locale is supported until the core UI flow has actually been checked in that locale. English is the reference language for the founding documents, not a restriction on user-interface language.

### U6 — Native expression, shared meaning

- Avalonia, WPF, and Blazor should each feel at home on their platform: use native control behavior and standard focus, selection, context-menu, and window conventions.
- Shared semantic tokens (status terms, action names, spacing intent, contrast targets) keep the experiences coherent. Do not force pixel-identical styling, custom-drawn title bars, or a single theme onto all three hosts.
- Use system fonts and locally bundled assets where possible. Do not load fonts, icons, or stylesheets from a CDN.
- Visual hierarchy should come from spacing, typography, and contrast before decoration. Motion should clarify state, not delay the task.

### U7 — The interface tells the truth about data location

- Show whether the data is local to the current process, stored on the Blazor server, or (in a future feature) synchronized. Do not imply that a browser screen means browser storage.
- Show a safe, relevant storage location or source where it helps debugging and trust. Do not reveal filesystem paths, machine names, or other host details to an untrusted audience by default.

## Anti-patterns to reject in review

| Anti-pattern | Prefer instead |
|---|---|
| View or code-behind calls a driver or reads a file | View binds to ViewModel commands and state; ViewModel calls Business |
| A business rule exists in two hosts | Implement it once in Business and consume it through the shared ViewModel |
| `ServiceProvider.GetService` anywhere convenient | Constructor injection, resolved at the composition root |
| Assembly scanning or “automatic” registration | Explicit module `AddXxx()` extension methods |
| A generic repository/manager/helper around one simple resource | A small, named driver that meets a real business port |
| Hidden retries, blanket catch, or indefinite loading state | Specific error state, preserved data, explicit retry action |
| Shared view copied to all hosts with different rules | Separate native views with shared state and rules |
| Hard-coded UI strings, fixed narrow widths, color-only meaning | Localizable resources, flexible layout, text plus programmatic state |
| “Works on my Mac, so WPF is done” | Windows build and runtime evidence; record unverified gaps |
| An unapproved package, script, plugin, or CDN link | Ask first; prefer BCL or an already approved dependency |

## Review checklist

Before accepting a design or pull request, ask:

- Does it preserve the dependency direction and the shared-business / native-view boundary?
- Is every abstraction tied to a real boundary or test need, or is it speculative scaffolding?
- Is registration explicit in the owning module's extension method, with clear lifetimes?
- Does the ViewModel remain UI-framework agnostic while exposing honest busy, empty, error, and success states?
- Would a malformed file, invalid input, repeated click, or concurrent operation fail visibly and safely?
- Is there a localizable, accessible, locale-neutral design rather than text and layout baked into code?
- Is every new dependency, platform claim, and user-visible scope change explicitly confirmed?
- Does the change update the relevant documentation and have verification evidence for the platforms it claims?

If a review answers “we can fix that later” to a security, correctness, accessibility, or localization concern, record the risk and decide explicitly rather than assuming it will not matter.

## Changing these principles

Design principle changes are architectural decisions. Explain the observed problem, the alternative, and the consequence; update the blueprint and this document together. If a change affects supported platforms, dependencies, security, accessibility claims, or user-visible behavior, obtain the owner's confirmation before implementing it.

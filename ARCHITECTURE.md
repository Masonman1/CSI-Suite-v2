# ARCHITECTURE.md

Standing architectural rules for the C# suite.  
These are always-on invariants. Every plan and review checks against them.

## Evergreen rules

- One concern per file. A second concern is a new file.
- No dual path / no compatibility layer / no feature flag that leaves both implementations live.
- Dead code leaves with the fix.
- Copied helper is forbidden. Call the existing owner or create the owner in the shared library.
- No global surface state. Each method receives the exact target.
- The designated store is the source of truth for persisted values. No in-memory bag that the UI treats as authoritative.
- Focus and session events must not rebuild navigation chrome or property bars when the focused document, tool, and selection are unchanged.

## Shared-library boundary

Behavior used by more than one app lives in Libs/Common.*.  
An app-local copy is a violation.

## Thin-facade rule

ThemeManager and UIPersistence are used only through their public methods.  
Apps do not reach into resource dictionaries or the settings file directly.

## C# / WPF rules

- Exception handling: catch only at a true boundary (UI command handler, top-level service method, or app startup).
- Empty catch blocks are forbidden everywhere.
- A catch that does not rethrow must catch a specific exception type (or a small closed set) and must handle only that expected fault.
- Broad catch (Exception) or bare catch is allowed only at a true boundary and only when it rethrows or converts the exception into a known fault type.
- Logging and continuing, or returning a default and continuing, is not an acceptable handler unless the exception is a documented expected fault.
- Async: UI code never blocks on .Result or .Wait(). Async methods are async all the way. No async void except event handlers. Long-running work is off the UI thread.
- MVVM boundaries: Views contain no business logic and no direct service/repository calls. ViewModels expose state and commands; they do not reference UI types. Dependencies are injected or resolved at the composition root.
- Disposal: Anything that implements IDisposable is disposed. Event handlers are unsubscribed when the subscriber is no longer needed.
- Public APIs of shared libraries are explicit about nullability. No public method returns null for a collection; return an empty collection instead.
- No magic strings or numbers for theme, spacing, or settings. Those live in theme dictionaries or the persistence facade.

## Tests

A plan that adds or changes observable behavior includes the corresponding tests in the same plan.  
Tests are written against the public contract (or the observable side effects).  
A change is not Done until those tests exist and pass.  
Pure logic is preferred for unit tests.

## Domain rules (enable when the first real app is added)

- Cross-host behavior checks.
- Schema consistency against a SCHEMA.md.
- Owner-column drift against files.json.
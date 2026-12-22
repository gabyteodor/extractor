# AGENTS.md - Blazor Server Project Instructions

Guidance for AI agents working in this repository. It is the Blazor Server
template adapted to what Elemental Synthesis actually uses. If a command or
convention here conflicts with the code, the code wins - report the conflict
instead of guessing.

## Project Stack & Runtime

- **Framework:** .NET 10 (`net10.0`) - Blazor Server using the classic hosting
  model: `AddServerSideBlazor()` + `MapBlazorHub()` in `Web/Program.cs`, and
  `Web/Pages/_Host.cshtml` rendered with `render-mode="ServerPrerendered"`.
  This is not the .NET 8+ per-component `InteractiveServer` render mode.
- **UI library:** native Razor + CSS + the JS module
  `Web/wwwroot/js/game-grid.js`. There is no MudBlazor, Radzen or Fluent UI.
- **Data access:** EF Core SQL Server. `ApplicationDbContext`
  (`Web/Identity/ApplicationDbContext.cs`) is registered in `Web/Program.cs`
  for ASP.NET Core Identity (accounts and activation). The Identity schema is
  created at startup with `EnsureCreated` until migrations are added. Game
  state is not stored in EF Core: each player's in-memory `GameStateService`
  is owned by `GameSessionManager` and autosaved as JSON under
  `Web/saves/{userId}.json`; no `IDbContextFactory` is registered yet.
- **Authentication:** ASP.NET Core Identity is wired up in `Web/Program.cs`:
  cookie authentication, registration, six-digit account activation and
  login/logout pages under `Web/Pages/Account`. The game and its hub require
  an authenticated user.
- **Architecture:** layered solution (`ElementalSynthesis.slnx`):
  - `Core` - pure domain model; no UI, Blazor or persistence dependencies
    (note `ImplicitUsings` is disabled here).
  - `Application` - MediatR handlers, commands and `GameStateService`.
  - `Infrastructure` - MediatR pipeline behaviors (logging, performance, error).
  - `Web` - Blazor Server UI and composition root.
  - `*.Tests` - one NUnit test project per layer (NUnit, not xUnit or bUnit).

## Build, Run & Verification Commands

Always verify changes compile before concluding a task:

- Build solution: `dotnet build ElementalSynthesis.slnx`
- Run all tests: `dotnet test ElementalSynthesis.slnx`
- Run one test project:
  `dotnet test Web.Tests/ElementalSynthesis.Web.Tests.csproj`
- After a successful build: `dotnet test ElementalSynthesis.slnx --no-build`

Notes:

- The solution is `.slnx`, not `.sln`.
- There is no `.editorconfig`, so `dotnet format --verify-no-changes` is noisy
  and not a reliable gate. Do not run repo-wide formatting; match the style of
  the surrounding code.
- Do **not** start long-running `dotnet run` or `dotnet watch` processes inside
  agent shell commands unless explicitly asked.
- The build currently emits existing nullable warnings. Do not add new ones.

## Blazor Server & SignalR Circuit Rules (Critical)

1. **Never inject a scoped `DbContext` into `.razor` components or long-lived
   circuit services.**
   A Blazor Server circuit lives for the entire user session, so a scoped context
   causes concurrency exceptions (`A second operation was started on this context
   instance...`) and stale change tracking. If EF Core work is added to the UI,
   inject `IDbContextFactory<ApplicationDbContext>` and create short-lived
   contexts per operation:
   ```csharp
   await using var db = await DbContextFactory.CreateDbContextAsync(ct);
   ```
   Game state is not stored in EF Core: read and mutate it through
   `GameStateService` / MediatR, not through a `DbContext`.
2. **Prerendering and `OnInitializedAsync`:** `_Host.cshtml` uses
   `ServerPrerendered`, so lifecycle methods run once during prerendering and
   again when the SignalR circuit starts. Keep `OnInitializedAsync` idempotent,
   and do browser/JS work in `OnAfterRenderAsync(bool firstRender)`.
   `[PersistentState]` is not used in this repo; do not assume it is available
   with the classic hosting model.
3. **Thread safety and `StateHasChanged`:** never call `StateHasChanged`
   directly from background timers, non-UI event handlers or other threads.
   Marshal to the renderer with `await InvokeAsync(StateHasChanged)`. Components
   subscribing to `GameState.Changed` currently use
   `_ = InvokeAsync(StateHasChanged)`; prefer awaiting when the handler can be
   async.
4. **JS interop:** never call `IJSRuntime` in `OnInitialized` /
   `OnInitializedAsync`. Only invoke JS in `OnAfterRenderAsync` or
   user-triggered event callbacks. `Web/Components/GameGrid.razor` is the
   reference: it imports the JS module on first render, keeps the
   `IJSObjectReference`, and catches `JSDisconnectedException` during disposal.
5. **Memory and disposal:** any component subscribing to C# events,
   `NavigationManager.LocationChanged` or timers must implement `IDisposable`
   or `IAsyncDisposable` and unsubscribe cleanly. Examples: `InfoPanel`,
   `ProductionPanel`, `Inventory`, `GameGrid`.

## Component & C# Conventions

- **Code-behind vs `@code`:** keep new `@code` blocks focused and move complex
  state or logic into `ComponentName.razor.cs`. `GameGrid.razor` (~770 lines)
  and `ProductionPanel.razor` (~465 lines) are existing outliers: don't make
  them bigger, and don't copy their size into new components.
- **Parameters:** decorate required parameters with
  `[Parameter, EditorRequired]` (see `CompoundView.razor`). Never mutate
  `[Parameter]` values inside the child; expose `EventCallback<T>` pairs such as
  `SelectedPosition` / `SelectedPositionChanged`.
- **Async:** use `async Task` for lifecycle methods and event handlers; avoid
  `async void`. Pass `CancellationToken` through service, MediatR and repository
  calls where supported.
- **C# style:** file-scoped namespaces, nullable reference types enabled, and
  primary constructors for handlers/services (the existing pattern). Avoid the
  null-forgiving operator unless justified.
- **MediatR:** the UI dispatches commands through `IMediator`; handlers live in
  `Application/Handlers`. Pipeline order is Logging -> Performance -> Error ->
  handler (see `Web/Program.cs`).

## Agent Workflow Guidelines

- **Minimal diffs:** only modify files directly relevant to the task; do not
  reformat unrelated files.
- **Ignore build output:** never edit `bin/`, `obj/`, or the stray
  `ElementalSynthesis.Web/` and `ElementalSynthesis.Infrastructure/` directories
  (they contain only build artifacts).
- **Configuration and secrets:** never add connection strings, API keys or
  secrets to `appsettings.json` or `.razor` files. The existing local SQL
  Express connection string in `Web/appsettings.Development.json` is
  local-only; use User Secrets or environment variables for anything real.
- **UI consistency:** reuse existing components in `Web/Components` before
  creating new UI primitives. There is no `Components/Shared/` directory.
- **Tests:** add NUnit tests to the matching `*.Tests` project. Follow the
  existing naming style (`[Method]_[Scenario]_[ExpectedResult]`).
- **Documentation:** `GAME_SPEC.md` is the product specification and single
  source of truth; `components_details.md` describes components, and
  `IMPLEMENTATION_PLAN.md` tracks the plan. Treat `FINAL_SUMMARY.md` and the
  status files as historical. If a document conflicts with the code, report the
  conflict instead of silently following the document.

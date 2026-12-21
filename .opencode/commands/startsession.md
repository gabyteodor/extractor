---
description: Load project context and plan before implementing
---

Start an implementation session.

Requested task: $ARGUMENTS

Before writing any code, gather context:

1. **Project instructions**
   - Read `AGENTS.md` and follow it.
   - Keep in mind the stack: .NET 10 Blazor Server (classic hosting model), NUnit tests, layered solution (`Core`, `Application`, `Infrastructure`, `Web`, `*.Tests`).
   - Keep in mind the Blazor Server circuit rules: never inject a scoped `DbContext` into components, use `IDbContextFactory` for EF work, no JS interop before `OnAfterRenderAsync`, marshal `StateHasChanged`, and dispose event subscriptions.

2. **Spec and documentation**
   - Read `GAME_SPEC.md`; it is the product source of truth. Focus on the sections relevant to the task.
   - Read `components_details.md` and `IMPLEMENTATION_PLAN.md` for the current component and plan state.
   - If a document conflicts with the code, report the conflict instead of silently following the document.

3. **Working tree and history**
   - Run `git status`, `git branch --show-current`, `git log --oneline -10` and `git diff`.
   - Treat unfamiliar uncommitted changes as the user's work: understand them before touching anything. Never discard or overwrite unrelated changes.

4. **Codebase map**
   - Inspect the solution layout and locate the files, components and tests relevant to the task with search/grep.
   - Read the closest existing implementation and its tests. Reuse existing components and patterns before creating new ones.
   - Identify where the relevant state lives (`GameStateService`, MediatR handlers, in-memory game state, save/load, etc.).

5. **Baseline**
   - Run `dotnet build ElementalSynthesis.slnx` and then `dotnet test ElementalSynthesis.slnx --no-build`.
   - Record any pre-existing failures or warnings. Do not fix unrelated ones.

Then report a short context summary:

- **Task** - what is being implemented
- **Spec rules** - relevant requirements and constraints
- **Files** - the main files to change and the tests to extend
- **Plan** - ordered implementation steps
- **Risks / open questions** - anything ambiguous or conflicting

If anything is ambiguous, conflicting or missing, ask before implementing. Otherwise proceed with the plan, keeping diffs minimal and adding NUnit tests to the matching `*.Tests` project.

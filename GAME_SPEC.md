## 20. Clean Coding Standards

**Purpose:** Maintain code quality, consistency, and readability across all project files. Following these standards ensures maintainability and facilitates collaboration.

### 20.1 General Conventions
- **Naming Conventions:**
  - Classes/Interfaces: PascalCase (e.g., GameState, IAtomFactory)
  - Methods/Properties: PascalCase (e.g., CalculateMoney(), GridSize)
  - Parameters/Locals: camelCase (e.g., gridSize, componentTypeId)
  - Constants: UPPER_SNAKE_CASE (e.g., MAX_ELECTRONS_PER_AREA)
  - Enum values: PascalCase (e.g., ComponentState.Idle)
- **File Naming:** Match class name exactly (e.g., Atom.cs, AtomFactory.cs)
- **Namespace:** ElementalSynthesis.[Layer] (e.g., ElementalSynthesis.Core, ElementalSynthesis.Application)
- **Using Directives:** Keep minimal; qualify types from other namespaces explicitly when ambiguity exists

### 20.2 Code Organization
- **One Public Type Per File:** Each public class/interface/enum should have its own file. Private helper classes can be grouped in utility files with descriptive names.
- **Region Usage:** Use #region to organize large files, but keep regions shallow (max 50 lines). Use descriptive naming: #region Constructor, #region Public Methods.
- **File Header:** Include a small header comment for each file:
  `csharp
  // File: Atom.cs
  // Purpose: Defines the Atom type and electron area logic.
  // Part of: Elemental Synthesis - Game Specification
  `
- **Maximum File Size:** Keep files under 200 lines when possible. Refactor when exceeding this limit.

### 20.3 Comments and Documentation
- **XML Documentation:** Include <summary> on all public methods, properties, and constructors. Example:
  `csharp
  /// <summary>
  /// Calculates the money value of an atom.
  /// </summary>
  /// <param name= atom>The atom to calculate value for.</param>
  /// <returns>Money value.</returns>
  public double CalculateMoney(Atom atom) { ... }
  `
- **Inline Comments:** Use sparingly. Prefer self-documenting code with descriptive variable/function names. If an inline comment is needed, keep it on the same line or start with a capital letter followed by a period.
- **Spec References:** For complex logic matching the spec, include a comment referencing the spec section: // Implements Section 4.2: Atom Accelerator probability distribution.

### 20.4 Error Handling
- **Result Types:** Use result objects or exceptions appropriately. For expected flow conditions (e.g., no valid links), return a result object rather than throwing.
- **Error Messages:** Include contextual information (component type, grid position, etc.) in exception messages.
- **Null Checks:** Validate input parameters early. Use ArgumentNullException with parameter name for public APIs.
- **Failure States:** Game components should transition to Error state rather than throwing unhandled exceptions during normal gameplay.

### 20.5 Testing Standards
- **Test Naming:** [MethodName]_[Scenario]_[ExpectedResult] (e.g., CalculateMoney_Atom1_ReturnsValue)
- **Test Data:** Use fictional elements from Section 2, never real chemistry.
- **Test Coverage:** Aim for 100% coverage of spec-defined behaviors. Each milestone (M1-M16) should have corresponding tests.
- **Test Fixtures:** Live in respective test projects; never in the main project.

### 20.6 MediatR Usage (Per Spec Section 14)
- **Request/Response Pattern:** All user actions dispatched as IRequest<TResponse> or IRequest.
- **Handler Signature:** Handle(TRequest request, CancellationToken cancellationToken).
- **Pipeline Behaviors:** Register LoggingPipelineBehavior, ErrorLoggingPipelineBehavior, and PerformancePipelineBehavior (optional) in the application composition root.
- **Behavior Order:** Logging (outermost) ? Performance ? Error ? Handler (innermost).
- **No Service Locator:** Inject required services via constructor injection, not IMediator.GetCurrentService().

### 20.8 Blazor Component Standards (Web Project)
- **Component Naming:** ComponentName.razor (e.g., Grid.razor, TechTree.razor).
- **Parameter Binding:** Use [Parameter] with SupplyParameter = true for required parameters where appropriate.
- **Error Handling:** Display user-friendly error messages; log technical details to console.
- **State Management:** Derive UI state from the application model; avoid duplicating game state in the UI layer.

### 20.8 JSON Serialization (Spec: Section 16 & 19)
- **Consistent Naming:** Use camelCase in JSON output matching the spec data structures.
- **Preserve Order:** Use System.Text.Json with JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase } or match the exact JSON structure from the spec.
- **Null Handling:** Include null fields as null (not omitted) to maintain spec compatibility unless otherwise specified.
- **Config File Format:** The web configurator JSON (game-config.json) should use the structure defined in Section 19 with consistent key naming.

### 20.8 Version Control & Git
- **Commit Messages:** Use descriptive present tense: Add AA probability calculation, Fix CF overlap detection, not fixed bug or WIP.
- **Branch Naming:** eature/description, ug/fix-name, hotfix/critical.
- **Pull Request Template:** Include spec section references, test coverage status, and risk assessment.
- **Tagging:** Version milestones as 1.0-M1, 1.0-M2, etc., matching the spec milestones.

### 20.9 Violation Protocol
- **Code reviews should flag deviations from these standards.** Critical violations (naming, file structure) block merge; minor style issues can be addressed in follow-up commits.

### 20.10 SOLID Principles
- **Single Responsibility Principle (SRP):** A class should have only one reason to change. No class should know about every other class in the system. Game logic, UI logic, and data persistence should be in separate layers/classes.
- **Open/Closed Principle (OCP):** Classes should be open for extension but closed for modification. Add new functionality by adding new classes/interfaces rather than modifying existing core classes. Use the extension methods pattern or visitor pattern if needed.
- **Liskov Substitution Principle (LSP):** Subtypes must be substitutable for their base types without altering the correctness of the program. Interfaces like `IComponent` should be implementable by any component type without breaking existing code.
- **Interface Segregation Principle (ISP):** No client should be forced to depend on methods it does not use. Split large interfaces into smaller, specific ones (e.g., separate `IElectronProvider` from `IAtomProvider`).
- **Dependency Inversion Principle (DIP):** Depend on abstractions, not concretions. Use interface injection and constructor injection rather than static references or direct class instantiation. The `Web → Application → Infrastructure → Core` dependency flow in the spec already follows DIP.

---

### 21. Selection Mode (Rectangle Area Selection)

**Purpose:** Allow the player to select multiple components and their connections within a rectangular area of the grid, with a visual indicator showing what is selected.

#### 21.1 Activation
- Click the **□ Selection mode** button in the grid controls, or press **`S`** to toggle selection mode on/off.
- A selected toggle button (blue) indicates selection mode is active.

#### 21.2 Selecting an Area
- **Drag on empty canvas** to draw a translucent blue rectangle; release to select every component whose cell lies inside the rectangle.
- **Click a component** to toggle it individually in/out of the selection.
- Rectangle corners are snapped to whole grid cells and work in any order (top-left→bottom-right or bottom-right→top-left).

#### 21.3 What Gets Selected
- All **components** inside the rectangle become selected.
- All **connections** whose **both endpoints** are selected components become selected.
- Connections with only one endpoint selected are not selected.

#### 21.4 Visual Indicators
- A translucent blue rectangle outline follows the pointer while dragging.
- Each selected component shows an **orange ring** and a translucent blue fill overlay.
- Each selected connection draws in blue.
- The grid hint shows the count: `N component(s) and M connection(s) selected`.
- All selection indicators scale with the zoom level.

#### 21.5 Actions on Selection
- **Delete / Backspace** removes every selected component and all connections touching them, then clears the selection. Locked components are skipped and remain on the grid.
- **Escape** clears the selection and exits selection mode.
- Entering selection mode cancels any active component placement and deselects any single component or connector.
- Selecting a toolbox component while in selection mode exits selection mode.

#### 21.6 Scaling
- Selection rectangles, rings, and strokes scale with the canvas zoom level so they remain proportional to grid cells at all 5 zoom levels.

---

### 22. Component Lock

**Purpose:** Prevent accidental movement or deletion of a placed component.

#### 22.1 Lock State
- Every `Component` has an `IsLocked` boolean (default `false`).
- A locked component cannot be moved: `MoveComponentHandler` rejects the move with an error containing "locked".
- A locked component cannot be deleted: `RemoveComponentHandler` rejects the deletion with an error containing "locked".

#### 22.2 Visual Indicator
- Locked components display a lock indicator in the bottom-right corner of their cell on the canvas.
- The indicator is drawn in amber and scales with the zoom level.

#### 22.3 Toggling
- Press `L` with a component selected to toggle its lock state.
- Press `L` with multiple components selected (area selection) to toggle their lock state together:
  - If all are unlocked, all become locked.
  - If all are locked, all become unlocked.
  - If mixed, all become locked.
- Toggling updates the canvas immediately.

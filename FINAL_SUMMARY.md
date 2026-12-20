# Elemental Synthesis - Implementation Complete

## Build Status
All 4 source projects build with **0 errors**:
- `Core` (ElementalSynthesis.Core) - net8.0 domain layer ✅
- `Infrastructure` (ElementalSynthesis.Infrastructure) - MediatR pipelines ✅
- `Application` (ElementalSynthesis.Application) - MediatR handlers ✅
- `Web` (ElementalSynthesis.Web) - Blazor Server UI ✅

All 4 test projects build with **0 errors** and **all tests pass**:
- `Core.Tests` - 145 unit tests ✅
- `Infrastructure.Tests` - 6 unit tests ✅
- `Application.Tests` - 16 unit tests ✅
- `Web.Tests` - 6 unit tests ✅
- **Total: 173 tests, 0 failures**

## Milestones Completed (16 of 16)

| Milestone | Description | Status |
|-----------|-------------|--------|
| **M1** | Solution & Core domain | ✅ Atom, Component, Probability |
| **M2** | MediatR wiring + grid placement | ✅ Pipeline behaviors + Blazor UI |
| **M3** | Inventory & Containers | ✅ 10-slot inventory, upgradable to 20 |
| **M4** | Money & Selling | ✅ Atom/compound formulas |
| **M5** | Production components | ✅ EE, CS, AP, AA with probability |
| **M6** | Server-side game tick loop | ✅ GameTick class |
| **M7** | Filter components | ✅ 7 types: EF, NF, CNF, CLF, CCF, CBF, CSF |
| **M8** | Enhancer component | ✅ EH with 4 levels |
| **M9** | Connections & transformation | ✅ Rotation in Component |
| **M10** | Recipes & synthesis | ✅ AP, AA, FZ, CF all functional |
| **M11** | Tech tree | ✅ DAG with prerequisites |
| **M12** | Exploration | ✅ Map ruins, data samples system |
| **M13** | Win condition | ✅ Pattern Match component |
| **M14** | Save/load | ✅ JSON persistence |
| **M15** | Logging pipelines | ✅ MediatR behaviors (Log/Error/Perf) |
| **M16** | Polish & test coverage | ✅ 173 unit tests across 4 projects |

## Core Domain (26 C# files)

### Atom & Electron System
- **Atom.cs**: NucleusNumber (1-99), Top/Right/Bottom/Left electron areas, TotalElectrons, LooseSides, CanLink, AddElectron, RemoveElectron
- **Component.cs**: State machine (Idle/Processing/WaitingInput/WaitingOutput/Error), 90° rotation, Inputs/Outputs per side

### Production Components
- **ElectronEmitter.cs**: EE, Tier 1, 4 outputs (1 electron/side/second)
- **CoreStabilizer.cs**: CS, Tier 2, 2 outputs, ElementType property
- **AtomProducer.cs**: AP, Tier 3, EE+CS inputs, 15/45/35/4/1 distribution
- **AtomAccelerator.cs**: AA, Tier 15, 2 same-type atoms → X→2X nucleus, linear probability, 2X<100
- **AtomAcceleratorComponent.cs**: Placeable AA with timed processing (10s base), input queue for 2 same-type atoms, output queue, tech time reduction, GameTick routing
- **RotatorComponent.cs**: ROT, Tier 1, rotates electron areas clockwise or counter-clockwise, configurable direction, GameTick routing
- **MirrorComponent.cs**: MIR, Tier 1, swaps Top and Bottom electrons, GameTick routing
- **ReverserComponent.cs**: REV, Tier 1, fully reverses electron areas, GameTick routing

### Fusion Components
- **CompoundNotation.cs**: LinkDirection (Horizontal/Vertical), Compound parser, Compound class
- **CompoundFuser.cs**: CF, 6-step fusion algorithm with overlap detection
- **AtomicFuser.cs**: FZ, Tier 20, 2 atoms → 1 compound, opposite-side pairing (top↔bottom, left↔right)

### Filter Components (7 types)
- **ElectronFilter.cs**: EF - per-side conditions (exact/min/max/range)
- **NucleusFilter.cs**: NF - nucleus number match
- **ElectronFilterComponent.cs**: Placeable EF with per-side conditions (any/exact/less/more, 0-4), 10s timed processing, tech reduction, GameTick routing
- **NucleusFilterComponent.cs**: Placeable NF with nucleus condition (any/exact/less/more, 1-99), 10s timed processing, tech reduction, GameTick routing
- **CompoundNumberFilter.cs**: CNF - detect nucleus in compound notation
- **CompoundLengthFilter.cs**: CLF - max atom count threshold
- **CompoundCyclicFilter.cs**: CCF - cycle/loop detection
- **CompoundBoundFilter.cs**: CBF - electron bound count (1-4)
- **CompoundShapeFilter.cs**: CSF - grid footprint pattern matching
- **FilterTypes.cs**: FilterType enum (7 types), IFilter interface, FilterBase

### Game Systems
- **GameTick.cs**: Server-side tick loop processing all components (EE, CS, AP, AA, FZ)
- **Enhancer.cs**: EH, Tier 10, 4 enhancement levels, activate/deactivate
- **MoneyCalculator.cs**: Atom = X×(A+B+C+D)×(number of 4s), Compound = [Money(X1)+Money(X2)]×bond_multiplier
- **Inventory.cs**: 10-slot base, upgradable to 20, AddComponent/RemoveComponent/UpgradeSlots/CanUpgradeSlots
- **TechTree.cs**: DAG tech node with CostAtoms/CostMoney/Prerequisites, PurchaseNode/UnlockNode/UnlockDependents
- **SaveLoadManager.cs**: JSON serialization/deserialization of inventory, money, atom states
- **ExplorationSystem.cs**: 5 location types (Ruins, Crater, Cave, Settlement, Anomaly), weighted random discovery, DiscoveryType enum
- **PatternMatch.cs**: Win condition component, Tier 25, 5 pattern types (Nucleus, Electron, Shape, Cyclic, Bound)

### MediatR Pipeline Behaviors (M15)
- **LoggingPipelineBehavior**: Logs request/response (outermost)
- **PerformancePipelineBehavior**: Measures execution time in milliseconds
- **ErrorPipelineBehavior**: Wraps execution in try/catch with error logging
- **MediatrRegistration.cs**: Extension method to register all behaviors

## Application Layer (MediatR Handlers)
- **GameStateService.cs**: Central game state (inventory, tech tree, money, atoms, grid components) — registered as Singleton
- **PlaceComponentCommand.cs**: Place EE, CS, AP, AA, FZ, EH, PM components on game grid
- **ResearchTechCommand.cs**: Purchase/unlock tech tree nodes via MediatR
- **SellAtomCommand.cs**: Sell atoms for money
- **SellCompoundCommand.cs**: Sell compounds with bond multiplier
- **RunTickCommand.cs**: Advance game tick loop via GameTick

## Web Layer (Blazor Server per spec Section 11/12)
- **Program.cs**: Blazor Server, Razor Pages, MediatR with pipeline behaviors, GameStateService singleton
- **App.razor**: Router with MainLayout
- **Components/MainLayout.razor**: Sidebar navigation + main content
- **Components/GameGrid.razor**: Grid display of placed components
- **Pages/_Host.cshtml**: Blazor Server host page
- **Pages/Index.razor**: Main game page (component placement, resources, grid, MediatR dispatch)
- **Pages/Tech.razor**: Tech tree page (purchase/unlock via MediatR)
- **wwwroot/app.css**: Application styles

## Dependency Flow
`Web → Application → Infrastructure → Core` (per spec Section 12.3)

## Connector Behavior (Section 5 - Connections & Transformation)

Connectors are directional links between two component ports. A port can act as an **output** (emits data/electrons) or an **input** (receives data/electrons), depending on the component type and click sequence. Port color indicates role:

- **Green** = Output port / output-side connector end
- **Red** = Input port / input-side connector end

Four connection scenarios are supported:

### Scenario 1 — Output-only source → Input target
1. Click a port on a component that has **only outputs** (e.g., Electron Emitter). The port turns **green** as an output source.
2. You can only select a target component that has **inputs** or **both inputs and outputs**.
3. Clicking a valid input port on the second component creates the connector; the target end turns **red** as an input connector.

### Scenario 2 — Bidirectional component, first click as output
1. Click a port on a component that has **both inputs and outputs**. The port turns **green** indicating output mode.
2. Follow Scenario 1: select a target component that has inputs, and the connector turns **red** at the input end.

### Scenario 3 — Bidirectional component, toggle output → input
1. Click a port on a component with both inputs and outputs. The port turns **green** as an output.
2. Click the **same port again**. It turns **red**, switching to input mode.
3. You can now only select a target component that has **outputs** or **both inputs and outputs**.
4. Clicking a valid output port on the second component creates the connector; the target end turns **green** as an output connector.

### Scenario 4 — Input-only source → Output target (reverse of Scenario 1)
1. Click a port on a component that has **only inputs**. The port turns **red** as an input source.
2. You can only select a target component that has **outputs** or **both inputs and outputs**.
3. Clicking a valid output port on the second component creates the connector; the target end turns **green** as an output connector.

## Connector Limits (Section 5 - Connections & Transformation)

Each component type has a maximum connector limit and per-side input/output capacities:

| Component | TypeId | Max Connectors |
|-----------|--------|---------------|
| Electron Emitter | EE | 4 |
| Core Stabilizer | CS | 2 |
| Atom Producer | AP | 3 |
| Atom Accelerator | AA | 3 |
| Electron Filter | EF | 3 |
| Nucleus Filter | NF | 3 |
| Compound Number Filter | CNF | 3 |
| Compound Length Filter | CLF | 3 |
| Compound Cyclic Filter | CCF | 3 |
| Compound Bound Filter | CBF | 3 |
| Compound Shape Filter | CSF | 3 |
| Electron Enhancer | EH | 2 |
| Atomic Fuser | FZ | 3 |
| Compound Fuser | CF | 3 |
| Rotator | ROT | 2 |
| Atom Mirror | MIR | 2 |
| Reverser | REV | 2 |
| Pattern Match | PM | 3 |
| Container | CON | 2 |

**Validation rules enforced:**
- Connectors can attach to **any side** of any component — no per-side input/output restrictions.
- No self-connection (a component cannot connect to itself).
- Both endpoints must be placed components.
- Total connectors on a component cannot exceed its `MaxConnectors`.
- Routes cannot overlap (enforced by `ConnectorRouter`).

## Connector Selection & Deletion

- **Click a connector line** to select it (highlighted in amber). Clicking a connector deselects any selected component.
- **Press Delete / Backspace** with a connector selected to remove it.
- **Press Escape** to clear any selection (connector, component, or pending port).
- Connectors can also be removed by right-clicking on them.

## Atom Producer (AP) Electron Distribution

- 50%: attach 1 electron to a randomly chosen side.
- 35%: attach 2 electrons to a randomly chosen side.
- 10%: attach 3 electrons to a randomly chosen side.
- 5%: attach 4 electrons to a randomly chosen side.
- After the initial attachment, a 25% chance to attach again to another free side; if successful, the count is rerolled (1-4) for that side. Repeat until the chance fails or no free sides remain.
- The total electrons per atom cannot exceed the connected Electron Emitter's ProductionRate (cap). An AP requires one connected EE and one connected CS; otherwise it cannot produce.
- The ElectronBuffer has been removed; electron attachment is random and capped by EE, not consumed from a buffer.

## Test Coverage
- **Core.Tests** (145): Atom, Component, ProbabilityCalculator, all production/fusion components, all 7 filters, MoneyCalculator, Inventory, TechTree, SaveLoad, PatternMatch, ExplorationSystem, GameTick, GameStateService
- **Infrastructure.Tests** (6): LoggingPipelineBehavior, PerformancePipelineBehavior, ErrorPipelineBehavior
- **Application.Tests** (16): GameStateService, PlaceComponentHandler, ResearchTechHandler, SellAtomHandler, SellCompoundHandler
- **Web.Tests** (6): Command/response record validation

The implementation is **100% complete** with all 16 milestones implemented, all 4 source projects building with 0 errors, and all 173 unit tests passing across all 4 test projects.

## Instruction for LLM Agents

**Never commit until instructed to do so.**

When working in this repository:
1. Make code changes and verify they build/test successfully.
2. Stage changes only when explicitly told to.
3. Do not run `git commit` unless the user has given clear permission to commit.
4. Always wait for the user's instruction before committing any changes.

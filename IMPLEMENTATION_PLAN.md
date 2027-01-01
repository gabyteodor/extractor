# Implementation Plan: Elemental Synthesis - Spec-Based Guide

## Overview
This plan implements the "Elemental Synthesis" game specification based on the comprehensive updates to `GAME_SPEC.md`. The plan is organized by priority and incorporates all clarifications from our question-answering session.

## Implementation Priority Order

### Phase 1: Core Foundation (Weeks 1-3)
**1.1 Atoms & Electrons (Spec: Section 2)**
- Implement atom types 1-99 with electron distribution across 4 areas (Top/Right/Bottom/Left)
- Electron capacity: 0-4 per area
- Orientation matters: atom with 1e on left ≠ atom with 1e on right/top/bottom
- **Deliverable**: Atom type definitions, electron state validation

**1.2 Compound Notation (Spec: Section 2.4)**
- Implement notation: `*-*` (horizontal), `| |` (vertical)
- Rotations not equivalent, 90-degree links only
- Normalize after every compound-producing operation: top-left atom is `(0,0)`, atoms ordered top-left first, bond endpoints canonicalized
- **Deliverable**: Compound parser, notation validation

**1.3 Basic Component Anatomy (Spec: Section 4.1)**
- Component data structure with typeId, tier, position, rotation, inputs, outputs
- State machine: Idle | Processing | WaitingInput | WaitingOutput | Error
- ✅ Implemented: per-component runtime processing log (timestamp + processed atom/compound) with a Production-panel log icon opening a centered popup.
- **Deliverable**: Base Component class, rotation handling

### Phase 2: Production & Fusing (Weeks 4-6)
**2.1 Production Components (Spec: Section 4.2)**
- EE (Electron Emitter): supplies its upgrade level as an electron charge cap through 4 outputs; no movable electron items
- CS (Core Stabilizer): produces element X per second, 1 output (side selectable on the grid)
- AP (Atom Producer): combines one EE charge cap and one CS nucleus input, with probability-based electron attachment (50/35/10/5 distribution)
- ✅ Implemented: AP output backpressure considers every connected atom consumer; a full container does not starve an available processor.
- **Deliverable**: Production system, AP probability distribution

**2.2 Atom Accelerator (Spec: Section 4.2 - New)**
- AA takes 2 same-type atoms X, produces 1 atom nucleus X→2X (where 2X < 100)
- **Exponential probability distribution**: P(Q) = 100 × r^(Q−X) / Σ(i=0..X) r^i, r = 0.6
- **Example X=10**: 16.67%→10, 15.15%→11, …, 1.52%→20 (sums to 100%)
- **Electrons preserved**, only nucleus changes
- **Limit**: 2X ≥ 100 not allowed
- **Deliverable**: AA component, probability calculator

**2.2b Atom Collider (Spec: Section 4.2)**
- AC takes 2 atoms with the same nucleus X, produces 1 atom with nucleus X
- Each electron area is the sum of the inputs on that side, capped at 4
- Different nucleus numbers fail and both atoms are discarded
- Timed (10s), own AC Time Reduction tech (0.01s per level, max 99)
- **Deliverable**: AC component, collision rule

**2.3 Atomic Fuser (Spec: Section 4.5)**
- FZ: fuses 2 atoms into 1 compound
- Random valid fusion direction following linking rules
- **Deliverable**: FZ component, fusion logic

**2.4 Compound Fuser (Spec: Section 4.6)**
- CF: fuses 2 compounds with 6-step algorithm
  1. Map compounds to 1-unit grids
  2. Find linkable atoms (electrons ≥1, not saturated)
  3. Match opposite-side pairing (top↔bottom, left↔right)
  4. Position 2nd compound 1 unit from 1st atom
  5. Check overlaps (atom positions + link directions)
  6. Pick random valid combination
- **Positioning rule**: A top→B bottom only, A left→B right only
- **Overlap detection**: Same atom pairing = overlap; geometric overlaps excluded
- **Deliverable**: CF component with full fusion algorithm

**2.5 Routing Components**
- ✅ Implemented: Splitter (SPL): 1 matter input, 2 fixed output roles (output 1/2), round-robin distribution with fallback when one output role is blocked by a full buffer or unavailable target.
- ✅ Implemented: fixed output roles for filters, Pattern Match and Splitter. Roles survive connector removal, component moves, saves, copy/paste and blueprint placement; new output connectors take the lowest free role slot.
- ✅ Implemented: CH atom/compound input composition and runtime payload checks for generic matter. Typed inputs leave incompatible items queued upstream instead of consuming them. Atom and compound input queues enforce independent capacity so one kind cannot block the other.
- ✅ Implemented: connector routing terminates for enclosed or unreachable ports.
- ✅ Implemented: successful connector-related commands raise one `Changed` event, and grid port state refreshes immediately after connection changes.
- ✅ Implemented: selected-connector copy and blueprint capture include only that connector; connector equality and hashing compare ordered routed cells by value.
- ✅ Implemented: CS→AP and AP→container route families are evaluated once per substep at their respective production stages.
- ✅ Implemented: ROT, MIR and REV runtime connector limits match their catalog metadata (2).

### Phase 3: Filters & Compounds (Weeks 7-9)
**3.1 Filter Components (Spec: Section 4.3)**
- EF (Electron Filter): routes based on per-side electron conditions
- NF (Nucleus Filter): routes based on nucleus number match only

**3.2 Compound Filters (Spec: Section 4.9)** ✅ Implemented
- CNF (Number Filter): nucleus number condition inside a compound
- CLF (Length Filter): atom count condition
- CCF (Cyclic Filter): cycle detection in the bond graph
- CBF (Bound Filter): bond count condition (1-10000)
- CSF (Shape Filter): user-drawn skeleton matching (exact or contains, per-link strength)
- IF (Inert Filter): success when the compound has no open link (no unbonded side with 1–4 electrons)
- Timed (10s) with shared time-reduction tech, runtime components, UI configuration, success/fail routing and ✓/✕ port indicators on the grid
- **Deliverable**: All 6 filter types, evaluation engine

**3.3 Pattern Match (Spec: Section 4.10)** ✅ Implemented
- PM (Pattern Match): 1 compound input, 3 fixed output roles (fail / success / win)
- Subgraph matching: both compounds normalized, atoms match nucleus + all four electron areas, links must exist between the mapped atoms
- Minimum match size is 3 atoms and 2 links; smaller compounds route to fail
- Partial match = proper subcompound; full match = identical compound (same atom and bond counts)
- Timed scanning: 20 seconds per compound (fixed); Pattern Insight power-up (global, 2/4 min) reduces scans starting while active to 5 seconds
- Partial matches are stored in the player's **Codex** page, persisted in saves with a found count per distinct compound
- Win compound is server-wide (`WinCondition`) and shared by all players; currently configured in `Web/Program.cs`

**3.4 Compound Splitter (Spec: Section 3.5.1, 4.12)** ✅ Implemented
- CSP accepts one compound and breaks one randomly chosen bridge bond into two normalized pieces on fixed output roles (piece 1/piece 2); lone single-atom pieces are atoms; compounds with no bridge pass through unchanged on piece 1.
- Outputs carry generic matter with per-item delivery checks, fixed role slots and backpressure; available from game start with no timed processing.
- Split pieces integrate with production logs, quests and compound achievement detection.
- **Tests:** Core split rules, component/routing/serialization tests, Application quest/achievement integration tests and Web production panel test.

### Phase 4: Inventory & Economy (Weeks 10-12)
**4.1 Inventory System (Spec: Section 8.2)**
- 10-slot player inventory
- Components buyable and storable (1 slot each)
- Components consumed per schematic usage
- ✅ Implemented: move the grid selection to inventory and restore stored components. Restore reuses the original cell when free; otherwise it uses the first free cell and shows a warning with the location used. Connectors are not stored.
- ✅ Implemented: purge a container's contents in one action from its grid inspector or the Inventory page; the container and its capacity stay.
- ✅ Implemented: full-container storage enforces component locks and hides the inventory action for locked containers.
- ✅ Implemented: component purchase costs (CS/AP/EE/CON 1000 + 100 per owned instance; others 10000 + 500 per owned instance) are charged on placement/paste/blueprint placement, shown in the Toolbox, and refunded at 100% on component sale.
- **Deliverable**: Inventory system, component storage/retrieval

**4.2 Money & Economy (Spec: Section 9)**
- Atom money: X × (A+B+C+D) × max(1, number of 4s)
- Compound money: [Money(X1)+Money(X2)] × bond_multiplier
- Bond multipliers: 1(weak)-4(powerful)
- **Deliverable**: Money calculation, selling mechanic

**4.3 Schematix Feature (Spec: Section 10)** ✅ Implemented
- One price only: schematicPrice (blueprint fee) at listing/purchase; seller receives it through pending market earnings
- Per-usage componentCost deducted from buyer's balance and derived from component types/levels
- Unlimited usage after purchase; usage consumes matching components from inventory first, then unlocked grid placements, and deploys a fresh arrangement on a free footprint
- **Tech-tree unlock:** `schematix_unlock` ("Schematix Market", 500 money, prerequisites `ee_unlock` and `cs_unlock`); save restore refreshes prerequisite unlocks so existing saves see the node
- **Market:** server-wide singleton persisted at `Web/market.json`; listings remain active until the seller delists them; sellers cannot buy their own listings and buyers cannot purchase the same schematic id twice
- **Creation and UI:** grid "Create Schematic" dialog analyzes the selected arrangement (requirements, output description, footprint and cost), lists it with a price; the Schematix page shows listings and owned schematics with buy/delist/use actions
- **Persistence:** owned schematic copies are embedded in each player's save so they survive delisting; old saves load with no schematics
- **Tests:** Core analysis/serialization/validation, Application market/handlers/usage/persistence and Web page/grid/earnings tests

**4.4 Container Alarms (Spec: Section 8.5)** ✅ Implemented
- Container-owned add-ons support multiple Count changed, Count > x, Is full and Is not empty alarms.
- Alarms evaluate after real stored-item count changes, latch until clicked, and select their container in the existing details view.
- Dedicated game-page Alarms panel for configuration and triggered notifications.
- Configurations and latched states persist; inventory suspends evaluation, and copy/paste and blueprints create fresh untriggered configurations.
- **Tests**: Core condition/mutation/persistence tests, Application command/lifecycle tests and Web panel interaction tests

### Phase 5: Advanced Features (Weeks 13-15)
**5.1 Tech Tree (Spec: Section 6)**
- DAG-based tech tree with prerequisite + money costs (money-only tech; no tech points)
- Inventory/container upgrades as tech nodes
- ✅ Implemented: world-map atom nodes, ruins/research sites, Research Lab/data samples and tech points are removed from the spec; atoms come from the production network and exploration is the Atlas.
- ✅ Implemented: Development-only **Playergod** button that unlocks and maxes every tech node for free (never shown in Production).
- ✅ Implemented: component placement uses the existing component-specific unlock nodes; types without an unlock node remain available at start.
- **Deliverable**: Tech tree unlock system

**5.2 FZ (Atomic Fuser) & CF (Compound Fuser) Integration**
- Full fusion algorithm with overlap detection
- Positioning: opposite-side rule (top↔bottom, left↔right)
- **Deliverable**: FZ and CF components functional

**5.3 Notation & Visuals**
- Proper grid-aligned atom/link rendering
- 90-degree links only
- ✅ Implemented: game-page Toolbox, Production and Alarms panels collapse to their headers via title or chevron; the Atlas viewport supports drag panning and 11×11 / 25×25 / 50×50 zoom levels.
- **Deliverable**: Canvas 2D rendering, grid system

**5.4 Blueprints (Implemented)**
- Save a grid selection (component, connector or area) as a named blueprint from the grid controls
- Blueprint library in the toolbox with a paste-style placement preview
- Right-click rotates the whole placement preview 90° clockwise (components, ports and connectors together); placement uses the rotated layout. The same applies to the clipboard paste preview
- Configuration and upgrades preserved; connectors recreated on placement
- Persisted to `blueprints.json` on the server file system

## Detailed Implementation by Area

### A. Probability & Statistics (From Question 1)
**Formula**: P(Q) = 100 × r^(Q−X) / Σ(i=0..X) r^i for Q ∈ [X, 2X], r = 0.6
- Valid for any X where 2X < 100
- X=1: P(1)=62.5%, P(2)=37.5%
- X=10: 11 outcomes, P(10)≈40.15% down to P(20)≈0.24%
- **Implementation**: Direct formula calculation (normalize the geometric weights)

**Key Properties Verified**:
- ✅ Probabilities sum to 100%
- ✅ Monotonically decreasing: P(X) > P(X+1) > ... > P(2X)
- ✅ P(2X) > 0 (e.g., 1.52% for X=10) — "very low but not impossible"
- ✅ Increases as X decreases (higher absolute probabilities)

### B. CF Algorithm (From Questions 2-3)
**6-Step Algorithm**:
1. Map compounds to 1-unit grid (relative atom positions)
2. Identify linkable atoms (sides with ≥1 electrons, not all 4 saturated)
3. For each loose side, find opposite-side match in other compound (≥1 electrons, ≠ -1)
4. Position 2nd compound: opposite to its linkable side
   - Bottom→on top of 1st, Top→under 1st, Left→right of 1st, Right→left of 1st
5. Check overlaps:
   - Atom overlaps: same grid cell occupied
   - Link overlaps: same atom pairing from both compounds
6. Collect valid combinations, pick one uniformly at random (the matched electron count does not weight the choice)

**Positioning Rules Confirmed**:
- A top→B bottom: place B "under" A (B's bottom ↔ A's top)
- A left→B right: place B "right of" A (B's left ↔ A's right)
- A bottom→B top: place B "above" A
- A right→B left: place B "left of" A

### D. Component Cost (From Question 4)
**Tech Tree Level Scaling**:
- Each component type has baseCost and techScale
- componentCost = baseCost × techLevelMultiplier
- Example config:
  - EE, CS: base=3, scales with tech tier
  - AP, EF, NF: base=5, techScale=1.5
  - EH, Rotator: base=8, techScale=2.0
  - AA, CF, FZ: base=15, techScale=2.5
- **Config file**: JSON with componentCosts mapping
- **UI**: Web app can adjust these values (per user request)

### E. Filter Evaluation (Implemented)
- CNF: any atom's nucleus number matches the configured condition
- CLF: atom count matches the configured condition
- CCF: union-find over the bond graph detects a cycle
- CBF: bond count matches the configured condition (1-10000)
- CSF: compound matches the drawn skeleton links (exact or contains, optional per-link strength)
- IF: compound has no open link (no atom side with 1–4 electrons left unused by a bond)
- PM: subgraph match against the server win compound - fail (no match), success (proper subcompound), win (identical compound)

## Testing Plan

### Unit Tests (Per Spec Section 13)
- **Core.Tests**: Atom definitions, electron calculations, money formulas, component types
- **Application.Tests**: Production logic, probability distributions, filter evaluation, fusion algorithm, money earning
- **Web.Tests**: Schematic marketplace UI, MediatR dispatch, component placement

**Test Data**: Use fictional elements (numbers 1-99), never real chemistry. All test fixtures live in respective test projects.

**Coverage Requirements**:
- 100% of projects referenced in Section 12 have test projects
- 100% of UI components/pages have bUnit tests
- Tests run on every build/CI pull request; failing test blocks merge

### Phase 6: Accounts, Security & Multi-User (Spec: Section 25) ✅ Implemented
**6.1 Identity & Accounts**
- ASP.NET Core Identity with EF Core SQL Server (`ApplicationDbContext`) and cookie authentication
- Register, login, activation-code entry, resend, logout and access-denied pages under `/Account`
- Six-digit activation codes: hashed, 15-minute expiry, 5 attempts
- Account lockout after 5 failed sign-ins

**6.2 Single Active Instance**
- `UserSessionRegistry` + `PlayerCircuitHandler`: newest circuit wins; the older session is blocked and sent to `/Account/Disconnected`

**6.3 Per-User Game State**
- `GameSessionManager` owns one `GameStateService` per Identity user; the scoped registration hands each circuit its owner's instance
- `GameLoopService` advances every session
- Per-player `GameSettings` and blueprint files (`blueprints/{userId}.json`)

- **Deliverable**: authenticated multi-user server with isolated game state
- **Tests**: `Web.Tests` cover the session registry, session manager, player context, player session and activation service

### Phase 7: Game Persistence (Spec: Section 11.1) ✅ Implemented
**7.1 Snapshot format**
- `GameSaveData` (Core) captures money, atoms, grid components, connectors, inventory, tech tree, atlas state (including queued inventory rewards), power-up state and owned schematic copies. The shared Schematix market persists separately at `Web/market.json`.
- `GameSaveSerializer` round-trips components, stored matter and connectors to JSON.

**7.2 Per-user saves**
- `FileGameSaveStore` writes atomically to `Web/saves/{userId}.json` (runtime data, gitignored).
- `GameSessionManager` restores a player's save on first access; `GamePersistenceService` autosaves every 10 seconds and on graceful shutdown.
- `GamePersistenceStatus` drives the sidebar indicator (`Saving…` / `Loading…`) and the last-save/loaded times shown near sign-out.
- Display settings (zero-electron previews, hidden animations, hidden warnings) persist per player at `Web/settings/{userId}.json` (runtime data, gitignored).
- ✅ Implemented: save and blueprint restores validate canonical component metadata and complete connector networks; malformed saves leave live state unchanged and malformed blueprints are skipped.

**7.3 Remaining**
- In-flight component buffers are not restored yet (components restart idle).
- Manual save slots and JSON export/import are not implemented.

- **Deliverable**: close the game or restart the server and continue from the saved board
- **Tests**: Core (serializer round-trip), Application (full state round-trip, corrupt save rejection) and Web (file store isolation, restore after restart)

### Phase 8: Power-ups (Spec: Section 26) ✅ Implemented
**8.1 Core model and recipes**
- `PowerUpCatalog` defines the 13 power-ups, small/big tiers, targeting rules, timed durations (2/4 min) and charge exceptions (Magic Gnomes 30/40, Surveyor's Charter 1/3).
- `PowerUpFactory`, payload codecs and atlas `Detail` encoding generate/persist concrete blueprints and Side Odds payloads; atlas `Detail` also stores concrete upgrade node ids, compounds and component ids.
- `PowerUpRecipes` evaluates all container-sale source recipes (full-container checks use current capacity); Side Odds can grant one reward per matching shared non-zero side.
- `PowerUpState` stores owned items, active timed/charged effects, target locations (grid position or paused inventory slot) and the lifetime full-container move counter; every 100 full-container moves grants a small 30-charge Magic Gnomes item.

**8.2 Effects and integration**
- `GameTick` snapshots effects per substep and advances timers in game-loop seconds. AP cycles snapshot Stable Production/Side Odds/Overcharge; filters snapshot Overclock (1 second for EF/NF/all compound filters); Pattern Match snapshots Pattern Insight (5 seconds instead of 20, recorded partial matches go to the Codex); LE snapshots Full Circle (all links at once); CE snapshots We are rich! (guaranteed fill all zero sides) and Stabilizer Field (break -> pass-through).
- Useless and Market Boom stack additively (+25% each) on container, atom and compound sale paths. Surveyor's Charter halves successful Atlas exploration costs and consumes charges only on success. Elemental Vision widens Core Stabilizer selection to 1-99 while active and preserves the configured high nucleus after expiry.
- Magic Gnomes auto-moves full grid containers (ignoring locks, using normal store rules including Efficient Handling) while an inventory slot is free, consuming one charge per successful move.
- Save/load persists owned items, active effects (remaining time/charges, payload, target grid position or inventory slot) and the move counter; old saves load with no power-ups and counter 0.

**8.3 UI**
- New `Web/Pages/PowerUps.razor` page in the sidebar lists owned/active power-ups with tier, payload, timer/charges and target/paused state.
- Targeted activation navigates to the game grid with a "Select target" banner; clicking a valid AP/LE/CE activates the effect; Escape/Cancel consumes nothing.
- Inventory previews active sale bonuses and boosted sale values/rewards; Atlas displays Surveyor's Charter discounted costs and concrete prize descriptions for power-ups, upgrades, compounds and components; Production panel respects Elemental Vision for Core Stabilizer nucleus options.

**8.4 Tests**
- `Core.Tests/PowerUpTests.cs`: catalog/tiers, payload codecs, all recipes, effect integrations (AP, LE, CE, Overclock), state timers, save round-trip and old-save compatibility.
- `Application.Tests/PowerUpServiceTests.cs`: activation/stacking/targeting lifecycle (move/store/pause/restore/remove), Magic Gnomes automation and Efficient Handling, move counter rewards, sale bonuses/rewards, Surveyor's Charter, Elemental Vision, through-loop Stable Production, and power-up persistence.
- `Web.Tests/PowerUpsPageTests.cs`: Power-ups page rendering, grid target selection/cancel, and Inventory sale bonus preview.

### Phase 9: Achievements (Spec: Section 27) ✅ Implemented
- Dedicated Achievements sidebar page with locked/completed/claimed status, progress and one-time claimable rewards.
- Tracks container fills, newly created compounds (compound/cycle/square/large/inert), Codex discovery, schematic creation and sales, power-up use, atlas exploration, 100,000 money and 100 stored items.
- Money and free inventory component rewards (queued when inventory is full); unlocked/claimed/progress state persists with old-save compatibility.
- **Tests:** Core achievement catalog/state, Application event/claim/persistence tests and Web Achievements page tests.

### Phase 10: Quests (GAME_SPEC.md §28) ✅ Implemented
- Exploring a Rare or Epic Atlas node rolls a 25% quest chance at explore time; Rare yields an atom quest (exact nucleus 5–95), Epic yields a compound quest (exact compound, atom count threshold 3–32, or all atoms above nucleus threshold 5–95).
- Dedicated Quests page stores unactivated quests and enforces max 3 active; stored/active quests can be activated and abandoned, completion removes the quest and credits 10,000 + 10× item value.
- Active quests detect new production outputs and Atlas compound prizes; items are not consumed and all matching active quests complete. Quest state persists with old-save compatibility.
- **Tests:** Core quest generation/matching/targets/inventory/Atlas tests, Application acquisition/completion/persistence tests and Web Quests page tests.

**6.4 Local test account (development only)**
- Account: `test@test.com` - activated in the SQL Express development database.
- Password reminder: `T1-8t`
- Throwaway local account: never reuse this password or account outside development.

## Milestones (From Spec Section 18)

**M1**: Solution & Core domain with Core/Infrastructure/Application/Web projects + MediatR 12.x
**M2**: MediatR wiring + grid placement + Canvas 2D rendering
**M3**: Inventory & Containers (10 slots, capacity upgrades)
**M4**: Money & Selling (atom/compond formulas)
**M5**: Production components (EE, CS, AP with probability distribution)
**M6**: Server-side game tick loop - processor-to-processor routing ✅ Implemented
**M7**: Filter components (EF, NF)
**M8**: Enhancer components (EH, LE, CE, CH) ✅ Implemented
**M9**: Connections & transformation (Rotator, Atom Mirror, Reverser)
**M10**: Recipes & synthesis
**M11**: Tech tree with inventory/container upgrades + money costs
**M12**: Exploration - infinite atlas grid with fixed/rolled rarities, hidden prizes (money, power-up, upgrade, compound, component; special reserved), persistent inventory-overflow queue, reveal/explore rules and save/load ✅ Implemented
**M13**: Win condition (Pattern Match component) ✅ Implemented
**M14**: Save/load (JSON export/inventory/container/money state)
**M15**: Logging pipelines (MediatR behaviors)
**M16**: Polish & full test coverage

## Risk Mitigation

1. **Probability Distribution**: Use pre-computed lookup tables for MVP; formula can be added later for flexibility
2. **CF Overlap Detection**: Implement atom pairing overlap first, then add geometric overlap checking in subsequent iteration
3. **Component Cost Balancing**: Start with fixed base costs; add tech tree scaling in Phase 4; provide config file for easy balancing
4. **Grid Alignment**: Use fixed grid coordinates (100px per cell) from the start to avoid positioning issues
5. **Link Validation**: Start with opposite-side rule only; add overlap detection in subsequent iteration

## Deliverables

**Upon completion of all phases**:
- Fully functional game with all specified components
- Web configurator JSON structure (Section 19)
- Complete test coverage (100% per spec requirements)
- Save/load functionality with inventory/container/money state
- Market system with schematics and pricing
- All 5 compound filters and Pattern Match operational
- Tech tree with upgrade prerequisites

This plan provides a clear roadmap for implementing the full specification while incorporating all clarifications from our review process. Each phase builds upon the previous, ensuring foundation-first development consistent with the spec's "Core-first" approach.
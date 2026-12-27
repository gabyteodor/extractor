# Connector/Routing and Factory Component Audit — TODO Issues

## Baseline

- Branch `main`, HEAD `376a638`; working tree clean before creating this report; no code fixes applied.
- `dotnet build ElementalSynthesis.slnx`: success, 0 errors, 19 pre-existing warnings.
- `dotnet test ElementalSynthesis.slnx --no-build`: 793 passed (Core 498, Application 125, Web 164, Infrastructure 6).
- Scope: connection validation, connector routing/lifecycle, `GameTick` routing, and factory component runtime behavior versus `GAME_SPEC.md`.

## Resolution status

- **High 1 — fixed:** the Splitter now accepts compatible atom-producer and compound-processor outputs.
- **High 2 — fixed:** output roles use persisted slots, remain fixed after removal, and use the lowest free slot when re-added; moves, saves, copy/paste, and blueprints preserve them.
- **High 3 — fixed:** CH enforces its atom/compound input composition. Per product decision, generic `CON`/`SPL` outputs remain connectable to typed inputs and generic sources can satisfy CH composition; runtime delivery accepts only matching matter and holds incompatible items upstream without dropping them.
- **High 4 — fixed:** Splitter distribution checks downstream availability and payload compatibility, falls back to the other output, and waits when both are blocked.
- **Verification:** solution build succeeded; 827 tests passed (Core 522, Application 133, Web 166, Infrastructure 6).
- **Medium 5 — fixed:** connector routing searches a finite obstacle-derived region and terminates for enclosed or unreachable ports.
- **Medium 6 — fixed:** save and blueprint restores use canonical component port/connector metadata and validate complete connector networks before use; malformed saves leave live state unchanged and malformed blueprints are skipped.
- **Medium 7 — fixed:** locked full containers cannot be moved to inventory, and the production inspector hides that action.
- **Medium 8 — fixed:** per product decision, EE, CS, AP, AA, EH, FZ and CF require their existing tech nodes; components without unlock nodes remain available at start.
- **Medium 9 — resolved:** per product decision, AP retains one EE + one CS and the randomized charge-cap model; EE does not transport electron items. Catalog, UI and specification text now match that model.
- **Medium 10 — fixed:** AP production is blocked only when every connected atom consumer is unavailable, so a full container cannot starve an available processor.
- **Medium 11 — fixed:** successful connector-related commands raise one `Changed` notification, failed rollbacks stay silent, and the grid immediately refreshes component port state after connecting or removing a connector.
- **Medium verification:** solution build succeeded; 855 tests passed (Core 532, Application 148, Web 169, Infrastructure 6).
- **Low 12 — fixed:** copying or saving a selected connector now captures only that connector plus both endpoints, even when other connectors join the same components.
- **Low 13 — fixed:** CS-to-AP and AP-to-container transfer routes are resolved once per tick and scanned separately at their existing production stages, removing redundant full-network substep scans.
- **Low 14 — fixed:** ROT, MIR and REV runtime components now expose the catalog's two-connector limit.
- **Low 15 — fixed:** connector equality and hashing compare routed cells in sequence order rather than by list reference.
- **Low verification:** solution build succeeded; 864 tests passed (Core 540, Application 148, Web 170, Infrastructure 6).

## Prioritized findings

### High

1. **Splitter cannot receive from `AP` or from any compound-producing processor.**
   - `ConnectionRules` permits `AP`/compound outputs into `SPL`: `Core/ConnectionRules.cs:167,180`.
   - `GameTick` routes atom-processor outputs through `RouteMatterOutput` (e.g. `Core/GameTick.cs:142-144,174-176,204-205,233-234,261-262,288-290,317-318,345-346`), but `AP` has no push route: `AP` output is only consumed by explicit pull loops for specific component types (`Core/GameTick.cs:115-135,148-168,180-200,209-229,238-257,266-285,294-313,322-341,350-369,381-400,511-527`) and by `Transfer` for `AtomProducer -> MatterContainer` only (`Core/GameTick.cs:575-601`). No path handles `AP -> SplitterComponent`.
   - All compound producers use `RouteCompoundOutput`, whose target whitelist `CanAcceptCompound` excludes `SplitterComponent` (`Core/GameTick.cs:684-694`). Affected outputs: `AtomicFuser` (`:371-378`), `CompoundFuser` (`:402-409`), compound filters (`:430-441`), `LinkEnhancer` (`:462-468`), `CompoundEnricher` (`:490-496`), `CompoundEnhancer` (`:529-536`), and `PatternMatch` (`:538-554`).
   - Spec §4.11 says the Splitter accepts matter (atoms or compounds) and §5 says processor-to-processor chains are supported: `GAME_SPEC.md:493,506`.
   - Result: UI/`ConnectionRules` allows many Splitter connections that silently never deliver matter; only containers and atom processors using `RouteMatterOutput` can feed a Splitter.

2. **Positional output routing (success/fail/win/splitter order) is unstable and can be corrupted by moves or removals.**
   - Routing depends on connector list order: `EF`/`NF` use `outputs[0]` success / `outputs[1]` fail (`Core/GameTick.cs:140-144,172-176`); compound filters use success/fail (`:432-440`, spec `GAME_SPEC.md:406`); Splitter uses `outputs[0]`/`outputs[1]` (`:502-507`, spec `:493`); `PatternMatch` uses fail/success/win (`:541-553`, spec `:426-432,485`). Connectors are appended at the list tail (`Application/Services/GameStateService.cs:666-670`).
   - Removing the first connector shifts every remaining connector’s index. Example: removing `PM`’s fail connector leaves the old success connector at index 0, so `GameTick` feeds the fail queue to it and strands the success queue (`Core/GameTick.cs:541-553`). For filters, removing success makes the old fail target receive `TryTakeSuccess` output. The badges also derive roles from the same list order (`Web/wwwroot/js/game-grid.js:556-586`).
   - `MoveComponentHandler` removes all attached connectors (`Application/Handlers/MoveComponentCommand.cs:82-86`), then re-adds re-routed connectors at the tail (`:89-115`). Moving the *target* of one output can move that connector after other outputs of the same source, flipping virtual output order even when the move succeeds in natural order. If only a non-natural permutation succeeds, the permutation itself can reorder outputs (`:90-111`).
   - On a failed/blocked move, the handler reverts the grid and re-appends the original connectors at the tail (`:118-129`); a failed move can therefore still mutate output order and runtime semantics.
   - Removing a connector is not re-indexing-safe: `RemoveConnectorHandler` simply removes the matching list entry (`Application/Handlers/RemoveConnectorHandler.cs:54-63`), while `GameTick` treats position in the remaining list as the role.

3. **Payload compatibility is not enforced at runtime; `CON`/`SPL` and `CH` bypass port typing.**
   - `PortPayload.Matter = Atom | Compound` (`Core/ConnectionRules.cs:17-26`); `CON` and `SPL` output `Matter` (`:180`) and `CON`/`SPL`/`CH` accept `Matter` (`:166-167`). Bitmask intersection (`:79-85`) therefore permits generic outputs to connect to atom-only inputs (`:164`), compound-only inputs (`:165`), and `CH`.
   - `CH` requires one atom plus one compound (spec `GAME_SPEC.md:311,335-339`), but `ConnectionRules` gives it `InputLimit` 2 with no atom/compound composition check (`Core/ConnectionRules.cs:189`); the duplicate-source check applies only to `AP` (`:109-114`). Two atom sources or two compound sources can connect, leaving `CH` permanently waiting because `CompoundEnhancer` keeps separate queues (`Core/CompoundEnhancer.cs:32-33,122-135,190-207`).
   - Runtime delivery never checks whether the delivered `Compound` has the target’s required atom/compound shape: `TransferContainerOutputs` (`Core/GameTick.cs:611-645`), `RouteMatterOutput` (`:669-682`), and `DeliverMatter` (`:771-828`) send any `Compound` to any component returned by `CanAcceptMatter` (`:749-769`).
   - Atom-only components then consume incompatible compounds instead of rejecting them. For example, `ElectronFilterComponent.Update` evaluates only `_current.Atoms[0].Atom` and routes the whole compound (`Core/ElectronFilterComponent.cs:121-124`); `NucleusFilterComponent` does the same (`Core/NucleusFilterComponent.cs:110-113`). Spec §4/§5 says each input accepts only its declared type (`GAME_SPEC.md:242,509-510`).

4. **Splitter distribution ignores target backpressure and only falls back when its own buffer is full.**
   - Spec §4.11 says an output is blocked when “its buffer is full **or its target cannot accept the item**” and the item must go to the other output (`GAME_SPEC.md:493`).
   - `SplitterComponent.Distribute` checks only `_outputQueues[...] .Count < OutputCapacity` (`Core/SplitterComponent.cs:117-128`); it has no knowledge of whether the downstream target can accept matter. `GameTick` only attempts `RouteMatterOutput` on each output afterward (`Core/GameTick.cs:500-508`).
   - If output 1’s target is blocked/full, items still accumulate in output 1’s buffer up to capacity 16 before the Splitter starts choosing output 2, contradicting the spec and stalling flow behind a blocked branch.

### Medium

5. **`ConnectorRouter.TryRoute` can loop forever on an enclosed/unreachable goal.**
   - BFS has no frontier or explored-bounds cap (`Core/ConnectorRouter.cs:71-90`); it expands freely over the infinite grid (`Core/ComponentGrid.cs:2,45-48`).
   - A ring of components/connectors around the start or goal leaves the goal free but unreachable, so BFS explores the infinite exterior forever. Callers include `ConnectComponentsHandler.Handle` (`Application/Handlers/ConnectComponentsCommand.cs:60`), `MoveComponentCommand` (`:102`), and `PasteComponentsCommand` (`:132`).
   - Impact: a legal-looking user layout or corrupted saved network can hang the Blazor circuit/server operation.

6. **Save/load and blueprint restore trust unvalidated connectors, ports, and limits.**
   - `TryRestoreSave` claims a fully validated rebuild (`Application/Services/GameStateService.Persistence.cs:43-46`) but restores connectors without checking endpoints exist, port direction/capacity, duplicate connectors, payload compatibility, connector/port limits, reserved cells, or valid `PortSide` values (`:67-69,132-135`).
   - `GameSaveSerializer.RestoreConnector` casts arbitrary saved integers to `PortSide` (`Core/GameSaveSerializer.cs:201-210`). Later `GameTick`/`CoreStabilizer` use those sides as dictionary keys (`Core/CoreStabilizer.cs:18-21,105-107,123-133`), so invalid sides can throw during the game loop.
   - Component restore also trusts saved `MaxConnectors` and exact `Inputs`/`Outputs` layouts (`Core/BlueprintComponentSerializer.cs:170-172,243-247`, fed by `Core/GameSaveSerializer.cs:91-110`). Blueprint placement and copy/paste copy those untrusted values through `ComponentCloner.CreateFreshCopy` (`Core/ComponentCloner.cs:31-33,103-107`).
   - A corrupt or tampered save/blueprint can inject arbitrary port layouts or connector networks that `ConnectionRules` would reject interactively.

7. **`StoreContainerCommand`/`TryStoreContainer` bypasses the component lock.**
   - `TryStoreContainer` checks container type, fullness, and inventory space, but never checks `container.IsLocked` (`Application/Services/GameStateService.Inventory.cs:16-77`; lock check absent around `:23-33`).
   - Other paths enforce locks: `TryStoreComponents` skips locked components (`:119-123`), `RemoveComponentHandler` rejects locked deletion (`Application/Handlers/RemoveComponentCommand.cs:53-56`), and `MoveComponentHandler` rejects locked movement (`Application/Handlers/MoveComponentCommand.cs:61-64`).
   - `StoreContainerHandler` delegates directly to `TryStoreContainer` (`Application/Handlers/StoreContainerCommand.cs:32-35`); `ProductionPanel` renders the “Move to inventory” button for any full container without checking lock (`Web/Components/ProductionPanel.razor:459-465,753-763`).
   - Spec §22.1 prohibits moving locked components and §8.2 says locked components stay on the grid (`GAME_SPEC.md:1093-1096,583`).

8. **Tech-tree component unlocks are effectively disabled.**
   - Every catalog entry sets `availableAtStart: true` (`Core/ComponentCatalog.cs:25-107`), including tech-gated types such as `EE`, `CS`, `AP`, `AA`, `EF`, `NF`, `EH`, `FZ`, and `CF`.
   - `ComponentCatalog.IsUnlocked` returns `true` immediately when `entry.AvailableAtStart` is true (`:144-145`), so `PlaceComponentCommand` (`Application/Handlers/PlaceComponentCommand.cs:55-59`) never gates any of these types.
   - Spec §4 component tables list these components as tech-tree unlocks (`GAME_SPEC.md:263-266,297-298,308`) and §6.3 gives an explicit tech path (`:545-550`). The existing test at `Core.Tests/ComponentCatalogTests.cs:62-63` asserts all catalog entries are unlocked at start, codifying the deviation.

9. **AP/EE model conflicts with the spec and catalog metadata.**
   - Spec table says AP inputs are “1–4 EE + 1 CS” (`GAME_SPEC.md:265`; also `components_details.md:19`), but spec prose says “one connected EE and one connected CS” (`GAME_SPEC.md:275`).
   - Code follows the one-EE model: `InputLimit("AP") = 2` (`Core/ConnectionRules.cs:189`) and the same-source-type check rejects a second `EE` (`:109-114`), while `AtomProducer` has `maxConnectors: 3` (`Core/AtomProducer.cs:74-77`; catalog `Core/ComponentCatalog.cs:31-33`). The “1–4 EE + 0” table/catalog row cannot be realized.
   - Catalog description calls AP deterministic/configurable (`Core/ComponentCatalog.cs:32`), while runtime uses the probability distribution (`Core/AtomProducer.cs:142-145,187-221`) and the legacy `ConfigureAtomProducerCommand` now always returns failure (“distribution is now automatic”) (`Application/Handlers/ConfigureAtomProducerCommand.cs:33-38`).
   - Electron Emitter: `ElectronEmitter.ProductionRate` is simply `UpgradeLevel` (`Core/ElectronEmitter.cs:21-47,54-70`); `GameTick` never produces or transports electrons through EE’s four outputs. It only reads the highest connected emitter rate as an integer AP cap (`Core/GameTick.cs:562-573`). `ElectronEmitter.Update` only sets state to `Processing` (`Core/ElectronEmitter.cs:75`). Spec §4.2 describes EE as producing electrons per second with four outputs (`GAME_SPEC.md:263,275`) and §6.3/M5 repeats that description (`:939`). This is either an unimplemented electron-flow model or an undocumented cap-only simplification; it conflicts with the stated four-output behavior.

10. **AP production is globally backpressured by any full connected container even when other output consumers can accept atoms.**
    - `GameTick` derives `connectedContainers` from all AP output connectors and skips `producer.Produce` whenever all connected containers are full (`Core/GameTick.cs:97-108`).
    - Because one output may split to multiple inputs (spec `GAME_SPEC.md:502`), an AP connected to both a full container and a processor/filter with free capacity stops producing entirely, starving the processor even though the processor could consume AP’s buffered output.

11. **Connector mutations do not raise `GameState.Changed`; UI port state can be stale.**
    - `ConnectComponentsHandler` calls `AddConnector` without notifying `Changed` (`Application/Handlers/ConnectComponentsCommand.cs:65`); `RemoveConnectorHandler` does the same (`Application/Handlers/RemoveConnectorCommand.cs:62`). `AddConnector`, `RemoveConnector`, `RemoveConnectorAt`, and `RemoveConnectorsTouching` never invoke `Changed` (`Application/Services/GameStateService.cs:666-707`). `MoveComponentHandler` and `PasteComponentsHandler` also add/remove connectors without invoking `Changed`.
    - `GameGrid.OnPortClicked` after a successful connection only calls `PushConnectors()` and `PushPending()` (`Web/Components/GameGrid.razor:389-395`), not `PushComponents()`. `OnConnectorRightClicked` only calls `PushConnectors()` and `PushSelectedConnector()` (`:421-427`).
    - `CoreStabilizer.SelectableOutputs(hasConnector)` depends on whether a connector exists (`Core/CoreStabilizer.cs:57-58`) and is sent in `PushComponents` (`Web/Components/GameGrid.razor:880-890`). The configuration command itself raises `Changed` before the connector exists (`Application/Services/GameStateService.Inventory.cs:436`), so after connecting/removing the CS port visual can remain stale until another push.
    - Mitigating detail: `GameLoopService` advances every 200 ms and `GameStateService.Advance` always raises `Changed` (`Web/Services/GameLoopService.cs:31-47`, `Application/Services/GameStateService.cs:101-113`), so the live UI usually corrects itself quickly; autosave is independent (`Web/Services/GamePersistenceService.cs:41-55`). The event contract is still inconsistent for tests, non-loop callers, and immediate post-command rendering.

### Low / additional observations

12. **Copying a selected connector copies all connectors between its endpoints, not just the selected connector.**
    - In non-selection mode, selecting a connector adds both endpoint positions (`Web/Components/GameGrid.razor.cs:199-204`), then copies every connector whose both endpoints are in that position set (`:234-241`).
    - Spec §23.1 distinguishes the selected-connector case and says “both endpoints plus the connector” (`GAME_SPEC.md:1119`). If two components have multiple connections on different sides, selecting one copies all of them.

13. **`GameTick` performs `Transfer` twice per 0.1-second substep while other routes run once.**
    - `TickStep` calls `Transfer(byPosition)` at the start (`Core/GameTick.cs:91`) and again at the return (`:556`), while `TransferContainerOutputs` runs once at `:92`. The duplicate pass is mostly a no-op because CS→AP occurs before AP production and AP→container occurs at the end, but it adds unnecessary scans and makes transfer cadence inconsistent across path families. I did not find a functional data-loss/duplication bug from this alone; flagging as a design/performance inconsistency.

14. **Catalog vs constructor `MaxConnectors` mismatch for ROT/MIR/REV.**
    - Catalog specifies `maxConnectors: 2` (`Core/ComponentCatalog.cs:90-96`), while constructors pass `maxConnectors: 3` (`Core/MirrorComponent.cs:25-27`, `Core/ReverserComponent.cs:25-27`, `Core/RotatorComponent.cs`). Directional limits (1 input + 1 output) mask the practical connector difference, but runtime objects and restored/cloned templates carry `3` and UI receives that value (`Core/ComponentFactory.cs:45-47`).

15. **`Connector` record equality uses reference equality for `Cells`.**
    - `Connector` is a record with `IReadOnlyList<(int,int)> Cells` (`Core/Connector.cs:15-20`); generated equality compares list references, so two value-equivalent connectors are not equal. Current `RemoveConnector`/`_connectionActivity` paths mostly use the original connector instances, but any future value-based dedup/removal or deserialized comparison would fail unexpectedly.

## Test coverage gaps

Targeted tests exist for basic routing (`Core.Tests/ConnectorRouterTests.cs`), constructor/handler validation, splitter queue behavior, pattern match, grid port UI, locking, copy/paste, and blueprints, but no regression tests cover:

- Splitter input from `AP` or compound producers, and Splitter target-backpressure fallback.
- Output-order preservation after `MoveComponentHandler`, failed moves, connector removal, or routing permutations.
- Payload-mask rejection for `CON`/`SPL` → atom-only/compound-only inputs and `CH` atom+compound composition; runtime rejection of incompatible matter in `DeliverMatter`.
- `TryStoreContainer`/`StoreContainerCommand` on a locked full container.
- Enclosed/unreachable `ConnectorRouter.TryRoute` termination.
- Malformed connectors/port layouts in `TryRestoreSave`, `RestoreConnector`, or blueprint files.
- `Changed` notifications from connector/move/paste handlers and immediate CS port-state pushes.
- Component unlock enforcement; `ComponentCatalogTests.cs:62-63` currently expects every catalog entry to be unlocked at start.
- Multiple-output Splitter/`PM` semantics after removal/re-addition; current `MoveComponentHandlerTests.cs:86-102` only checks success and connector count, not output role/order.

## Spec/code conflict resolutions

- **AP inputs:** resolved to one connected EE and one connected CS; the table, prose and component details now agree.
- **EE behavior:** resolved to the existing charge-cap model. EE has four charge-cap outputs and does not create movable electron items.
- **Catalog/description drift:** AP is documented as randomized with a fixed probability distribution and one EE charge cap; the legacy configuration command remains obsolete.
- **Unlock progression:** resolved to use the existing component-specific tech nodes. Components without an unlock node remain available at start, and the tests enforce that mapping.
- **Starter setup:** the specification now documents the preplaced EE + CS + AP + CON network and distinguishes it from unlock-gated additional placement.

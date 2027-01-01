How to read:
Component	ID	Description (obvious)
UPG = upgrade from the visual component
TT = upgrade from techtree
UI = what it should look, what can be changed by the user

Production (GAME_SPEC.md §4.2)
Component	ID	Description
Electron Emitter	EE	Supplies its upgrade level as an electron charge cap to connected Atom Producers (4 outputs; no inputs or movable electron items)
UPG=>16 levels, starts at lvl 1. Cost 10 per level. However this is not a general upgrade, each instance needs its own upgrade.
TT=>ee_unlock
UI=>current charge cap

Core Stabilizer	CS	Produces element X per second (1 element-X output on a configurable side; no inputs)
UPG=>99 levels, starts at lvl 1. Cost (10*lvl)^2 per level. This is a general upgrade
TT=>cs_unlock
UI=>current X. For change: A dropdown to select current X. The output side (only 1 output allowed) is chosen directly on the grid by clicking one of the 4 sides while no connector is attached; once connected the side is locked. While Elemental Vision is active the dropdown allows nuclei 1-99; after expiry the configured high nucleus keeps producing but new over-limit selections are rejected.

Every component keeps a runtime processing log of processed atoms/compounds with timestamps. The Production panel shows a 📜 Log icon for the selected component that opens this log in a centered popup.

Game-page panels: the Toolbox, Production and Alarms panels can each be collapsed to their header by clicking the panel title text or its collapse chevron.

Atom Producer	AP	Combines one EE charge cap and one CS nucleus into an atom with a randomized electron distribution
UPG=>none
TT=>ap_unlock; the probability distribution is fixed and not configurable
UI=>current X and current maximum electron charge
Power-ups=>Stable Production outputs the stored blueprint atom ignoring nucleus and EE cap (still requires EE + CS and consumes a nucleus); Side Odds guarantees its payload side's electrons while other sides roll with the full EE cap; Overcharge raises next-side continuation from 25% to 80%. Effects snapshot at cycle start.

Atom Accelerator	AA	Slams 2 same-type atoms together to create a heavier atom (nucleus X→2X, electrons preserved)
This is a timed operation. each slam takes 10s
UPG=>none
TT=>reduce time (1-99) levels each level is -0.01s
UI=>input atoms, processing time, time-reduction level + upgrade button
Backpressure: accept input only when idle (like EF/NF)

Atom Collider	AC	Collides 2 atoms with the same nucleus number into 1 atom; each electron area is the sum of the inputs (capped at 4), nucleus unchanged
A pair with different nucleus numbers fails and is discarded. This is a timed operation. each collision takes 10s
UPG=>none
TT=>reduce time (1-99) levels each level is -0.01s (own tech)
UI=>input atoms, processing time, time-reduction level + upgrade button
Backpressure: accept input only when idle

Component	ID	Description
Electron Filter	EF	Routes to success if per-side electron conditions are met
This is a timed operation. each filter takes 10s
UPG=>none
TT=>reduce time (0-300) levels each level is -0.03s
UI=>configured condition(s). For each side the following conditions can be selected: any (default), exact, less than, more than. For exact, less than, more than a number 0-4 should be specified. You can configure conditions for all sides. They are treated with AND.


Nucleus Filter	NF	Routes to success if the nucleus number matches (electrons ignored)
This is a timed operation. each filter takes 10s
UPG=>none
TT=>reduce time (0-300) levels each level is -0.03s
UI=>configured condition(s). Can select: any (default), exact, less than, more than. For exact, less than, more than a number 1-99 should be specified. 


Compound Filters (IMPLEMENTATION_PLAN.md §3.2)

All compound filters take 1 compound input and have success/fail outputs. Their connected outputs are marked on the grid with a green ✓ (success) and red ✕ (fail). They are timed operations (10s per compound, reducible through the Compound Filter Time Reduction tech: 0.03s per level, max 300 levels). While Overclock is active, atom and compound filters started during the effect process in 1 second; effects snapshot at operation start (activation/expiry mid-operation affects the next item only). AA/AC/LE/CE/CH are unaffected.

Component	ID	Description
Compound Number Filter	CNF	Routes to success when the compound contains an atom whose nucleus number satisfies the condition (any/exact/less/more, 1–99)
Compound Length Filter	CLF	Routes to success when the compound’s atom count satisfies the condition (any/exact/less/more)
Compound Cyclic Filter	CCF	Routes to success when the compound’s bond graph contains a cycle; no configuration
Compound Bound Filter	CBF	Routes to success when the compound’s total bond count satisfies the condition (any/exact/less/more, 1–10000)
Compound Shape Filter	CSF	Routes to success when the compound matches the user-drawn skeleton (exact or contains; per-link strength * or 1–4)
Compound Inert Filter	IF	Routes a compound to success when it has no open link (no atom side with 1–4 electrons left unused by a bond); compounds that can still link go to fail; no configuration

Enhancer (GAME_SPEC.md §4.4)

Component	ID	Description
Electron Enhancer	EH	Adds 1 electron to the Top area (10 identical atoms → 1 atom)
Link Enhancer	LE	Creates one possible link between 2 adjacent atoms of a compound; passes the compound through unchanged when no link is possible. Timed (10s, shared compound filter time reduction). Full Circle power-up instead creates every possible link at once on completion; effect snapshots at operation start.
Compound Enricher	CE	Adds 1–4 electrons to a random 0-electron side of a compound; 50% success (up to 95% with CE Success Chance tech), otherwise the compound is destroyed. Timed (10s, shared compound filter time reduction). We are rich! guarantees success and fills every zero-electron side with 1-4 electrons; Stabilizer Field turns break outcomes into unchanged pass-through. Target buffs snapshot at operation start.
Compound Enhancer	CH	Joins an atom with a compound on a random possible link. Its two input sources must include an atom-capable and a compound-capable output; generic CON/SPL outputs count as either, and incoming items are queued by their actual shape. Atom and compound queues have independent capacity, so a full queue of one kind does not block the other. If no link is possible, the atom is dropped and the compound waits for a new atom. Timed (1s, fixed; no time reduction). UI previews the current compound while one is held (processing, waiting, or queued) and the last successful result.

Transformation (GAME_SPEC.md §4.5–4.7)

Component	ID	Description
Atomic Fuser	FZ	Fuses 2 atoms into 1 compound (random valid fusion direction); output normalized (top-left atom at origin)
Compound Fuser	CF	Fuses 2 compounds using a 6-step fusion algorithm with overlap detection; output normalized (top-left atom at origin)
Rotator	ROT	Rotates electron areas: Top←Right, Right←Bottom, Bottom←Left, Left←Top (clockwise, default) or the reverse (counter-clockwise)
Atom Mirror	MIR	Swaps Top↔Bottom and Left↔Right electrons
Reverser	REV	Fully reverses all electron areas
Splitter	SPL	Routes matter from 1 input to 2 fixed output roles (output 1/2), alternating between them and falling back when one is blocked by a full buffer or an unavailable target
Compound Splitter	CSP	Breaks one bridge bond of a compound into two normalized pieces on fixed output roles (piece 1/piece 2); single-atom pieces are atoms; compounds with no bridge pass through unchanged on piece 1. Available from start, no timed processing. Outputs carry generic matter.

ROT, MIR and REV each allow at most two connectors (one input and one output).

Processor outputs route through connectors to any compatible processing input (another processor or a container), not only to storage. A blocked input applies backpressure to the upstream output buffer. Generic CON/SPL outputs may connect to typed inputs, but each delivery is checked against the item's actual atom/compound shape; incompatible items stay queued upstream.

Win Condition / Other (mentioned in GAME_SPEC.md)

Component	ID	Description
Pattern Match	PM	Win-condition component; compares a compound with the server win compound. 1 input, 3 outputs: fail (no match), success (subcompound), win (identical compound). Requires at least 3 atoms and 2 links to match. Scans one item per 20s (fixed); Pattern Insight reduces scans starting while active to 5s. Partial matches are stored on the Codex page.
Container	CON	Stores atoms/compounds (1 input + 1 output, any sides)

Inventory (GAME_SPEC.md §8.2)

- The grid's move-to-inventory button stores the current selection (one component or an area selection), 1 slot per component. Connectors attached to moved components are permanently removed; locked components stay on the grid.
- The Inventory page lists stored components and containers. Restore reuses the original grid cell when it is available; otherwise it uses the first free cell and shows a warning with the location used. Restoring a targeted power-up's stored component resumes its paused effect on the grid.
- Component purchase costs (GAME_SPEC.md §9.4) are shown in the Toolbox: CS, AP, EE and CON cost 1000 + 100 per existing owned instance; all other components cost 10000 + 500 per existing owned instance. Placement, paste and blueprint placement charge the cost; restore and move do not.
- Components sell for 100% of their recorded purchase price from the grid (Delete/sell or Production panel) and from the Inventory page. Containers keep their stored atoms/compounds in inventory and can be sold from the Inventory page. The page previews active sale bonuses (Useless +25%, Market Boom +25%, additive) and shows boosted contents value/sell button. Selling consumes the container, pays normal contents money with active bonuses plus the container's purchase-price refund, and grants every matching container-sale power-up recipe reward (reported in the result message).
- Moving a full container to inventory (manually or via Magic Gnomes) increments the persistent lifetime counter; every 100 moves grants a small 30-charge Magic Gnomes item.
- A container can be purged (emptied) in one action from its grid inspector or the Inventory page; the container and its capacity stay.

Container alarms (GAME_SPEC.md §8.5)

- Alarms are add-ons for placed containers, not grid components. Multiple alarms can be attached to one container.
- Conditions: Count changed, Count > x (non-negative selectable x), Is full, and Is not empty.
- New alarms wait for a later successful stored-item count change. Rejected operations, empty purges, capacity-only changes and loading do not evaluate them.
- Triggered alarms latch in the dedicated Alarms panel, one entry per alarm. Clicking an entry acknowledges it and selects the container in the grid and Production details view; a later qualifying content change can trigger it again.
- Configurations and latched states are saved. Evaluation is suspended in inventory (notifications are hidden from the grid panel) and resumes after restoration to the grid. Copy/paste and blueprints keep configurations as fresh, untriggered alarms.

Atlas (GAME_SPEC.md §6.2)

- The Atlas page shows a pannable, draggable viewport of the infinite grid that starts at 11×11 and zooms out through 25×25 and 50×50 (the 50×50 view draws only revealed/explored nodes over a grid background). Nodes within Manhattan distance 4 of an explored node are revealed: their rarity is visible but their prize stays hidden until explored.
- Exploring a revealed node orthogonally adjacent to an explored one costs 100 × Manhattan distance money and claims its prize. Money prizes are added to the balance. Power-up prizes roll one of the thirteen power-ups uniformly and store the concrete item (tier, payload and description) in the prize detail: Legendary grants small, Mythic grants big. Upgrade prizes grant one free level to a randomly chosen repeatable tech node (capped at its maximum level). Compound prizes create a random connected compound inside a Matter Container at the player's current container capacity. Component prizes create a random catalog component instance. Compound and component prizes go to free inventory slots; if the inventory is full they are queued and delivered automatically once a slot frees up. Special prizes remain placeholders. While Surveyor's Charter is active, each successful exploration costs 50% less and consumes one charge; failed explorations consume none.
- Rarity is fixed where both coordinates are multiples of 5/10/50/100 (Rare/Epic/Legendary/Mythic); other nodes roll 1/4/15/30/50 per 100 on reveal. Revealed/explored nodes and their prizes (including concrete power-up details, compounds and components) plus queued inventory prizes are saved with the player's progress.

Tech Tree (GAME_SPEC.md §6)

- The **Tech Tree** sidebar page shows purchased nodes, available unlocks, repeatable upgrades with their current/next levels, and money costs. Nodes are unlocked with money and satisfied prerequisites only; the page does not use tech points or research atoms (the legacy research-atom save field is retained for save compatibility).
- Repeatable upgrades remain purchasable until their maximum level. Atlas Upgrade prizes grant one free level to a randomly chosen repeatable tech node.
- In Development the page also shows the **Playergod** button that unlocks and maxes every tech node for free.

Schematix market (GAME_SPEC.md §10)

- Unlocked by the **Schematix Market** tech node (`schematix_unlock`, 500 money, prerequisites `ee_unlock` and `cs_unlock`). The node gates creating and buying schematics; already-owned schematics remain usable. Loading a save refreshes prerequisite unlocks, so existing saves with both prerequisites purchased show the node.
- With a grid selection active and Schematix unlocked, the grid toolbar shows a **Create Schematic** button. Its dialog previews the deterministic output description, footprint, input requirements and derived per-use component cost, then lists the arrangement on the global market with the seller's price.
- The **Schematix** sidebar page shows all active listings (buy or delist own listings) and the player's owned schematics (unlimited-use "Use schematic" button). Listing is free; buyers pay the schematic price once and the seller receives it (pending earnings are claimed when the seller's session loads or autosaves).
- Listings are shared server-wide at `Web/market.json` and remain available to other buyers after a purchase until delisted. Own listings cannot be bought and a schematic id cannot be bought twice. Purchased copies are embedded in the buyer's save.
- Using a schematic consumes matching components by type from inventory first and then from unlocked grid placements, charges the derived component cost (sum per component of its instance price plus level increments; EE uses its upgrade level, others their tier), and deploys fresh configured copies on the first free full-footprint rectangle near the origin (searching rings up to radius 512). Connections are re-routed preserving output roles; locked grid components are skipped; container contents on consumed components are discarded. Use is atomic and fails without changes when components, money, space or connector routing are insufficient. Output is then produced by the deployed arrangement through normal ticking.
- Owned schematics persist in `GameSaveData.ownedSchematics`; malformed saved schematics are rejected during restore, and market files skip malformed listings individually.

Toolbox (GAME_SPEC.md §24)

The Blueprints section lists saved groups of components. A blueprint keeps each component's configuration/upgrades and the connectors between them; placing it recreates fresh instances through the same path as paste. Saving a selected connector captures both endpoints and only that connector, even when other connectors join the same components.

Power-ups (GAME_SPEC.md section 26)

- A dedicated Power-ups page in the sidebar lists owned items (tier, payload and description) and active effects (remaining time/charges, target and paused status). No inventory slots are used.
- Activation is manual; same-type activation is blocked while an active instance exists, different types stack, and only one targeted buff per component is allowed.
- Targeted items (Stable Production/Side Odds/Overcharge on AP; Full Circle on LE; We are rich!/Stabilizer Field on CE) navigate to the game grid and show a "Select target" banner with Cancel. Valid component clicks consume the item and start the effect; Escape/Cancel consumes nothing. Moving a target follows it, storing it in inventory pauses the timer/effect, restoring resumes it, and deleting it cancels the effect.
- Global timed effects (Useless, Overclock, Market Boom, Elemental Vision, Pattern Insight) run 2/4 minutes of game-loop time and persist in saves. Pattern Insight makes Pattern Match process each item in 5 seconds (snapshotted at scan start). Charge effects: Magic Gnomes 30/40 charges auto-moves full containers (ignoring locks, using normal store rules); Surveyor's Charter 1/3 charges discounts successful atlas explores by 50%.
- The **Codex** page lists distinct compounds that partially matched the god compound (with their found count). Each partial match recorded by Pattern Match is stored there and persisted per player.
- Effect timing snapshots at operation start for AP cycles, filters, Pattern Match, LE and CE. Save data stores owned items, active effects with payloads/targets/remaining time or charges, the lifetime container-move counter and Codex entries; old saves load with no power-ups, empty Codex and counter 0.

Achievements (GAME_SPEC.md section 27)

- A dedicated Achievements page in the sidebar lists every achievement with its condition, progress, reward and locked/completed/claimed status; unlocked rewards are claimed once with a Claim button.
- Conditions cover filling a container, creating compounds/cycles/squares/large/inert compounds, Codex discovery, schematic creation and market sales, first power-up activation, atlas exploration (10 nodes and a Mythic node), 100,000 money and 100 stored container items.
- Rewards grant money and free inventory components (queued when inventory is full); unlocked, claimed and progress state persist, and old saves start with no achievements unlocked.

Quests (GAME_SPEC.md section 28)

- Exploring a Rare or Epic Atlas node rolls a 25% quest chance at explore time. Rare nodes award an atom quest (exact nucleus number 5–95); Epic nodes award a compound quest (exact generated 3–32 atom compound, compound with at least 3–32 atoms, or compound of 2+ atoms whose nuclei all exceed 5–95). Existing revealed-but-unexplored nodes roll this chance when explored.
- The dedicated **Quests** sidebar page lists stored quests and up to 3 active quests. Stored quests can be activated or abandoned; active quests can be abandoned. Completing a quest automatically removes it and credits 10,000 + 10× item value.
- Active quests detect newly produced atoms/compounds after activation (production outputs and Atlas compound prizes); items are not consumed and every matching active quest completes. Stored/active quests and generated targets persist in the save.
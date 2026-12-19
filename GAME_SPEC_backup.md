# GAME SPECIFICATION — "Elemental Synthesis" (working title)

**Status:** Draft v1.0 (spec only — no implementation code yet)  
**Platform:** Web browser — C# Blazor Server (.NET)  
**Perspective:** Top-down 2D  
**Players:** Single-player MVP; competitive mode described for post-MVP  
**Tone:** Peaceful / sandbox (no enemies, no combat)

---

## 1. Game Overview

The player builds a 2D grid-based network of components. Components take **atoms/compounds** as inputs, transform them, and output new atoms/compounds. The world contains **fictional atoms** (numbers 1–99, not real chemistry). Through a **tech tree combined with exploration**, the player unlocks better/faster components and new recipes.

**Core loop:** Place components on a square grid → connect them → feed in raw atoms → discover compounds → research tech → unlock advanced components → find the target combination.

**Win condition (MVP):** Find / produce a specific target compound (the "specific combination") by building a working synthesis chain.

---

## 2. Atoms & Electrons

### 2.1 Atoms
Atoms are identified by a number from **1 to 99**. Element `X` refers to the element with number `X`.
- Elements `1` through `99` are distinct atoms.
- Atoms are the base inputs harvested from the world map.

### 2.2 Electron Areas
Each atom has electrons distributed across **4 areas**:
- **Top**
- **Right**
- **Bottom**
- **Left**

Each area can hold **0 to 5 electrons**. Orientation matters: an atom with 1 electron on the left is **not** the same as an atom with 1 electron on the right, top, or bottom.

### 2.3 Atom Notation
`X(A,B,C,D)` denotes Element X with electron counts:
- `A` = Top
- `B` = Right
- `C` = Bottom
- `D` = Left

Example: `X(1,0,0,0)` = Element X with 1 electron on Top, 0 on Right, 0 on Bottom, 0 on Left.

### 2.4 Compound Notation & Grid Visualization
- A **compound** consists of 2 or more atoms bound together by links.
- **Notation:** `*-*` denotes a compound with 2 atoms horizontally bound (left atom → right atom).
- Rotations are **not equivalent**: `*-*` is **not** the same as `| |` (vertical stack).
- **All lines (bounds/links) form 90-degree angles**, so a compound can be seen as a grid with points being the atoms.
- Compounds can be stacked vertically: `| |` represents 2 atoms vertically bound (top atom → bottom atom).
- Electron areas determine which sides can have links: an area with `A` electrons can form a bond on that side if `A < 4` (not already at maximum 4 electrons).

### 2.5 Bond Resolution Example
- `X(-A,B,C,D)Y(M,P,-A,Q)` means X is bound to Y via bond A.
- The `-` marks the connecting side on each atom.
- Visual layout:
```
   M 
 Q Y P
   A
   A
 D X C
   C
```

### 2.4 The World Map
- Top-down 2D view.
- **Infinite / procedural square grid** — generates as the player expands; no fixed boundary.
- Some cells contain **atom nodes** (source of a specific element).
- Some cells contain **ruins / research sites** (exploration unlocks tech tree nodes).
- The rest is empty buildable ground.

---

## 3. Bonds & Links

### 3.1 Bond Types
Atoms can form bonds with other atoms. A bond consumes electrons from the connecting areas on both atoms. Bond strength is determined by the number of electrons used:

| Bond Strength | Visual | Electrons Used |
|---------------|--------|----------------|
| 1 | Weak (circle) | 1 electron |
| 2 | Medium (x) | 2 electrons |
| 3 | Strong (triangle) | 3 electrons |
| 4 | Most Powerful (square) | 4 electrons |

- **0 electrons** = No bond / no link.
- A bond between two atoms is **unique** — there cannot be a second bond between the same pair of atoms.
- Bonds are always formed between adjacent sides: **Left–Right**, **Right–Left**, **Top–Bottom**, or **Bottom–Top**.

### 3.2 Compound Notation
Compounds are written using link notation where `-` denotes a bond (it is **not** a negative sign).

`X(A,B,C,D)` = Element X with electron counts (Top, Right, Bottom, Left).

Example compound notation:
`X(-A,B,C,D)Y(M,P,-A,Q)`

This means X is bound to Y via bond A. The `-` marks the connecting side on each atom.

Visual layout of the example compound:
```
   M 
 Q Y P
   A
   A
 D X C
   C
```

### 3.3 Compound Identity

A compound is **identical** to another compound if and only if all of the following match exactly:
- the same atoms (same nucleus numbers `A`),
- the same electron counts on each oriented area (Top, Right, Bottom, Left),
- the same disposition of atoms on the orthogonal grid (relative positions),
- the same links/bonds between the same atom pairs, including bond strength (number of electrons used).

"Similar" is **not** enough: two compounds that differ in any of the above — including a rotation, a mirror, or a different electron distribution — are **not** the same. Absolute offset in the grid does not matter; rotation or re-arrangement does. A compound requires **at least 2 atoms** (`n ≥ 2`); a single atom is an atom, not a compound.

---

### 3.4 Compound Notation & Serialization

A compound can be recorded in two forms: a human-readable text notation and a machine-readable JSON form for save/load.

#### 3.4.1 Formal notation

```
C = { atoms, links }

atoms = (X,Y) A E   [repeated n times; 1-based index implicit]
links = (i, j)      [repeated m times; 1-based, canonicalized to i < j]
```

Where:
- `(X,Y)` — grid position of the atom (compound-local, normalized).
- `A` — nucleus number (element), `1 ≤ A ≤ 99`.
- `E` — single integer encoding all four electron areas in base 10, derived from base-5 digits:
  - `E = eTop × 5³ + eRight × 5² + eBottom × 5¹ + eLeft × 5⁰`
  - Each electron area `e ∈ [0, 4]`, so `E ∈ [0, 624]`.
  - Example: electrons `(Top=1, Right=3, Bottom=0, Left=1)` → `1×125 + 3×25 + 0×5 + 1 = 201`.
- `(i, j)` — a link between atom `i` and atom `j`, 1-based indices into the `atoms` array.

Deserialization uses a static lookup table `ElectronMap[0..624]` → `[eTop, eRight, eBottom, eLeft]`, so no base conversion is needed at load time.

#### 3.4.2 Coordinate system

- Coordinates are **compound-local / normalized**. Translation does not change identity; the compound's bounding box is conceptually shifted so its top-leftmost atom defines the origin. World position, if needed, is stored separately outside the compound notation.
- **Y increases upward** (math approach): `(x, y+1)` is above `(x, y)`.

#### 3.4.3 Validity rules

A notation `C` is valid only when all of the following hold:

1. **`n ≥ 2`** — a single atom is not a compound.
2. **`A ∈ [1, 99]`** — nucleus numbers are fictional elements 1 through 99.
3. **Each electron area `e ∈ [0, 4]`.**
4. **Unique positions** — no two atoms share the same `(X, Y)`.
5. **Minimum links** — `m ≥ n-1` (every atom is connected; the graph is connected). Cycles are allowed (e.g., a square arrangement is a valid compound).
6. **No duplicate links** — each unordered pair `{i, j}` appears at most once; canonicalize to `i < j`.
7. **Orthogonal adjacency** — for every link `(i, j)`, atoms `i` and `j` must be orthogonally adjacent (Manhattan distance = 1). Non-adjacent pairs are invalid.
8. **Linked side must have electrons** — a link cannot form on a side where `e = 0`.
9. **Matched electron consumption** — for a link, both connecting sides must have the same electron count `e`, and **all** `e` electrons on each of those two sides are committed to that bond. Bond strength equals that electron count `e` (1–4).

#### 3.4.4 Deriving the linked side from position

Because positions are known, the linked side on each atom is derived from relative position. For a link between atom `i` at `(x1, y1)` and atom `j` at `(x2, y2)`:

| Relative position | Atom `i` uses | Atom `j` uses |
|-------------------|---------------|---------------|
| `j` right of `i` (`x2 = x1 + 1`, same `y`) | **Right** | **Left** |
| `j` left of `i` (`x2 = x1 - 1`, same `y`) | **Left** | **Right** |
| `j` above `i` (`y2 = y1 + 1`, same `x`) | **Top** | **Bottom** |
| `j` below `i` (`y2 = y1 - 1`, same `x`) | **Bottom** | **Top** |
| Not orthogonally adjacent | ❌ invalid | ❌ invalid |

#### 3.4.5 Example

```
{ ((0,0) 1 156, (1,0) 1 156), ((1,2)) }
```

- Atom 1 at `(0,0)`, nucleus `1`, electrons encoded as `156` → decode via `ElectronMap[156] = [1,1,1,1]` → `(Top=1, Right=1, Bottom=1, Left=1)`.
- Atom 2 at `(1,0)`, nucleus `1`, electrons encoded as `156` → same electron configuration.
- Link `(1,2)`: atom 2 is right of atom 1 → atom 1 **Right** ↔ atom 2 **Left**, consuming `1` electron from each side (bond strength = 1).

The same two atoms vertically bound:

```
{ ((0,0) 1 156, (0,1) 1 156), ((1,2)) }
```

- Atom 2 is above atom 1 → atom 1 **Top** ↔ atom 2 **Bottom**.
- This is a **different compound** from the horizontal one because orientation/disposition differs.

#### 3.4.6 JSON serialization (save/load)

For persistence (Section 11 / Section 16), a compound serializes to:

```json
{
  "atoms": [
    { "x": 0, "y": 0, "nucleus": 1, "electrons": { "top": 1, "right": 1, "bottom": 1, "left": 1 } },
    { "x": 1, "y": 0, "nucleus": 1, "electrons": { "top": 1, "right": 1, "bottom": 1, "left": 1 } }
  ],
  "bonds": [
    { "from": { "x": 0, "y": 0 }, "to": { "x": 1, "y": 0 } }
  ]
}
```

Rules (same as §3.4.3):
- Every atom occupies a unique `(x, y)`.
- Every bond connects two orthogonally adjacent atoms present in `atoms`.
- Bond strength equals the number of electrons consumed on each connecting side (1–4); both sides must have equal `e ≥ 1`.
- `n ≥ 2`; `A ∈ [1, 99]`; each electron area `e ∈ [0, 4]`.

---

### 3.5 Compound Operations: Split and Fuse

#### 3.5.1 Split

A compound can be split by breaking exactly one link. The split is valid only when removing that link leaves **exactly two connected groups** of atoms (the broken link must be a bridge: no alternative path remains between the two groups). Each resulting group must independently satisfy the compound definition (`n ≥ 2` linked atoms on the orthogonal grid). A lone single atom produced by a split is an **atom**, not a compound.

#### 3.5.2 Fuse / Merge (Compound Fuser — CF)

Two compounds can be joined into one when a link is possible between at least one pair of atoms (opposite-side pairing: Top↔Bottom, Left↔Right; each connecting side has `e ≥ 1` and the electron counts match), and the two compounds' representations do not overlap:

- no two atoms occupy the same grid cell, and
- no two links share the same atom pairing.

Only **translations** are allowed during fusion; rotations or mirrors must be applied first with the Rotator / Atom Mirror components. If multiple valid fusions exist, one is chosen randomly (Section 4.6).

---

## 4. Factory Components

Factory components are organized into four categories: **Production**, **Filters**, **Enhancer**, and **Transformation**. Every component occupies one grid cell and has ports on its four sides (North, East, South, West). Each port is either an input or an output for a specific atom type (or "any").

### 4.1 Component Anatomy
```
component {
  id: string
  typeId: string        // e.g. "ee", "cs", "ap", "ef", "nf", "eh", "rotator", "atom-mirror", "reverser"
  tier: number          // unlock requirement
  x, y: number          // grid cell
  rotation: 0|90|180|270
  inputs: Port[]        // { side, elementId, capacity, buffer }
  outputs: Port[]       // { side, elementId, rate, buffer }
  recipe?: Recipe       // what this component produces
  state: Idle | Processing | WaitingInput | WaitingOutput | Error
}
```

### 4.2 Production Components

| Component | Role | Inputs | Outputs | Unlock |
|-----------|------|--------|---------|--------|
| **EE** (Electron Emitter) | Produces electrons per second | none | 4 (electron outputs) | Tech tree |
| **CS** (Core Stabilizer) | Produces element X per second | none | 2 (element X outputs) | Tech tree |
| **AP** (Atom Producer) | Combines EE and CS inputs into atoms | 1–4 EE + 1 CS | 1 (produced atom) | Tech tree |
| **AA** (Atom Accelerator) | Slams 2 same-type atoms together to create heavier atoms | 2 atoms of same type X | 1 atom with nucleus X–2X (electrons preserved) | Tech tree |

**AP Probability Distribution:**
- 50%: attach 1 electron to a randomly chosen side
- 35%: attach 2 electrons to a randomly chosen side
- 10%: attach 3 electrons to a randomly chosen side
- 5%: attach 4 electrons to a randomly chosen side
- After initial attachment, a **25% chance** to attach again to another free side; if it succeeds, the count is rerolled (1-4) for that side (theoretically all 4 sides can be filled).
- The total electrons per atom cannot exceed the connected EE's ProductionRate (cap). An AP requires one connected EE and one connected CS; otherwise it cannot produce.

**AA (Atom Accelerator) Logic:**
- Takes **2 atoms of the same type X** as input (both must have the same element number X, electrons may differ)
- Produces **1 atom** with nucleus number varying from X to 2X (where 2X < 100)
- **Probability distribution** (inverse exponential): higher chance to get atom numbers closer to X, lower chance for numbers closer to 2X
- Example distribution probabilities (normalized):
  - Result X: ~50% chance
  - Result X+1: ~30% chance
  - Result X+2: ~15% chance
  - Result X+3: ~4% chance
  - Result 2X: ~1% chance (very rare but possible)
- The **electrons** keep the same composition/arrangement from the input atoms — only the nucleus number changes
- If 2X ≥ 100, the component cannot be used (or wraps/modulo applies, per tech tree limits)

**Starter Configuration:** The game begins with 1 EE and 1 CS that produces element 1.

### 4.3 Filter Components

| Component | Role | Inputs | Outputs | Unlock |
|-----------|------|--------|---------|--------|
| **EF** (Electron Filter) | Routes to success if electron conditions met per side | 1 | 2 (success / fail) | Tech tree |
| **NF** (Nucleus Filter) | Routes to success if nucleus number matches (regardless of electrons) | 1 | 2 (success / fail) | Tech tree |

**EF Conditions:** Can specify electron count conditions for each side (Top, Right, Bottom, Left). If all specified conditions are met, the atom goes to the **success** branch; otherwise it goes to the **fail** branch.

**NF Conditions:** Matches on the atom's nucleus number (element ID) only. Electron configuration is ignored. If the number matches, the atom goes to the **success** branch; otherwise to the **fail** branch.

### 4.4 Enhancer Components

| Component | Role | Inputs | Outputs | Unlock |
|-----------|------|--------|---------|--------|
| **EH** (Electron Enhancer) | Adds 1 electron to the Top area | 1 | 1 | Tech tree |

**EH Logic:**
- Consumes **10 units** of element `X(A,0,0,0)` and outputs `X(A+1,0,0,0)` (adds 1 electron to Top).
- If the top electron area is not empty and `X` does not match, the enhancer **fails** and outputs the atom with `lowest A in position + 1`:
  - Example: `X(3,0,0,0)` → produces `X(4,0,0,0)`
  - Example: `X(2,3,3,3)` → produces `X(3,0,0,0)` (since 2 is the lowest A in position)
- Cannot exceed the **4 electron limit** per area. If an area already has 4 electrons, it outputs 4 (capped).

### 4.5 Atomic Fuser (FZ)
**FZ (Atomic Fuser)** - Fuses 2 atoms into one compound.

- Takes **2 atoms** as input (they can be of the same or different element types)
- Produces **1 compound** by fusing the 2 atoms together
- If multiple valid fusion directions are available, one is chosen **randomly** following the rules of fusing
- **Fusing rules:**
  - The resulting compound must have all atom positions on a grid with 90-degree angle links
  - Electron areas that can form links will form bonds; areas at capacity (4 electrons) cannot form additional links
  - The nucleus numbers of the 2 input atoms are combined in the resulting compound
- Use case: Creating compounds from raw atoms, enabling new synthesis pathways

### 4.6 Compound Fuser (CF)
**CF (Compound Fuser)** - Fuses 2 different compounds together.

- Takes **2 compounds** as input
- Produces **1 compound** resulting from the fusion
- **Fusing rules:**
  1. **One or more atoms can be linked** if possible (at least one atom-atom bond must form)
  2. **Links cannot overlap** - no two links can share the same grid position/direction
  3. **Atoms cannot overlap** - no two atoms can occupy the same grid cell
  4. **Only translations are available**: mirroring and rotations cannot be applied directly. Use a component (e.g., Rotator, Atom Mirror) first if reorientation is needed.
  5. If multiple outputs are possible, then **one is chosen randomly**. User should use a **Compound Filter** to check for results and split if needed.
  6. **Algorithm to determine valid combinations:**
     - Take the first component and put it in a 1-unit grid so each atom is a point and each link is a line between the points in the grid
     - Find all points/atoms that can have links (i.e., have electrons and they are not 4-linked with other atoms)
     - For each such atom, find all points/atoms in the other compound that can bound the current atom (e.g., if current has 2 electrons top and 1 electron left, find in the other atom with 2 electrons bottom or 1 electron right)
     - Translate the 2nd compound with the found atom 1 unit down in the grid, under the current atom
     - If the 2 structures have **no overlaps**, then they can link together — any overlap discards that possibility
     - Continue for all atoms in the 1st compound
     - At the end, **pick a random combination** from the successful links
     - (TODO later: weighting on success based on number of electrons)

### 4.7 Transformation Components

| Component | Input | Output | Transformation |
|-----------|-------|--------|----------------|
| **Rotator** | `X(A,B,C,D)` | `X(B,C,D,A)` | Rotates electron areas: Top←Right, Right←Bottom, Bottom←Left, Left←Top |
| **Atom Mirror** | `X(A,B,C,D)` | `X(C,B,A,D)` | Swaps Top and Bottom electrons |
| **Reverser** | `X(A,B,C,D)` | `X(D,C,B,A)` | Fully reverses all electron areas |

### 4.8 Recipes
A recipe defines what a synthesis component produces:
```
A recipe defines what a synthesis component produces:
```
recipe {
  componentTypeId: string
  inputs: [{ elementId, amount }]
  outputs: [{ elementId, amount }]
  duration: number (seconds)
  unlockTechId: string | null
}
```
Example: Transform `X(1,0,0,0)` via Rotator → `X(0,1,0,0)`, unlocks at start.

---

## 5. Connections & Transformation

- Components connect **cell-to-cell** on the square grid.
- A connection links an **output** of cell A to an **input** of adjacent cell B.
- Connections are **directional** (output → input).
- One output can feed multiple inputs (split). Multiple outputs cannot feed one input.
- Atoms do **not** physically flow as moving packets. Instead, each component specifies **what happens to each atom** it receives — a static transformation defined by its recipe.
- Buffers hold elements at each port. If a downstream input buffer is full, the upstream component cannot push (backpressure / blocked).
- Transformation is evaluated per tick: a component consumes inputs from its buffers, applies its recipe, and places outputs into its output buffers.

### 5.1 Port Rules
- A component's input port accepts only its declared atom type (or "any" for storage).
- An output port emits only its declared atom type.
- Rotation remaps which physical side (N/E/S/W) hosts which logical port.

---

## 6. Tech Tree (Tech + Exploration)

### 6.1 Structure
- A directed acyclic graph (DAG), not strictly linear — described as "tech tree with exploration."
- Each node = unlock (new component type, new recipe, or capacity upgrade).
- Unlocking a node requires:
  - **Tech points** (gained from Research Lab processing data samples), AND/OR
  - **Exploration** (visiting a ruin/research site on the map), AND/OR
  - **Prerequisite nodes** already unlocked, AND/OR
  - **Money** (earned by selling atoms/compounds)

### 6.2 Exploration
- Player moves a cursor/view over the map.
- Discovering a ruin grants a "data sample" or directly unlocks a tech node.
- Encourages expanding the grid outward to find nodes.

### 6.3 Example Tech Path
```
Start: EE, CS, AP, Rotator, Atom Mirror, Storage, Output Beacon, Pattern Match
  └─ Basic Production (2 tech points) → Reverser, EF, NF, Inventory Slots (+2), Container Capacity (+5)
        └─ Advanced Synthesis (ruin at map edge + 4 points) → EH, Higher atom numbers (10–30)
              └─ Complex Bonds (2 ruins + 8 points) → Bond strength 3–4 components
                    └─ Target Synthesis (3 ruins + 12 points) → can make target compound
```

---

## 7. Goal & Progression

### 7.1 Primary Goal
Produce the **target compound** (a specific atomic compound with defined electron configuration and bonds) and evaluate it with the **Pattern Match component**, which specifies how much of the produced compound matches the win condition. When match reaches 100%, the player wins.

The target compound's configuration is hidden until enough tech is unlocked. The player must deduce/build the chain using EE, CS, AP, EF, NF, EH, Rotator, Atom Mirror, and Reverser components.

### 7.2 Competitive Mode (post-MVP, noted for spec completeness)
- **Real-time race**: two players on separate procedurally-generated maps, same target compound, first to deliver wins.
- Leaderboard: fewest components, fastest time, least waste.
- MVP remains single-player; competitive is a separate mode sharing the same component/tech data.

### 7.3 Sandbox / Peaceful
- No enemies, no combat, no time pressure (MVP).
- Player can build indefinitely after winning (free play).

---

## 8. Inventory & Containers

### 8.1 Player Inventory
The player has an inventory with **10 slots**. Inventory slot count is upgradeable via **Inventory Upgrades** in the tech tree.

### 8.2 Components in Inventory
Components (component types such as EE, CS, AP, EF, NF, EH, Rotator, Atom Mirror, Reverser) can be **bought** and stored in the player's inventory. Each component occupies **1 inventory slot**. Stored components are available for use when building or running schematics.

### 8.3 Containers
Inventory slots can hold **containers**. A container holds atoms of the **same type** only (one element number per container).

**Container Capacity:**
- Starts at **10 atoms** per container.
- Upgradeable via **Container Upgrades** in the tech tree.

**Container Ports:**
- 1 input port.
- 1 output port.
- When full, a **full indicator** is displayed on the container.

### 8.3 Container Rules
- A container accepts atoms only of its assigned element type.
- When full, no more atoms of that type can be pushed into it; the full indicator shows.
- Atoms can be withdrawn from the container via its output port.
- If a container is empty, it can be reassigned to a different element type.

---

## 9. Money & Economy

### 9.1 Atom Money Value
Each atom has a sell value calculated as:

**`Money(X(A,B,C,D)) = X × (A + B + C + D) × max(1, number of 4s in A,B,C,D)`**

Where:
- `X` = element number (1–99)
- `A, B, C, D` = electron counts in Top, Right, Bottom, Left areas
- `number of 4s` = count of electron areas that contain exactly 4 electrons (capped at 4 per area)
- The multiplier has a minimum of 1, so atoms with electrons but no saturated areas still have value.

### 9.2 Compound Money Value
For a compound with two atoms bound together:

**`Money(M(X1, X2)) = [Money(X1) + Money(X2)] × bond_multiplier`**

Where `bond_multiplier` is the bond strength between the two atoms:
- 1 = Weak bond (circle)
- 2 = Medium bond (x)
- 3 = Strong bond (triangle)
- 4 = Most Powerful bond (square)

For compounds with more than two atoms, the money value generalizes by summing all atom money values and applying the applicable bond multipliers.

### 9.3 Selling
- Every produced atom or compound has a worth and can be **sold** to earn money.
- Selling removes the item from inventory/buffers and adds its money value to the player's balance.

### 9.4 Money Usage
Money is used for **upgrades and research**:
- Tech tree unlocks may require both **tech points** and **money**.
- Inventory slot upgrades require money.
- Container capacity upgrades require money.
- Other component capacity or speed upgrades may require money.

---

## 10. Schematix Feature

### 10.1 Overview
A **Schematic** (via the Schematix feature) is a blueprint that the user can build from a configured grid area and then **sell on the market** for money. Schematix is unlocked on the tech tree.

### 10.2 How It Works

**Step 1 — Build on Grid (or buy components):**  
The user can either build a complete arrangement of components on the square grid, **or buy components and store them in their inventory** (each component occupies 1 slot). The arrangement defines what the schematic does.

**Step 2 — Create Schematic:**  
The user presses **"Create Schematic"** and selects the grid area (bounding box) containing the components. The system analyzes the selection and generates a schematic with:

- **Requirements:** Based on the input atoms/components needed by the schematic's components (e.g., EE outputs, CS outputs, etc.)
- **Output description:** Describes what the schematic produces (e.g., "Produces X(2,0,0,0) from EE + CS inputs")

**Step 3 — Place on Market:**  
The user can list the schematic on the **market** (visible to all players) with **one price**: the **schematic price** (the seller's blueprint fee). No component cost is charged at listing time.

**Step 4 — Purchase:**  
Buyers pay only the **schematic price** (the blueprint fee) to purchase the schematic. **No component cost is paid upfront.**

**Step 5 — Usage (unlimited):**  
After purchase, the buyer can use the schematic **unlimited times**. Each time the schematic is used:

- The system checks if the required components are in the buyer's **inventory**
- If components are found in inventory, they are **consumed** (removed from inventory)
- The **component cost** is **deducted** from the buyer's money balance
- If no components are in inventory, the schematic uses components from the grid placement (if any), or fails if no components are available
- The schematic's output is produced and added to the player's buffers/inventory

**Space Requirement:** Each schematic has a space requirement (grid footprint: width × height cells) that must be available on the buyer's grid to place it after purchase.

### 10.3 Schematic Data
```
// Note: componentCost is derived from the schematic's component types and their levels.
// All components of the same type have the same price (depending on their level).
// No need to store individual component prices — the cost is calculated per usage
// based on the component types present in the schematic.

schematic {
  id: string
  name: string
  gridWidth: number        // space requirement (cells)
  gridHeight: number       // space requirement (cells)
  components: Component[]  // the component arrangement
  connections: Connection[]// links between components
  inputRequirements: AtomRequirement[] // atoms needed as inputs (per usage)
  outputDescription: string// what the schematic produces
  // componentCost is calculated from component types/levels, not stored per-component
  schematicPrice: number   // paid once at purchase (seller's fee)
  sellerId: string
  isListed: boolean        // on market or not
}
```

### 10.4 Market Flow

| Action | Cost Paid |
|--------|-----------|
| List schematic on market | Seller sets schematic price only |
| Purchase schematic | Buyer pays schematic price (blueprint fee) |
| Use schematic (each time) | Buyer pays component cost (components consumed from inventory or grid) |
| Unlimited usage | No additional schematic fee |

### 10.5 Inventory Component Usage
- Components stored in inventory (1 slot each) are automatically consumed when a schematic is used
- The component cost (as defined in the schematic's `componentCost`) is deducted from the buyer's money balance
- If inventory components are insufficient or absent, the schematic falls back to grid-placed components or fails
- After consumption, the schematic produces its outputs normally

---

## 11. Save / Load (Must-Have)

- **Autosave** every N seconds and on major events (unlock, win).
- **Manual save/load** slots.
- Save format: JSON containing grid state (components, rotations, connections), unlocked tech, resources in buffers, camera position, and game clock.
- **Storage: server file system** (Blazor Server persists save files server-side). Optional export/import as `.json` file.

---

## 11. Technical Stack (MVP)

| Layer | Choice |
|-------|--------|
| Platform | Web browser — Blazor Server (.NET 8 or later) |
| Rendering | **HTML5 Canvas 2D** (best for performance; loads image assets via Blazor + JS interop); top-down 2D |
| Grid | Infinite / procedural square grid, fixed cell size (e.g. 64×64 px) |
| Input | Mouse (click/drag to place, rotate, connect); keyboard shortcuts |
| State | Single source of truth (game state object) held in server-side circuit state |
| Save | **Server file system** persistence; JSON export/import |
| Build | .NET SDK, Blazor Server app |
| Messaging | **MediatR 12.x** (latest stable, MIT license, free via NuGet) — all user actions dispatched as commands/queries from Web → Application handlers |

No separate backend API needed for MVP — Blazor Server hosts game logic on the server. No accounts.

---

## 12. Project Structure & Architecture

The solution is split into projects by dedicated functionality. Every project has a corresponding test project.

### 12.1 Solution layout

```
ElementalSynthesis.sln
├── src/
│   ├── Core/                          (Domain layer — no external deps)
│   │   ├── Elements/
│   │   ├── Components/
│   │   ├── Recipes/
│   │   ├── GameState/
│   │   └── TechTree/
│   ├── Infrastructure/                (Data access, save/load, persistence)
│   │   ├── Persistence/
│   │   └── Map/
│   ├── Application/                   (Game logic, services, orchestration)
│   │   ├── GameEngine/
│   │   ├── Flow/
│   │   └── Services/
│   └── Web/                           (Blazor Server UI — presentation only)
│       ├── Components/
│       ├── Pages/
│       └── Services/ (UI-specific)
└── tests/
    ├── Core.Tests/
    ├── Infrastructure.Tests/
    ├── Application.Tests/
    └── Web.Tests/
```

### 12.2 Project responsibilities

| Project | Responsibility | Dependencies |
|---------|--------------|--------------|
| **Core** | Pure domain model: atom definitions, component types, recipes, game state shapes, tech tree nodes. Zero dependencies on UI, persistence, or Blazor. | None |
| **Infrastructure** | Save/load (JSON serialization), map/ruin data, element node sources, file system or blob storage abstraction. | Core |
| **Application** | Game engine: server-side tick loop (advances `Processing` component timers), transformation simulation, backpressure, recipe execution, tech unlock validation, win condition checking. Contains **MediatR handlers** (IRequestHandler) for all user actions and **pipeline behaviors** for logging. Orchestrates Core + Infrastructure. | Core, Infrastructure, MediatR |
| **Web** | Blazor Server UI: pages, components (grid, palette, tech panel, save menu), SignalR circuit handling, JS interop for canvas/input. All user actions dispatched via **MediatR** (IMediator) to Application handlers. Thin layer — delegates logic to Application. | Core, Application, MediatR |
| **Core.Tests** | Unit tests for Core domain. | Core |
| **Infrastructure.Tests** | Unit tests for persistence, serialization, map loading. | Core, Infrastructure |
| **Application.Tests** | Unit/integration tests for game engine, flow, recipes, tech tree, win condition. | Core, Infrastructure, Application |
| **Web.Tests** | Tests for Blazor UI components and pages (bUnit + xUnit). | Core, Application, Web |

### 12.3 Dependency rule

Dependencies flow one direction: `Web → Application → Infrastructure → Core`. Test projects depend on their source project plus shared test fixtures. No project references a test project.

### 12.4 State ownership

Blazor Server holds the game state in the circuit (server-side). The Web project renders UI and sends user actions (place, rotate, connect, research) to the Application layer, which mutates Core state and persists via Infrastructure. UI is a pure projection of server state.

---

## 13. Testing Strategy

**Rule:** Every project has a matching test project. All UI is tested. No exception.

### 13.1 Test pyramid

| Layer | Tooling | What is tested |
|-------|---------|----------------|
| Core.Tests | xUnit | Element definitions, component type metadata, recipe validation, money calculation formulas, game state shape, tech tree node prerequisites |
| Infrastructure.Tests | xUnit | JSON serialization/deserialization, save/load round-trip (including money, inventory, containers), map/ruin data loading |
| Application.Tests | xUnit | Game engine tick, transformation and backpressure, recipe execution, tech unlock rules, win condition detection, money earning from selling |
| Web.Tests | bUnit + xUnit | Blazor component rendering, user interactions (click place/rotate/connect), delegation to Application layer, error handling in UI |

### 13.2 Requirements

- **100% of projects** referenced in Section 12 have a test project.
- **100% of UI components/pages** in the Web project have corresponding bUnit tests.
- Tests run on every build / CI pull request; a failing test blocks merge.
- Test data/fixtures live in each test project (or a shared `Tests.Fixtures` project if needed); fixtures use fictional elements from Section 2, never real chemistry.

### 13.3 Test doubles

- Infrastructure tests use in-memory/file stubs, not real disk I/O where avoidable.
- Application tests mock Infrastructure persistence ports.
- Web tests stub the Application services so UI tests run without the full game engine.

---

## 14. MediatR & Logging Pipelines

### 14.1 MediatR (latest free version)
**Package:** `MediatR` 12.x — latest stable, MIT license, free via NuGet.

**Pattern:** Mediator. All user actions from the Blazor UI are dispatched as C# records implementing `IRequest<TResponse>` or `IRequest` via `IMediator.Send()`. Each request is handled by a dedicated `IRequestHandler<TRequest, TResponse>` in the Application project.

**Direction:** `Web → IMediator → Application handler → Core domain`. The Web project never calls Application services directly; it only sends MediatR requests.

**Example request flow:**
1. User clicks "place component" in Blazor UI.
2. Web builds `PlaceComponentCommand { ComponentTypeId, X, Y, Rotation }`.
3. `IMediator.Send(command)` routes to `PlaceComponentHandler : IRequestHandler<PlaceComponentCommand, Unit>` in Application.
4. Handler validates against Core domain rules, mutates game state, returns result.

### 14.2 Logging Pipelines (MediatR behaviors)
MediatR pipeline behaviors (`IPipelineBehavior<TRequest, TResponse>`) wrap every request handler. These are cross-cutting concerns registered in the Application (or Web) composition root.

**Required logging pipelines:**

| Pipeline | Responsibility | Log level |
|----------|---------------|-----------|
| `LoggingPipelineBehavior` | Log request start/end with request type, handler name, duration, and user/context ID | Information |
| `ErrorLoggingPipelineBehavior` | Catch unhandled exceptions in any handler, log exception details + request payload, re-throw | Error |
| `PerformancePipelineBehavior` (optional) | Warn if handler exceeds a threshold (e.g., 100ms) | Warning |

**Behavior ordering:** Logging (outermost) → Performance → Error → Handler (innermost).

### 14.3 Project references for MediatR
| Project | MediatR usage |
|---------|--------------|
| Core | None (pure domain) |
| Infrastructure | None |
| Application | `MediatR` — handlers + pipeline behaviors |
| Web | `MediatR` + `MediatR.Extensions.Microsoft.DependencyInjection` — `IMediator` registration and dispatch |
| Application.Tests | `MediatR` — test handlers directly |
| Web.Tests | `MediatR` — verify `IMediator.Send` is called with correct requests |

---


## 15. UI / Screens (MVP)

**Rendering:** HTML5 Canvas 2D (best for performance; loads component/element image assets). Top-down 2D view.

1. **Main Menu** — New Game, Load, Options, Quit.
2. **Game View** — Top-down grid, component palette sidebar, tech tree panel, resource counters (money, tech points), mini-map.
3. **Inventory Panel** — 10 inventory slots, container management (view contents, capacity, full indicator), container upgrades.
4. **Build Mode** — Select component from palette → click cell to place → click port to start connection → click target port to finish.
5. **Tech Panel** — Show unlocked nodes, available unlocks, tech points, exploration sites found.
6. **Pause / Save Menu** — Save, load, settings, return to main menu.

**UI testing:** Every Blazor component and page in the Web project is covered by tests in `Web.Tests` using bUnit + xUnit. UI is treated as a pure projection of server state; tests verify rendering, user interactions (place, rotate, connect), and that actions correctly delegate to the Application layer.

---

## 16. Data Structures (for implementation)

```json
{
  "version": 1,
  "meta": { "seed": "...", "playTime": 12345, "win": false, "money": 0 },
  "grid": {
    "type": "infinite_procedural",
    "cellSize": 64,
    "generatedChunks": [{ "chunkX": 0, "chunkY": 0, "atoms": [...] }],
    "cells": [ { "x": 10, "y": 20, "componentId": "c1", "rotation": 90 }, ... ]
  },
  "components": {
    "c1": { "typeId": "ee", "productionRate": 2.0, "state": "idle", "buffer": [] },
    "c2": { "typeId": "cs", "elementNumber": 1, "productionRate": 1.0, "state": "idle", "buffer": [] },
    "c3": { "typeId": "ap", "eeInputCount": 1, "csInputCount": 1, "state": "processing", "progress": 0.4 },
    "c4": { "typeId": "ef", "conditions": { "top": 1, "right": null, "bottom": null, "left": null }, "state": "idle", "buffer": [] },
    "c5": { "typeId": "nf", "targetNumber": 5, "state": "idle", "buffer": [] },
    "c6": { "typeId": "eh", "state": "idle", "buffer": [] },
    "c7": { "typeId": "rotator", "state": "idle", "buffer": [] },
    "c8": { "typeId": "pattern-match", "targetCompoundId": "target-1", "matchScore": 0.75 }
  },
  "connections": [
    { "from": { "componentId": "c1", "side": "e" }, "to": { "componentId": "c3", "side": "w" } }
  ],
  "atoms": [ { "number": 1, "electrons": { "top": 1, "right": 0, "bottom": 0, "left": 0 } }, ... ],
  "recipes": [ ... ],
  "tech": { "points": 5, "unlocked": ["basic-production"], "exploredRuins": ["ruin-7"] },
  "inventory": {
    "slotCount": 10,
    "slots": [
      { "slotId": 0, "containerId": null },
      { "slotId": 1, "containerId": "cont-1" }
    ]
  },
  "containers": {
    "cont-1": { "elementNumber": 1, "count": 7, "capacity": 10, "isFull": false }
  },
  "target": { "compoundId": "target-1", "delivered": false },
  "camera": { "x": 0, "y": 0, "zoom": 1 }
}
```

---

## 17. Resolved — Engine tick / concurrency

**Decision:** Hybrid model.

- **Immediate user actions** (place, rotate, connect, research, save) → dispatched as MediatR commands from Blazor Web → handled synchronously in Application handlers → state mutated and persisted immediately.
- **Time-based component processing** (Combiner duration, Reactor duration, etc.) → advanced by a **server-side game tick loop** running on the Blazor Server circuit. Each tick (configurable interval, default 100ms–1s) iterates all components in `Processing` state, decrements their remaining time, and completes recipes when the timer reaches 0, moving outputs into buffers.
- The tick runs only while a user circuit is connected; it pauses when no user is connected (Blazor Server circuit lifetime).
- Components can be `Idle`, `Processing` (timer running), `WaitingInput` (needs more inputs), `WaitingOutput` (downstream buffer full), or `Error`.

This means a Combiner with `duration: 5s` will sit in `Processing` for 5 seconds of server tick time, then output its compound — even if the player does nothing during those 5 seconds.

---

## 18. Implementation Milestones (for later)

1. **M1 — Solution & Core domain (Core-first testing):** Create solution with Core, Infrastructure, Application, Web projects + matching test projects. Add MediatR 12.x to Web and Application. Define atoms (1–99), electron areas (top/right/bottom/left), bonds/links, factory components (EE, CS, AP, EF, NF, EH, Rotator, Atom Mirror, Reverser, Pattern Match), recipes, game state, tech tree. Core.Tests written and passing first.
2. **M2 — MediatR wiring & grid placement (Blazor UI, Canvas 2D):** Register `IMediator` in Web. All user actions (place, rotate, connect) dispatched as MediatR commands to Application handlers. Blazor Server infinite/procedural grid view, place all component types, rotate components. Canvas 2D rendering with image assets. Web.Tests cover placement interactions and MediatR dispatch.
3. **M3 — Inventory & Containers:** Implement player inventory with 10 slots, container system (holds same-type atoms, capacity 10, upgradeable via tech tree), container input/output ports, full indicator when at capacity. Core.Tests cover container logic (capacity, type enforcement, full state).
4. **M4 — Money & Selling:** Implement money system with atom money formula (X × sum of electrons × count of 4s), compound money formula with bond multiplier, selling items for money, money balance tracking. Core.Tests cover money calculation logic.
5. **M5 — Production components (EE, CS, AP):** Implement Electron Emitter (x electrons/second, 4 outputs), Core Stabilizer (element X/second, 2 outputs), Atom Producer (1–4 EE + 1 CS input, probability-based electron attachment). Application.Tests cover production logic and AP probability distribution.
6. **M6 — Server-side game tick loop:** Implement the circuit-bound tick that advances `Processing` components, production timers, and component state transitions. Application.Tests cover tick simulation.
7. **M7 — Filter components (EF, NF):** Implement Electron Filter (per-side electron conditions → success/fail branch) and Nucleus Filter (nucleus number match → success/fail branch). Application.Tests cover filter routing logic.
8. **M8 — Enhancer component (EH):** Implement Electron Enhancer (consumes 10× X(A,0,0,0), outputs X(A+1,0,0,0), failure logic with lowest A + 1, 4-electron cap). Application.Tests cover enhancer transformation logic.
9. **M9 — Connections & transformation:** Directional links, atom buffers, backpressure/blocked, static recipe-based transformation (no packet flow). Rotator/Atom Mirror/Reverser transformations. Application.Tests cover transformation simulation.
10. **M10 — Recipes & synthesis:** Component transformations per recipes. Application.Tests cover recipe execution.
11. **M11 — Tech tree:** Unlock nodes with tech points; UI panel. Include Inventory Upgrades, Container Upgrades, and money-cost nodes. Core.Tests + Application.Tests cover tech rules.
12. **M12 — Exploration:** Map ruins, data samples, tech unlocks via exploration on infinite/procedural grid. Infrastructure.Tests cover chunk generation and map loading.
13. **M13 — Win condition:** Pattern Match component evaluates target compound match against win condition.
14. **M14 — Save/load:** Server file system persistence; JSON export/import. Include inventory, container, and money state in save format. Infrastructure.Tests cover round-trip persistence.
15. **M15 — Logging pipelines:** MediatR pipeline behaviors (logging, error logging, performance) implemented in Application and covered by tests.
16. **M16 — Polish & full test coverage:** Visuals, tooltips, main menu, 100% UI test coverage (Core-first order maintained), competitive groundwork (real-time race, post-MVP).

---

**How to use this spec:** Any LLM working on this project should read `GAME_SPEC.md` first. It contains the full design. When implementation begins, refer to Section 16 (data structures), Section 18 (milestones), and Section 14 (MediatR & logging pipelines).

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
- Atoms are produced by the factory network and are the base inputs for compounds and sales.

### 2.2 Electron Areas
Each atom has electrons distributed across **4 areas**:
- **Top**
- **Right**
- **Bottom**
- **Left**

Each area can hold **0 to 4 electrons**. Orientation matters: an atom with 1 electron on the left is **not** the same as an atom with 1 electron on the right, top, or bottom.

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

### 2.6 The Build Grid and Exploration
- The factory is built on an **infinite square grid**; there is no fixed boundary and no separate world map or map-node layer.
- Atoms are not harvested from map cells. They are produced by the factory network (starting with the preplaced EE + CS + AP + CON starter network) and stored in containers or inventory.
- Exploration is provided by the **Atlas** (Section 6.2), an infinite grid of revealed and explored nodes with prizes. There are no map ruins, research sites, or data samples.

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
- In the formal notation, atoms are listed **top-left first** (descending Y, then ascending X), so the origin atom is index 1. Link indices `(i, j)` refer to that order.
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

The same two atoms vertically bound (the top-left atom is the origin):

```
{ ((0,0) 1 156, (0,-1) 1 156), ((1,2)) }
```

- Atom 1 at `(0,0)` is the top atom; atom 2 at `(0,-1)` is below it → atom 1 **Bottom** ↔ atom 2 **Top**.
- This is a **different compound** from the horizontal one because orientation/disposition differs.

#### 3.4.6 JSON serialization (save/load)

For persistence (Section 11.1 / Section 16), a compound serializes to:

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

A compound can be split by breaking exactly one link. The split is valid only when removing that link leaves **exactly two connected groups** of atoms (the broken link must be a bridge: no alternative path remains between the two groups). Each resulting group with two or more atoms must independently satisfy the compound definition (`n ≥ 2` linked atoms on the orthogonal grid) and is normalized; a lone single atom produced by a split is an **atom**, not a compound. The **Compound Splitter (CSP, Section 4.12)** performs this operation.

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

Each placed component also keeps a runtime **processing log**: every processed atom/compound adds an entry with a UTC timestamp and what happened (including the atom/compound involved). The Production panel header shows a log icon for the selected component; clicking it opens that component's log in a centered popup on screen.

### 4.2 Production Components

| Component | Role | Inputs | Outputs | Unlock |
|-----------|------|--------|---------|--------|
| **EE** (Electron Emitter) | Supplies an electron charge cap to AP | none | 4 (charge-cap outputs to AP) | Tech tree |
| **CS** (Core Stabilizer) | Produces element X per second | none | 1 (element X output, side configurable per instance) | Tech tree |
| **AP** (Atom Producer) | Combines EE and CS inputs into atoms | 1 EE + 1 CS | 1 (produced atom) | Tech tree |
| **AA** (Atom Accelerator) | Slams 2 same-type atoms together to create heavier atoms | 2 atoms of same type X | 1 atom with nucleus X–2X (electrons preserved) | Tech tree |
| **AC** (Atom Collider) | Collides 2 same-nucleus atoms into 1 atom with summed electron areas | 2 atoms of the same nucleus X | 1 atom with nucleus X (each side is the sum, max 4) | Start |

**AP Probability Distribution:**
- 50%: attach 1 electron to a randomly chosen side
- 35%: attach 2 electrons to a randomly chosen side
- 10%: attach 3 electrons to a randomly chosen side
- 5%: attach 4 electrons to a randomly chosen side
- After initial attachment, a **25% chance** to attach again to another free side; if it succeeds, the count is rerolled (1-4) for that side (theoretically all 4 sides can be filled).
- The total electrons per atom cannot exceed the connected EE's upgrade level (charge cap). An AP requires exactly one connected EE and one connected CS; otherwise it cannot produce.
- EE does not create movable electron items. Each of its four outputs can supply the same charge cap to a separate AP, and each AP accepts only one EE input.

**AA (Atom Accelerator) Logic:**
- Takes **2 atoms of the same type X** as input (both must have the same element number X, electrons may differ)
- Produces **1 atom** with nucleus number varying from X to 2X (where 2X < 100)
- **Probability distribution** (inverse exponential): `P(Q) = r^(Q−X) / Σ(i=0..X) r^i` with `r = 0.6`, for `Q ∈ [X, 2X]`. Higher chance to get atom numbers closer to X, lower chance for numbers closer to 2X.
- Example probabilities: X=1 → P(1)=62.5%, P(2)=37.5%; X=10 → P(10)≈40.15%, P(11)≈24.09%, …, P(20)≈0.24% (very rare but possible)
- The **electrons** keep the same composition/arrangement from the input atoms — only the nucleus number changes
- If 2X ≥ 100, the component cannot be used (or wraps/modulo applies, per tech tree limits)

**AC (Atom Collider) Logic:**
- Takes **2 atoms with the same nucleus number X** as input. A pair with different nucleus numbers fails: both atoms are discarded and no output is produced.
- Produces **1 atom** that keeps nucleus number X.
- Each electron area of the result is the sum of the same area on both inputs, capped at 4: `Top = min(4, a1.Top + a2.Top)`, and likewise Right, Bottom and Left.
- Takes **10 seconds** per collision. The **AC Time Reduction** tech lowers this by 0.01s per level (max 99 levels).

**Starter Configuration:** The game begins with a preplaced EE + CS + AP + CON starter network; the CS produces element 1. Component-specific tech unlocks govern placing additional EE, CS and AP instances.

### 4.3 Filter Components

| Component | Role | Inputs | Outputs | Unlock |
|-----------|------|--------|---------|--------|
| **EF** (Electron Filter) | Routes to success if electron conditions met per side | 1 | 2 (success / fail) | Start |
| **NF** (Nucleus Filter) | Routes to success if nucleus number matches (regardless of electrons) | 1 | 2 (success / fail) | Start |

**EF Conditions:** Can specify electron count conditions for each side (Top, Right, Bottom, Left). If all specified conditions are met, the atom goes to the **success** branch; otherwise it goes to the **fail** branch.

**NF Conditions:** Matches on the atom's nucleus number (element ID) only. Electron configuration is ignored. If the number matches, the atom goes to the **success** branch; otherwise to the **fail** branch.

### 4.4 Enhancer Components

| Component | Role | Inputs | Outputs | Unlock |
|-----------|------|--------|---------|--------|
| **EH** (Electron Enhancer) | Adds 1 electron to the Top area | 1 | 1 | Tech tree |
| **LE** (Link Enhancer) | Creates one possible link between two atoms of a compound | 1 | 1 | Start |
| **CE** (Compound Enricher) | Adds electrons to a random 0-electron side of a compound, with a chance to break it | 1 compound | 1 compound (none when broken) | Start |
| **CH** (Compound Enhancer) | Joins an atom with a compound on a random possible link | 1 atom + 1 compound | 1 compound | Start |

**EH Logic:**
- Consumes **10 identical atoms** (same nucleus number and same electron configuration) and outputs **1 atom**.
- The first atom becomes the **template**. Each following atom that is identical to the template is consumed; a non-matching atom is discarded and becomes the new template.
- The output adds **1 electron to the Top area** (capped at 4). The other electron areas and the nucleus number are unchanged:
  - Example: 10× `X(2,0,0,0)` → `X(3,0,0,0)`
  - Example: 10× `X(3,1,0,2)` → `X(4,1,0,2)`

**LE Logic:**
- Accepts **1 compound** and outputs **1 compound**. The LE is available from game start.
- A **possible link** exists between two atoms of the compound when they are orthogonally adjacent, neither facing side is already used by a bond, and both facing sides have the same electron count `e` in 1–4 (Section 3.4.3). The created bond has strength `e`; the atoms' electron areas are unchanged, since all `e` electrons on each side are committed to the bond.
- Each operation creates **exactly one link**, chosen uniformly at random when several are possible. Compounds with no possible link are passed through **unchanged**.
- Takes **10 seconds** per compound. The **Compound Filter Time Reduction** tech lowers this by 0.03s per level (max 300 levels, leaving 1 second at maximum).

**CE Logic:**
- Accepts **1 compound** and outputs **1 compound**. Available from game start.
- Targets every atom side with **0 electrons**: one is chosen uniformly at random. If the compound has no 0-electron side, it passes through **unchanged**.
- One operation has two outcomes:
  - **Success** (50% base): the chosen side gains a random **1–4 electrons** (an area holds at most 4).
  - **Break** (the remainder): the compound is **destroyed** and nothing is output.
- The **CE Success Chance** tech raises the success chance by 1% per level (45 levels max), from 50% up to 95%.
- Takes **10 seconds** per compound. The **Compound Filter Time Reduction** tech lowers this by 0.03s per level (max 300 levels).

**CH Logic:**
- Accepts **1 atom and 1 compound** (2 inputs, 1 output) and is available from game start. The two input sources must include an atom-capable output and a compound-capable output; generic matter outputs from containers or Splitters count as either. Incoming matter is queued by its actual atom/compound shape, with independent atom and compound queues so one kind filling up never blocks delivery of the other.
- A **possible link** attaches the atom in an empty orthogonally adjacent grid cell to a compound atom side that has 1–4 electrons and is not already used by a bond, where the atom's opposite side has the same electron count `e`; the new bond has strength `e` (Section 3.4.3). Atoms are not rotated or mirrored.
- Each operation takes **1 second** (fixed, with no time-reduction tech). If several possible links exist, one is chosen uniformly at random.
- On success the joined compound is output and becomes the last successful preview. If no link is possible, the atom is **dropped** and the compound **waits for a new atom** to try again. The production inspector shows both the current compound held by the CH (processing, waiting, or queued) and the last successful result.

### 4.5 Atomic Fuser (FZ)
**FZ (Atomic Fuser)** - Fuses 2 atoms into one compound.

- Takes **2 atoms** as input (they can be of the same or different element types)
- Produces **1 compound** by fusing the 2 atoms together
- If multiple valid fusion directions are available, one is chosen **randomly** following the rules of fusing
- **Fusing rules:**
  - The resulting compound must have all atom positions on a grid with 90-degree angle links
  - Electron areas that can form links will form bonds: a side links when it has 1–4 electrons and the opposite side of the other atom has the same count; a side already used by a bond cannot link again
  - The nucleus numbers of the 2 input atoms are combined in the resulting compound
  
**FZ Implementation:**
- Atoms may have different nucleus numbers; both keep their electron configuration in the resulting compound.
- Bond strength equals the matched electron count. If several opposite-side pairings are possible, one is chosen at random.
- If no pairing is possible, both atoms are discarded.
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
     - At the end, **pick one combination uniformly at random** from the successful links; the matched electron count does not weight the choice

**CF Implementation:**
- Only translations of the second compound are tried; sides already used by a bond are never reused, and placements where atoms overlap are rejected.
- The initiating atom pair forms one bond whose strength equals the matched electron count; all existing bonds inside both compounds are preserved.
- If several placements are valid, one is chosen uniformly at random, regardless of the matched electron count. If none is valid, both compounds are discarded.

### 4.7 Transformation Components

| Component | Input | Output | Transformation |
|-----------|-------|--------|----------------|
| **Rotator** | `X(A,B,C,D)` | `X(B,C,D,A)` | Rotates electron areas: Top←Right, Right←Bottom, Bottom←Left, Left←Top. The component can also be configured counter-clockwise: `X(D,A,B,C)` |
| **Atom Mirror** | `X(A,B,C,D)` | `X(C,D,A,B)` | Swaps Top↔Bottom and Left↔Right electrons |
| **Reverser** | `X(A,B,C,D)` | `X(D,C,B,A)` | Fully reverses all electron areas |

Rotator, Atom Mirror and Reverser each have one input and one output, with a maximum of two connectors.

### 4.8 Recipes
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

### 4.9 Compound Filters

Compound filters accept **compounds** (not single atoms) and route each compound to a **success** or **fail** output after a processing delay. The success and fail output roles are fixed: the first role slot is success and the second is fail. Removing an output connector leaves the remaining connector on its existing role, and a new output connector takes the lowest free role slot. On the grid, connected success outputs are marked with a green ✓ badge and fail outputs with a red ✕ badge.

| Component | ID | Success condition | Configuration |
|-----------|----|-------------------|---------------|
| **Compound Number Filter** | CNF | The compound contains an atom whose nucleus number satisfies the condition | any / exact / less / more, value 1–99 |
| **Compound Length Filter** | CLF | The compound's atom count satisfies the condition | any / exact / less / more, value 1–99 |
| **Compound Cyclic Filter** | CCF | The compound's bond graph contains a cycle | none |
| **Compound Bound Filter** | CBF | The compound's total bond count satisfies the condition | any / exact / less / more, value 1–10000 |
| **Compound Shape Filter** | CSF | The compound matches the drawn skeleton | exact / contains mode; per-link strength * or 1–4 |
| **Compound Inert Filter** | IF | The compound has no open link | none |

- Conditions use the same modes as EF/NF: `any` always matches, `exact` compares equality, `less` and `more` are strict comparisons.
- A filter left on `any` routes every compound to success.
- The Shape filter matches a skeleton drawn by the user on a grid: each drawn line is a link between two adjacent atoms, and every link can require a bond strength (`*` any, or 1–4). Matching is orientation-exact (no rotation or mirroring). In `exact` mode the compound must have exactly the drawn atoms and links; in `contains` mode the skeleton may appear anywhere inside a larger compound.
- The Inert filter considers an atom side *open* when it has 1–4 electrons and is not already used by an existing bond. A compound with no open link is inert: it goes to **success**. A compound with at least one open link goes to **fail**.
- All compound filters are available from game start.
- Each filter takes **10 seconds** per compound. The **Compound Filter Time Reduction** tech lowers this by 0.03s per level (max 300 levels, leaving 1 second at maximum).

### 4.10 Pattern Match (Win Condition)

The Pattern Match component (PM) accepts **compounds** and compares each one with the **win compound**. It has **1 input** and **3 fixed output roles**:

| Output role | Condition |
|-------------|-----------|
| 1st (**fail**) | No match |
| 2nd (**success**) | Partial match |
| 3rd (**win**) | Full match |

Matching treats a compound as a graph and tests whether the tested compound is a **subcompound** of the win compound.

#### 4.10.1 Definitions

- A compound is a graph `G = (V, E)`: `V` is the set of atoms at unique grid positions, each with a nucleus number and four electron counts (Top, Right, Bottom, Left); `E` is the set of links between orthogonally adjacent atoms.
- **Normalization** translates only: the top-left atom (highest Y, then lowest X) becomes `(0,0)` and atoms are ordered top-left first (descending Y, then ascending X). Rotation and mirroring are not normalized away.
- **Atom match** `a ≡ b`: same nucleus number and same Top/Right/Bottom/Left electron counts.
- **Link match**: a link exists between the two mapped positions in the win compound. Bond strength and endpoint order are ignored.
- Atom positions are assumed unique, as required by §3.4.3.
- **Minimum size**: a tested compound must have at least **3 atoms and 2 links** to match; smaller compounds always route to fail (no match).

#### 4.10.2 Algorithm

```
Match(T, W):
  T ← Normalize(T); W ← Normalize(W)
  if V(T) is empty or V(W) is empty or |V(T)| > |V(W)|: return NoMatch

  index ← map position → atom for every atom in W
  links ← set of unordered position pairs for every link in W

  o ← first atom of T                    # origin, (0,0) after normalization
  for each candidate c in V(W):           # normalized order
      if not (o ≡ c): continue
      offset ← (c.X - o.X, c.Y - o.Y)
      mapping ← empty

      for each atom a in V(T):
          p ← (a.X + offset.X, a.Y + offset.Y)
          if index has no atom at p or not (a ≡ index[p]): reject candidate
          mapping[a] ← p

      for each link (a, b) in E(T):
          if {mapping[a], mapping[b]} is not in links: reject candidate

      # embedding found
      return FullMatch if |V(T)| = |V(W)| and |E(T)| = |E(W)| else PartialMatch

  return NoMatch
```

- Because the origin fixes the offset, every other atom's target position is determined; only origin candidates need to be tried.
- The first successful embedding is returned. Classification depends only on atom and link counts, so every embedding yields the same outcome.
- **Partial match**: the whole tested compound embeds in the win compound as a proper subcompound.
- **Full match**: the tested compound is identical to the win compound (same atom and link counts).

#### 4.10.3 Complexity

With `n = |V(T)|`, `m = |V(W)|` and `e = |E(T)|`, at most `m` origin candidates are tried, each costing `O(n)` atom comparisons and `O(e)` link lookups against a hash set: `O(m · (n + e))` time and `O(m + |E(W)|)` space.

#### 4.10.4 Routing

- Output connectors use fixed role slots: the first is **fail**, the second **success**, the third **win**. Removing an output connector leaves the remaining connectors on their existing roles, and a new output connector takes the lowest free role slot.
- When no win compound is configured, every tested compound is routed to fail.
- A compound stays queued on an output until that output role has a connector and its target can accept the compound.
- Each scan takes **20 seconds** per compound (fixed, with no time-reduction tech). The **Pattern Insight** power-up reduces scans that start while it is active to **5 seconds**; the speed is snapshotted when the scan starts.
- Every partial match is stored in the player's **Codex** page as a distinct compound; repeat discoveries increment that compound's found count. Codex entries are saved per player.

The win compound (also called the god compound) is one per server and is shared by all players. Pattern Match is available from game start.

### 4.11 Splitter (SPL)

The Splitter accepts **matter** (atoms or compounds) on **1 input** and forwards it to **2 fixed output roles** (output 1 and output 2). Each item goes to the next output in round-robin order; when that output is blocked (its buffer is full or its target cannot accept the item), the item goes to the other output. Removing an output connector leaves the remaining connector on its existing output role, and a new output connector takes the lowest free role slot. When both outputs are blocked, items wait in the Splitter. It performs no transformation and has no configuration; it is available from game start.

### 4.12 Compound Splitter (CSP)

The Compound Splitter accepts **1 compound** on **1 input** and breaks exactly one bridge bond (Section 3.5.1) into **2 pieces** on **2 fixed output roles** (piece 1 and piece 2). It has no configuration, performs no timed processing, and is available from game start.

- If several bridge bonds exist, one is chosen uniformly at random.
- Piece 1 is the group containing the original compound's top-left atom (highest Y, then lowest X); piece 2 is the other group. Each piece with two or more atoms is normalized into a valid compound; a lone single atom piece is an **atom** item.
- Compounds with no bridge bond (for example, cyclic compounds) pass through unchanged on piece 1; piece 2 receives nothing.
- Both output roles carry generic matter and may connect to atom-only or compound-only inputs; delivery is checked per item and incompatible pieces wait on their output role (Section 5.1).
- Removing an output connector leaves the remaining connector on its existing role, and a new output connector takes the lowest free role slot.

---

## 5. Connections & Transformation

- Components connect **cell-to-cell** on the square grid.
- A connection links an **output** of cell A to an **input** of adjacent cell B.
- Connections are **directional** (output → input).
- One output can feed multiple inputs (split). Multiple outputs cannot feed one input.
- Multi-output components have fixed output role slots (filters and Pattern Match: success/fail/win as applicable; Splitter: output 1/2; Compound Splitter: piece 1/2). Removing an output connector leaves the remaining connectors in their existing roles. A new output connector takes the lowest free role slot.
- Moving a component re-routes its connectors while preserving connector creation order and every connector's output role; a failed move leaves both unchanged.
- Copying, pasting, saving and placing blueprints preserve connector creation order and fixed output roles.
- Creating a connector fails without changing the network when no free route exists; enclosed or unreachable ports terminate the search instead of blocking the game operation.
- Atoms do **not** physically flow as moving packets. Instead, each component specifies **what happens to each atom** it receives — a static transformation defined by its recipe.
- Buffers hold elements at each port. If a downstream input buffer is full, the upstream component cannot push (backpressure / blocked).
- Transformation is evaluated per tick: a component consumes inputs from its buffers, applies its recipe, and places outputs into its output buffers.
- Processing components route their outputs through connectors to any compatible input - another processing component or a storage container - so processor-to-processor chains are supported.
- CS→AP nucleus transfers run before AP production, and AP→container atom transfers run after the other output routes in each 0.1-second substep; each route family is evaluated once per substep.

### 5.1 Port Rules
- A component's input port accepts only its declared atom type (or "any" for storage).
- An output port emits only its declared atom type.
- Container, Splitter and Compound Splitter outputs carry generic matter and may connect to atom-only or compound-only inputs. Delivery is checked per item: incompatible matter remains queued upstream instead of being consumed or dropped.
- Rotation remaps which physical side (N/E/S/W) hosts which logical port.
- Ports are selectable for connection only while their component is selected (or a connector is already pending), so ports never block selecting or moving an unselected component.
- A Core Stabilizer's single output side is chosen by clicking any of its four ports while no connector is attached; once connected, the side is locked until the connector is removed.

---

## 6. Tech Tree and Exploration

### 6.1 Structure
- A directed acyclic graph (DAG), not strictly linear.
- Each node = unlock (new component type, new recipe, or capacity upgrade).
- Unlocking a node requires its **prerequisite nodes** (if any) to be unlocked and costs **money** (earned by selling atoms/compounds). Tech nodes do not cost tech points or research atoms; there is no Research Lab, data-sample, or map-ruin progression system.
- Repeatable upgrade nodes can be purchased multiple times up to their maximum level. Some nodes are free.
- Atlas Upgrade prizes grant one free level to a randomly chosen repeatable tech node (Section 6.2).

### 6.2 Exploration (Atlas)
- Exploration takes place entirely on the **Atlas** page; there is no separate world-map cursor or map-ruin layer.
- Exploring outward from the origin reveals and unlocks new Atlas nodes.

**Atlas (infinite exploration grid):**
- The Atlas page shows a draggable viewport of the grid that can also be panned with the arrow controls. Its zoom levels show 11×11, 25×25 or 50×50 cells; the 50×50 overview draws only revealed/explored nodes over a grid background.
- The atlas is an infinite grid centred on the origin `(0, 0)`, which starts explored.
- A node is **revealed** when the player can see it but has not been there (its prize is still there), and **explored** once visited (its prize is taken).
- Every node within **Manhattan distance 4** of the origin or of any explored node is revealed.
- A node can be explored only when it is revealed, not yet explored, and **orthogonally adjacent** to an explored node.
- Exploring costs **`100 × Manhattan distance from origin`** money.
- Rarity is fixed when both coordinates are multiples of 5 (Rare), 10 (Epic), 50 (Legendary) or 100 (Mythic), with the larger divisor winning. Other nodes roll on reveal with per-100 chances: 1 Mythic, 4 Legendary, 15 Epic, 30 Rare, 50 Normal.
- Each revealed node gets a prize: money, power-up, upgrade, compound, component or special. Prizes are generated per player and hidden until the node is explored; Rare and Epic nodes also roll a 25% quest chance when explored (Section 28). Money is granted on exploration. Power-up prizes use the existing Legendary/Mythic odds, roll one of the thirteen concrete power-ups uniformly, and store their tier and payload in the prize detail: Legendary nodes grant the small tier and Mythic nodes grant the big tier. Upgrade prizes grant one free level to a randomly chosen repeatable tech node (capped at its maximum level). Compound prizes deliver a random connected compound inside a Matter Container at the player's current container capacity. Component prizes deliver a random catalog component instance. Compound and component prizes go to free inventory slots; when the inventory is full they are queued persistently and delivered automatically as soon as a slot becomes free. Special prizes remain placeholders for future systems.
- Revealed/explored nodes and their prizes, plus queued inventory prizes, are saved with the player's progress. Surveyor's Charter (Section 26) halves the money cost of each successful exploration while active.

### 6.3 Component Unlock Path
```
Start: components without a specific unlock node, plus the preplaced EE + CS + AP + CON network
  ├─ Electron Emitter Unlock → EE
  ├─ Core Stabilizer Unlock → CS
  └─ EE + CS prerequisites → Atom Producer Unlock → AP
       ├─ Atom Accelerator Unlock → AA
       │    └─ Enhancer Unlock → EH
       └─ Atomic Fuser Unlock → FZ
            └─ AA + FZ prerequisites → Compound Fuser Unlock → CF
```

The Schematix Market node (`schematix_unlock`, 500 money) requires both Electron Emitter Unlock and Core Stabilizer Unlock and unlocks schematic creation and market purchasing.

The starter network is already placed; unlocks govern additional placement. EF, NF, Reverser and other components without a specific unlock node remain available at start in the current progression model.

### 6.4 Development Debug
In the **Development** environment the Tech page shows a **Playergod** button that unlocks and maxes every tech node for free (repeatable nodes go to their maximum level; nodes without a maximum reach at least level 1). It is a development-only cheat and is never shown in Production.

---

## 7. Goal & Progression

### 7.1 Primary Goal
Produce the **target compound** (a specific atomic compound with defined electron configuration and bonds) and evaluate it with the **Pattern Match component**. PM compares the produced compound with the win compound and routes it to fail (no match), success (the produced compound is a subcompound) or win (the produced compound is identical). Reaching the win output wins the game.

The target compound's configuration is hidden until enough tech is unlocked. The player must deduce/build the chain using EE, CS, AP, EF, NF, EH, Rotator, Atom Mirror, and Reverser components.

### 7.2 Competitive Mode (post-MVP, noted for spec completeness)
- **Real-time race**: two players on separate factory grids, same target compound, first to deliver wins.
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

- A grid selection (one component or an area selection) can be moved to inventory with the grid's move-to-inventory button. Connectors attached to moved components are permanently removed, not stored. Locked components stay on the grid.
- Stored components can be restored from the Inventory page. Restore reuses the component's original grid cell when it is still available; otherwise it uses the first free cell and shows a warning with the location used.

### 8.3 Containers
Inventory slots can hold **containers**. A container stores atoms and compounds; different element numbers may be mixed in one container.

**Container Capacity:**
- Starts at **50 stored items** per container (an atom or a whole compound counts as one item).
- Upgradeable via the **Container Capacity** node in the tech tree (+10 items per level).

**Container Ports:**
- 1 input port and 1 output port, each on any side. A side cannot be both an input and an output.
- When full, a **full indicator** is displayed on the container.

### 8.4 Container Rules
- A container accepts atoms and compounds until its capacity is reached.
- When full, no more items can be pushed into it; the full indicator shows.
- Stored items are withdrawn in FIFO order via the output port.
- A container can be **purged** (emptied) in one action from its inspector on the grid or from the Inventory page. Purging removes every stored atom/compound but keeps the container and its capacity.
- Selling an inventory container consumes the container and its contents, pays the normal contents value (including active sale bonuses, Section 9.3) and grants every matching container-sale power-up recipe reward (Section 26.4).
- Moving a **full** container from the grid to inventory — manually or via Magic Gnomes — increments the persistent lifetime move counter. Every 100 lifetime full-container moves grants a small 30-charge Magic Gnomes power-up; the counter repeats.

### 8.5 Container Alarms

An **alarm** is a configurable add-on owned by a placed Matter Container. It is not a grid component, occupies no cell or inventory slot, and has no ports or tech unlock. A container can have any number of alarms, including multiple alarms with the same condition.

- Conditions are **Count changed**, **Count > x**, **Is full**, and **Is not empty**. The threshold `x` is a selectable integer greater than or equal to 0, and the comparison is strict. `Is full` uses the container's current item count and capacity; `Is not empty` means its item count is greater than 0.
- Adding an alarm never evaluates it immediately. Alarms are evaluated only after a successful mutation that changes the stored item count: insertion, withdrawal, or a non-empty purge. Rejected insertions/withdrawals, empty purges, capacity-only changes, alarm configuration changes and save restoration do not evaluate alarms.
- `Count changed` becomes true after every such mutation. The other conditions use the count and capacity immediately after the mutation.
- A qualifying change triggers an inactive alarm. A triggered alarm **latches**: later changes never create a duplicate notification, and the notification remains even if its condition subsequently becomes false.
- The game page has a dedicated **Alarms** panel. It lists every triggered alarm on a placed container with its container and condition; multiple triggered alarms on one container appear as separate entries. Clicking an entry acknowledges that alarm, removes its notification and selects the container in the grid and Production details view. A later qualifying content change can trigger it again.
- Alarms can be configured and removed for the currently selected placed container in the same panel. Removing an alarm also removes its latched notification.
- Alarm evaluation is suspended while its container is stored in inventory, and its notifications are hidden from the grid Alarms panel. Configurations and latched notifications remain attached to the container and resume when it is restored to the grid.
- Save/load preserves each alarm's identity, condition, threshold and latched state without evaluating it against restored contents. Copy/paste and blueprints preserve alarm configurations as fresh, untriggered alarms with new identities; stored contents and latched notifications are not copied.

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
- Active power-up sale bonuses apply to **all** sale paths (container sales, atom sales and compound sales): Useless adds +25% and Market Boom adds +25%. The two bonuses stack additively (both active = +50% total, multiplier 1.5). The Inventory page shows the boosted sale value and active bonus.
- Container sales also grant every matching container-sale power-up recipe reward (Section 26.4).

### 9.4 Component Costs
Placing a new component instance costs money:
- **CS, AP, EE, CON:** `1000 + existing instance count × 100`
- **All other components:** `10000 + existing instance count × 500`

The instance count includes every owned instance of that component type on the
grid and in inventory, including the preplaced starter components. The cost is
charged when a component is placed from the toolbox, pasted, or placed from a
blueprint; restoring a stored component does not charge again. A purchase fails
without changing the balance or grid when the player cannot afford the cost.

Selling a component (deleting it from the grid, bulk-selling a selection, or
selling a stored component from the Inventory page) refunds **100% of its
recorded purchase price**. Starter, legacy and manually created instances
without a recorded price refund the first-instance price for their type
(containers sold from inventory refund only their recorded price alongside
their contents value). Sale bonuses on atom/compound values do not multiply the
component refund. Selling also removes attached connectors and cancels targeted
power-up effects on the sold component.

### 9.5 Money Usage
Money is used for **upgrades, research, and components**:
- Tech tree unlocks require **money** (plus any prerequisite nodes); tech points are not used.
- Inventory slot upgrades require money.
- Container capacity upgrades require money.
- Other component capacity or speed upgrades may require money.
- Buying component instances uses the costs in Section 9.4.

---

## 10. Schematix Feature

### 10.1 Overview
A **Schematic** (via the Schematix feature) is a blueprint that the user can build from a configured grid area and then **sell on the market** for money. Schematix is unlocked on the tech tree through the **Schematix Market** node (`schematix_unlock`): 500 money, prerequisites `ee_unlock` and `cs_unlock`. Purchasing that node unlocks schematic creation and purchasing; schematics already owned remain usable.

### 10.2 How It Works

**Step 1 - Build on Grid (or buy components):**  
The user can either build a complete arrangement of components on the square grid, **or buy components and store them in their inventory** (each component occupies 1 slot). The arrangement defines what the schematic does. Schematic creation analyzes a grid selection (single component, selected connector endpoints, or rectangle area selection) containing the arrangement; stored inventory components can be restored to the grid before selecting.

**Step 2 - Create Schematic:**  
The user presses **"Create Schematic"** (grid toolbar) and selects the grid area (bounding box) containing the components. The system analyzes the selection and generates a schematic with:

- **Requirements:** Based on input matter needed by the schematic's components. Components that produce their own matter (EE, CS, AP) are not external requirements. Any other component with an input port and no incoming connection contributes one requirement; nucleus filters use their configured nucleus for exact conditions, electron filters use exact side values, and other inputs use a representative nucleus #1 atom. Identical requirements are merged with a count.
- **Output description:** A deterministic human-readable summary of what the arrangement produces (for example, `Produces atoms (nucleus 1, electron charge 1) from EE + AP inputs`).
- **Footprint:** The bounding box of the selected components (`gridWidth x gridHeight`).
- **Component cost:** Derived from the arrangement on every use (never stored per component).

**Step 3 - Place on Market:**  
The user can list the schematic on the **market** (visible to all players) with **one price**: the **schematic price** (the seller's blueprint fee). No component cost is charged at listing time. The schematic market is shared by the whole server and persisted at `Web/market.json`; listing names are unique among active listings (case-insensitive), prices must be between 0 and 1,000,000,000, and listing is free.

**Step 4 - Purchase:**  
Buyers pay only the **schematic price** (the blueprint fee) to purchase the schematic. **No component cost is paid upfront.** A purchase requires the Schematix unlock, cannot be made by the seller on their own listing, and cannot be repeated for an already-owned schematic id. The listing remains active for other buyers until the seller delists it; each buyer receives a full embedded copy of the schematic in their save. The seller receives the schematic price through pending market earnings, which are claimed automatically when their session loads or is autosaved.

**Step 5 - Usage (unlimited):**  
After purchase, the buyer can use the schematic **unlimited times**. Each time the schematic is used:

- The system checks if the required components are in the buyer's **inventory**
- If components are found in inventory, they are **consumed** (removed from inventory)
- The **component cost** is **deducted** from the buyer's money balance
- If inventory components are insufficient or absent, the schematic uses components from the grid placement (if any), or fails if no components are available
- A fresh copy of the schematic arrangement is placed on the first free footprint, and its output is produced by that deployed arrangement through the normal production loop (output is not injected instantly)

**Space Requirement:** Each schematic has a space requirement (grid footprint: width x height cells) that must be available on the buyer's grid to place it on use. The usage footprint is checked as a full rectangle; use searches free anchors in square rings around the grid origin (up to radius 512). The footprint check applies to usage, not to purchasing the license.

### 10.3 Schematic Data
```
// Note: componentCost is derived from the schematic's component types and their levels.
// All components of the same type have the same price (depending on their level).
// No need to store individual component prices - the cost is calculated per usage
// based on the component types present in the schematic.

schematic {
  id: string
  name: string
  gridWidth: number        // space requirement (cells), derived from component offsets
  gridHeight: number       // space requirement (cells), derived from component offsets
  components: Component[]  // the component arrangement with offsets from top-left
  connections: Connection[]// links between components
  inputRequirements: AtomRequirement[] // atoms needed as inputs (per usage)
  outputDescription: string// what the schematic produces
  // componentCost is calculated from component types/levels, not stored per-component
  schematicPrice: number   // paid once at purchase (seller's fee)
  sellerId: string
  isListed: boolean        // on market or not
}
```

**Derivation details (implementation resolution):**
- `gridWidth`/`gridHeight` are `max(offsetX)+1` and `max(offsetY)+1`; offsets are non-negative and unique.
- `componentCost` is the sum over each component template of `ComponentCostCalculator.CalculateCost(typeId, priorSameTypeCount) + max(0, level - 1) * instanceIncrement(typeId)`, where `level` is Electron Emitter `UpgradeLevel` or otherwise the component `Tier` (minimum 1).
- `inputRequirements` and `outputDescription` are deterministic functions of the arrangement; persisted values are recalculated and validated on restore.
- Loading validates component configuration, canonical ports, overlap, connector direction/payload/limits, fixed output roles and connector networks exactly like blueprints.

### 10.4 Market Flow

| Action | Cost Paid |
|--------|-----------|
| List schematic on market | Seller sets schematic price only |
| Purchase schematic | Buyer pays schematic price (blueprint fee); seller receives it |
| Use schematic (each time) | Buyer pays component cost (components consumed from inventory or grid) |
| Unlimited usage | No additional schematic fee |

### 10.5 Inventory Component Usage
- Components stored in inventory (1 slot each) are automatically consumed when a schematic is used. Components are matched by type; configuration/level of the source component does not change the schematic copy placed.
- Components not covered by inventory are taken from unlocked grid placements (for example, two required components can be one from inventory and one from the grid). Locked grid components are never consumed.
- Consuming a grid component removes its attached connectors; consuming a container discards its stored contents. Consumed inventory slots are freed normally.
- The component cost (as defined by `componentCost`) is deducted from the buyer's money balance.
- If enough components are unavailable, or the balance/footprint/connector routing is invalid, the use fails without changing the grid, inventory, connectors or balance.
- On success, fresh configured component copies are placed at the free anchor, connections are re-routed preserving fixed output roles, tech-derived values are applied, and the arrangement produces its outputs through normal ticking.
- The component cost is charged even when the schematic's components already existed in the buyer's inventory or on the grid; the consumed components and the fee are both per-use costs.
---

## 11. Technical Stack (MVP)

| Layer | Choice |
|-------|--------|
| Platform | Web browser — Blazor Server (.NET 10) |
| Rendering | **HTML5 Canvas 2D** (best for performance; loads image assets via Blazor + JS interop); top-down 2D |
| Grid | Infinite / procedural square grid, fixed cell size (e.g. 64×64 px) |
| Input | Mouse (click/drag to place, rotate, connect); keyboard shortcuts |
| State | One server-side `GameStateService` per player, scoped to the Blazor circuit and owned by `GameSessionManager`; many players share one server |
| Save | **Server file system** per-user JSON saves (autosave + resume); export/import not implemented yet |
| Build | .NET SDK, Blazor Server app |
| Messaging | **MediatR 12.x** (latest stable, MIT license, free via NuGet) — all user actions dispatched as commands/queries from Web → Application handlers |

No separate backend API needed for MVP — Blazor Server hosts game logic on the server. Accounts are required: ASP.NET Core Identity handles registration, activation and sign-in.

### 11.1 Save / Load (Must-Have)

- **Autosave** every 10 seconds and on graceful server shutdown; each player has one save.
- **Resume:** when a player connects, their session is restored from the save; a player with no save starts with the starter network.
- Save format: JSON (`GameSaveData`) containing grid components and their configuration, connectors, inventory (including stored matter), container alarm configurations and latched states, money, legacy research-atom balance (retained for save compatibility; tech purchases cost money only), tech-tree state, atlas state (including queued inventory rewards), power-up state (owned items, active effects with remaining time/charges and target location, and the lifetime full-container move counter), Codex discoveries (distinct partial-match compounds and found counts), achievement state (unlocked, claimed and in-progress counters), quest state (stored and active quests with targets and rewards) and owned schematic copies. In-flight production buffers are not restored yet, so components restart idle. Old saves without power-up, atlas, codex, achievement or schematic data load with no power-ups/counter, a fresh atlas, an empty Codex, no unlocked/claimed achievements or no owned schematics as appropriate. The shared schematic market (active listings plus pending seller earnings) persists separately at `Web/market.json`.
- On restore, tech nodes whose prerequisites are already purchased are refreshed as unlocked, so saves created before a new node was added expose it without repeating prerequisite research.
- Restore validates canonical component port/connector metadata and the complete connector network before changing live state. A malformed or incompatible save is rejected and the current game remains unchanged.
- **Storage: server file system** at `saves/{userId}.json` under the Web content root (Blazor Server persists save files server-side), written atomically. Manual save/load slots and export/import are not implemented yet.
- The sidebar footer shows a live persistence indicator (`Saving…` / `Loading…`) and the time of the last save (plus when the save was last loaded).

---

## 12. Project Structure & Architecture

The solution is split into projects by dedicated functionality. Every project has a corresponding test project.

### 12.1 Solution layout

```
ElementalSynthesis.slnx
├── Core/                          (Domain layer — no project dependencies)
├── Infrastructure/                (MediatR pipeline behaviors)
├── Application/                   (Handlers + game services)
│   ├── Handlers/
│   └── Services/
├── Web/                           (Blazor Server UI + composition root)
│   ├── Components/
│   ├── Pages/
│   ├── Identity/
│   ├── Services/
│   └── wwwroot/
├── Core.Tests/
├── Infrastructure.Tests/
├── Application.Tests/
└── Web.Tests/
```

### 12.2 Project responsibilities

| Project | Responsibility | Dependencies |
|---------|--------------|--------------|
| **Core** | Pure domain model: atoms, compounds, components, grid, inventory, tech tree, money, exploration and save/load managers. Zero dependencies on UI or Blazor. | None |
| **Infrastructure** | MediatR pipeline behaviors: logging, performance timing and error handling. | MediatR (no project references) |
| **Application** | Game engine and orchestration: per-player in-memory `GameStateService`, MediatR handlers/commands, production tick logic, tech/money/win rules. | Core, Infrastructure, MediatR |
| **Web** | Blazor Server UI and composition root: components, pages, JS interop, hosted `GameLoopService`, Identity scaffolding. Reads `GameStateService` and dispatches user actions via `IMediator`. | Core, Application, Infrastructure, MediatR |
| **Core.Tests** | Unit tests for the Core domain. | Core |
| **Infrastructure.Tests** | Unit tests for the MediatR pipeline behaviors. | Infrastructure |
| **Application.Tests** | Unit/integration tests for game state, handlers, production and game rules. | Application |
| **Web.Tests** | NUnit tests for Blazor components/pages and Web behavior. | Web |

### 12.3 Dependency rule

Project references point inward: `Web → Application, Core, Infrastructure`; `Application → Core, Infrastructure`. `Core` and `Infrastructure` have no project references. Test projects reference only their matching source project. No project references a test project.

### 12.4 State ownership

The game state lives in a server-side `GameStateService` per player. `GameSessionManager` (Web) creates one instance per Identity user and the scoped DI registration hands each Blazor circuit its owner's instance. `GameLoopService`, a hosted `BackgroundService`, advances production for every session every 200 ms using real elapsed time. The Web project renders that state and dispatches user actions (place, rotate, connect, research) through MediatR to Application handlers, which mutate the current player's state. UI is a projection of server state, and no player can read or mutate another player's state.

---

## 13. Testing Strategy

**Rule:** Every project has a matching test project. All UI is tested. No exception.

### 13.1 Test pyramid

| Layer | Tooling | What is tested |
|-------|---------|----------------|
| Core.Tests | NUnit | Element definitions, component type metadata, recipe validation, money calculation formulas, game state shape, tech tree node prerequisites |
| Infrastructure.Tests | NUnit | MediatR pipeline behavior ordering, logging, performance and error handling |
| Application.Tests | NUnit | Game state, handler behavior, production tick, transformation and backpressure, tech unlock rules, win condition detection, money earning from selling |
| Web.Tests | NUnit | Blazor component/page rendering, user interactions, command construction, delegation to the Application layer, error handling in UI |

### 13.2 Requirements

- **100% of projects** referenced in Section 12 have a test project.
- **100% of UI components/pages** in the Web project have corresponding tests in `Web.Tests`.
- Tests run on every build / CI pull request; a failing test blocks merge.
- Test data/fixtures live in each test project (or a shared `Tests.Fixtures` project if needed); fixtures use fictional elements from Section 2, never real chemistry.

### 13.3 Test doubles

- Infrastructure tests exercise pipeline behaviors with in-memory test requests and handlers; no disk I/O is involved.
- Application tests construct handlers with a real in-memory `GameStateService` instead of mocks.
- Web tests render components with `HtmlRenderer` and a real `GameStateService`; no bUnit is used.

---

## 14. MediatR & Logging Pipelines

### 14.1 MediatR (latest free version)
**Package:** `MediatR` 12.x — latest stable, MIT license, free via NuGet.

**Pattern:** Mediator. All user actions from the Blazor UI are dispatched as C# records implementing `IRequest<TResponse>` or `IRequest` via `IMediator.Send()`. Each request is handled by a dedicated `IRequestHandler<TRequest, TResponse>` in the Application project.

**Direction:** `Web → IMediator → Application handler → Core domain`. Web components read shared state from `GameStateService` and dispatch mutations as MediatR requests; they should not contain game logic.

**Example request flow:**
1. User clicks "place component" in Blazor UI.
2. Web builds `PlaceComponentCommand { ComponentTypeId, X, Y }`.
3. `IMediator.Send(command)` routes to `PlaceComponentHandler : IRequestHandler<PlaceComponentCommand, Unit>` in Application.
4. Handler validates against Core domain rules, mutates game state, returns result.

### 14.2 Logging Pipelines (MediatR behaviors)
MediatR pipeline behaviors (`IPipelineBehavior<TRequest, TResponse>`) wrap every request handler. These are cross-cutting concerns registered in `Web/Program.cs`.

**Required logging pipelines:**

| Pipeline | Responsibility | Log level |
|----------|---------------|-----------|
| `LoggingPipelineBehavior` | Log request start/end with request type, handler name, duration, and user/context ID | Information |
| `ErrorPipelineBehavior` | Catch unhandled exceptions in any handler, log exception details + request payload, re-throw | Error |
| `PerformancePipelineBehavior` | Warn if handler exceeds a threshold (e.g., 100ms) | Warning |

**Behavior ordering:** Logging (outermost) → Performance → Error → Handler (innermost).

### 14.3 Project references for MediatR
| Project | MediatR usage |
|---------|--------------|
| Core | `MediatR` — `IMediator` used by `GameTick` |
| Infrastructure | `MediatR` — pipeline behaviors |
| Application | `MediatR` — handlers + commands |
| Web | `MediatR` — `IMediator` registration and dispatch |
| Application.Tests | `MediatR` (transitively via Application) — test handlers directly |
| Web.Tests | `MediatR` (transitively via Web) — verify `IMediator.Send` is called with correct requests |

---


## 15. UI / Screens (MVP)

**Rendering:** HTML5 Canvas 2D (best for performance; loads component/element image assets). Top-down 2D view.

1. **Main Menu** — New Game, Load, Options, Quit.
2. **Game View** — Top-down grid, component palette sidebar, tech tree panel, money counter, and Atlas exploration page. The Toolbox, Production and Alarms panels can each be collapsed to their header by clicking the panel title or its collapse chevron.
3. **Inventory Panel** — 10 inventory slots, container management (view contents, capacity, full indicator), container upgrades.
4. **Build Mode** — Select component from palette → click cell to place → click port to start connection → click target port to finish.
5. **Tech Panel** — Show unlocked nodes, available unlocks, upgrade levels, repeatable upgrades, and money costs.
6. **Pause / Save Menu** — Save, load, settings, return to main menu.
7. **Settings** — Display preferences: whether zero electron counts are drawn in compound previews (default: off), hiding UI/game animations, and hiding warning indicators/messages. Display preferences are stored per player on the server and restored between sessions (Section 25.4). Compound previews also offer a copy button for their notation and can be enlarged in a popup with zoom levels, so even tall compounds stay reachable by scrolling.
8. **Power-ups Screen** — Dedicated sidebar page (no inventory slots) listing owned power-ups with tier, payload and effect description, plus active effects with remaining time or charges and target status. Eligibility, activation, targeting, and effect rules are in Section 26.
9. **Targeting Banner** — When a targeted power-up is activated, the game grid shows a "Select target" banner and hint; clicking a valid AP/LE/CE applies the effect, while Escape or Cancel returns to normal play without consuming the item.
10. **Codex Page** — Dedicated sidebar page listing distinct compounds that partially matched the god compound, with their compound preview and found count.
11. **Achievements Page** — Dedicated sidebar page listing achievements with locked/completed/claimed state, progress, condition and reward, with a Claim button for unlocked rewards (Section 27).
12. **Quests Page** — Dedicated sidebar page listing stored quests and up to three active (in-progress) quests, with Activate and Abandon actions and reward/objective details (Section 28).

**UI testing:** Every Blazor component and page in the Web project is covered by tests in `Web.Tests` using NUnit (with `HtmlRenderer` where rendering is needed). UI is treated as a pure projection of server state; tests verify rendering, user interactions (place, rotate, connect), and that actions correctly delegate to the Application layer.

---

## 16. Data Structures (for implementation)

```json
{
  "version": 1,
  "meta": { "seed": "...", "playTime": 12345, "win": false, "money": 0 },
  "grid": {
    "cellSize": 64,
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
    "c8": { "typeId": "PM", "state": "idle" }
  },
  "connections": [
    { "from": { "componentId": "c1", "side": "e" }, "to": { "componentId": "c3", "side": "w" } }
  ],
  "recipes": [ ... ],
  "tech": { "nodes": [ { "id": "ee_unlock", "isUnlocked": true, "isPurchased": false, "currentLevel": 0 } ] },
  "atlas": { "nodes": [ { "x": 0, "y": 0, "rarity": 0, "isRevealed": true, "isExplored": true, "prizeType": -1 } ] },
  "inventory": {
    "slotCount": 10,
    "slots": [
      { "slotId": 0, "containerId": null },
      { "slotId": 1, "containerId": "cont-1" }
    ]
  },
  "containers": {
    "cont-1": { "count": 7, "capacity": 50, "isFull": false }
  },
  "target": { "compoundId": "target-1", "delivered": false },
  "camera": { "x": 0, "y": 0, "zoom": 1 }
}
```

---

## 17. Resolved — Engine tick / concurrency

**Decision:** Hybrid model.

- **Immediate user actions** (place, rotate, connect, research, save) → dispatched as MediatR commands from Blazor Web → handled in Application handlers → the shared `GameStateService` is mutated.
- **Time-based component processing** → advanced by `GameLoopService`, a hosted `BackgroundService`. Every 200 ms it calls `GameStateService.Advance(elapsed)` with real elapsed time (clamped to 1 second), which advances `Processing` components, completes recipes, and moves outputs into buffers.
- The tick runs for the lifetime of the web application, independent of any Blazor circuit.
- Components can be `Idle`, `Processing` (timer running), `WaitingInput` (needs more inputs), `WaitingOutput` (downstream buffer full), or `Error`.

This means a component with `duration: 5s` will sit in `Processing` for 5 seconds of real time, then output its result — even if no browser is connected.

---

## 18. Implementation Milestones (for later)

1. **M1 — Solution & Core domain (Core-first testing):** Create solution with Core, Infrastructure, Application, Web projects + matching test projects. Add MediatR 12.x to the projects that use it. Define atoms (1–99), electron areas (top/right/bottom/left), bonds/links, factory components (EE, CS, AP, EF, NF, EH, Rotator, Atom Mirror, Reverser, Pattern Match), recipes, game state, tech tree. Core.Tests written and passing first.
2. **M2 — MediatR wiring & grid placement (Blazor UI, Canvas 2D):** Register `IMediator` in Web. All user actions (place, rotate, connect) dispatched as MediatR commands to Application handlers. Blazor Server infinite/procedural grid view, place all component types, rotate components. Canvas 2D rendering with image assets. Web.Tests cover placement interactions and MediatR dispatch.
3. **M3 — Inventory & Containers:** Implement player inventory with 10 slots, container system (holds same-type atoms, capacity 10, upgradeable via tech tree), container input/output ports, full indicator when at capacity. Core.Tests cover container logic (capacity, type enforcement, full state).
4. **M4 — Money & Selling:** Implement money system with atom money formula (X × sum of electrons × count of 4s), compound money formula with bond multiplier, selling items for money, money balance tracking. Core.Tests cover money calculation logic.
5. **M5 — Production components (EE, CS, AP):** Implement Electron Emitter (upgrade-level charge cap, 4 outputs), Core Stabilizer (element X/second, 1 configurable output), Atom Producer (1 EE + 1 CS input, probability-based electron attachment). Application.Tests cover production logic and AP probability distribution.
6. **M6 — Server-side game tick loop:** Implement the hosted production loop that advances `Processing` components, production timers, and component state transitions. Application.Tests cover tick simulation.
7. **M7 — Filter components (EF, NF):** Implement Electron Filter (per-side electron conditions → success/fail branch) and Nucleus Filter (nucleus number match → success/fail branch). Application.Tests cover filter routing logic.
8. **M8 — Enhancer component (EH):** Implement Electron Enhancer (consumes 10× X(A,0,0,0), outputs X(A+1,0,0,0), failure logic with lowest A + 1, 4-electron cap). Application.Tests cover enhancer transformation logic.
9. **M9 — Connections & transformation:** Directional links, atom buffers, backpressure/blocked, static recipe-based transformation (no packet flow). Rotator/Atom Mirror/Reverser transformations. Application.Tests cover transformation simulation.
10. **M10 — Recipes & synthesis:** Component transformations per recipes. Application.Tests cover recipe execution.
11. **M11 — Tech tree:** Unlock nodes with money plus prerequisites; UI panel. Include Inventory Upgrades, Container Upgrades, and repeatable upgrades. Core.Tests + Application.Tests cover tech rules.
12. **M12 — Exploration:** Atlas infinite exploration grid with reveal/explore rules, hidden prizes and save/load. Core.Tests, Application.Tests and Web.Tests cover atlas rules, prizes and the page.
13. **M13 — Win condition:** Pattern Match component evaluates target compound match against win condition.
14. **M14 — Save/load:** Server file system persistence; JSON export/import. Include inventory, container, and money state in save format. Infrastructure.Tests cover round-trip persistence.
15. **M15 — Logging pipelines:** MediatR pipeline behaviors (logging, error logging, performance) implemented in Application and covered by tests.
16. **M16 — Polish & full test coverage:** Visuals, tooltips, main menu, 100% UI test coverage (Core-first order maintained), competitive groundwork (real-time race, post-MVP).

---

## 19. Configuration File Format (game-config.json)

> **TODO:** This section is referenced by Section 20.9 (JSON Serialization) and
> `IMPLEMENTATION_PLAN.md`, but its schema has not been specified yet. The web
> app currently reads settings from `appsettings.json`. When the web
> configurator is implemented, document the `game-config.json` structure here
> with consistent camelCase keys (see Section 16 for the save-file shape).

---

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
- **Pipeline Behaviors:** Register LoggingPipelineBehavior, ErrorPipelineBehavior, and PerformancePipelineBehavior in `Web/Program.cs`.
- **Behavior Order:** Logging (outermost) → Performance → Error → Handler (innermost).
- **No Service Locator:** Inject required services via constructor injection, not IMediator.GetCurrentService().

### 20.8 Blazor Component Standards (Web Project)
- **Component Naming:** ComponentName.razor (e.g., Grid.razor, TechTree.razor).
- **Parameter Binding:** Use `[Parameter]` for component parameters and `[EditorRequired]` for required ones; use `[SupplyParameterFromQuery]` only for query-string parameters.
- **Error Handling:** Display user-friendly error messages; log technical details to console.
- **State Management:** Derive UI state from the application model; avoid duplicating game state in the UI layer.

### 20.9 JSON Serialization (Spec: Section 16 & 19)
- **Consistent Naming:** Use camelCase in JSON output matching the spec data structures.
- **Preserve Order:** Use System.Text.Json with JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase } or match the exact JSON structure from the spec.
- **Null Handling:** Include null fields as null (not omitted) to maintain spec compatibility unless otherwise specified.
- **Config File Format:** The web configurator JSON (game-config.json) should use the structure defined in Section 19 with consistent key naming.

### 20.10 Version Control & Git
- **Commit Messages:** Use descriptive present tense: Add AA probability calculation, Fix CF overlap detection, not fixed bug or WIP.
- **Branch Naming:** feature/description, bug/fix-name, hotfix/critical.
- **Pull Request Template:** Include spec section references, test coverage status, and risk assessment.
- **Tagging:** Version milestones as v1.0-M1, v1.0-M2, etc., matching the spec milestones.

### 20.11 Violation Protocol
- **Code reviews should flag deviations from these standards.** Critical violations (naming, file structure) block merge; minor style issues can be addressed in follow-up commits.

### 20.12 SOLID Principles
- **Single Responsibility Principle (SRP):** A class should have only one reason to change. No class should know about every other class in the system. Game logic, UI logic, and data persistence should be in separate layers/classes.
- **Open/Closed Principle (OCP):** Classes should be open for extension but closed for modification. Add new functionality by adding new classes/interfaces rather than modifying existing core classes. Use the extension methods pattern or visitor pattern if needed.
- **Liskov Substitution Principle (LSP):** Subtypes must be substitutable for their base types without altering the correctness of the program. Interfaces like `IComponent` should be implementable by any component type without breaking existing code.
- **Interface Segregation Principle (ISP):** No client should be forced to depend on methods it does not use. Split large interfaces into smaller, specific ones (e.g., separate `IElectronProvider` from `IAtomProvider`).
- **Dependency Inversion Principle (DIP):** Depend on abstractions, not concretions. Use interface injection and constructor injection rather than static references or direct class instantiation. The `Web → Application → Infrastructure → Core` dependency flow in the spec already follows DIP.

---

## 21. Selection Mode (Rectangle Area Selection)

**Purpose:** Allow the player to select multiple components and their connections within a rectangular area of the grid, with a visual indicator showing what is selected.

### 21.1 Activation
- Click the **□ Selection mode** button in the grid controls, or press **`S`** to toggle selection mode on/off.
- A selected toggle button (blue) indicates selection mode is active.

### 21.2 Selecting an Area
- **Drag on empty canvas** to draw a translucent blue rectangle; release to select every component whose cell lies inside the rectangle.
- **Click a component** to toggle it individually in/out of the selection.
- Rectangle corners are snapped to whole grid cells and work in any order (top-left→bottom-right or bottom-right→top-left).

### 21.3 What Gets Selected
- All **components** inside the rectangle become selected.
- All **connections** whose **both endpoints** are selected components become selected.
- Connections with only one endpoint selected are not selected.

### 21.4 Visual Indicators
- A translucent blue rectangle outline follows the pointer while dragging.
- Each selected component shows an **orange ring** and a translucent blue fill overlay.
- Each selected connection draws in blue.
- The grid hint shows the count: `N component(s) and M connection(s) selected`.
- All selection indicators scale with the zoom level.

### 21.5 Actions on Selection
- **Delete / Backspace** removes every selected component and all connections touching them, then clears the selection. Locked components are skipped and remain on the grid.
- **Ctrl+C** copies the selected components and the connections between them; **Ctrl+V** starts the paste preview (Section 23).
- **Escape** clears the selection and exits selection mode.
- Entering selection mode cancels any active component placement and deselects any single component or connector.
- Selecting a toolbox component while in selection mode exits selection mode.

### 21.6 Scaling
- Selection rectangles, rings, and strokes scale with the canvas zoom level so they remain proportional to grid cells at all 5 zoom levels.

---

## 22. Component Lock

**Purpose:** Prevent accidental movement or deletion of a placed component.

### 22.1 Lock State
- Every `Component` has an `IsLocked` boolean (default `false`).
- A locked component cannot be moved: `MoveComponentHandler` rejects the move with an error containing "locked".
- A locked component cannot be deleted: `RemoveComponentHandler` rejects the deletion with an error containing "locked".

### 22.2 Visual Indicator
- Locked components display a lock indicator in the bottom-right corner of their cell on the canvas.
- The indicator is drawn in amber and scales with the zoom level.

### 22.3 Toggling
- Press `L` with a component selected to toggle its lock state.
- Press `L` with multiple components selected (area selection) to toggle their lock state together:
  - If all are unlocked, all become locked.
  - If all are locked, all become unlocked.
  - If mixed, all become locked.
- Toggling updates the canvas immediately.

---

## 23. Copy and Paste

**Purpose:** Duplicate components and the connections between them without duplicating runtime state or stored contents.

### 23.1 Copying
- Press **`Ctrl+C`** or click the **⧉ copy** button in the grid controls to copy the current selection:
  - In selection mode: every selected component plus every connection whose **both endpoints** are selected (Section 21.3).
  - Otherwise: the single selected component, or both endpoints plus only the selected connector when a connection is selected, even when other connections join the same components.
- Copied components keep their **type, rotation and user configuration**: Core Stabilizer nucleus and output side, Electron/Nucleus Filter conditions, Rotator direction, Electron Emitter upgrade level, and container alarm configurations. Copied alarms receive fresh identities and start untriggered.
- Runtime state is **not** copied: buffers, queues, processing progress, component state, latched alarm notifications and the lock flag are reset.
- Stored contents are **not** copied: a copied container pastes empty.
- The clipboard is kept until another copy replaces it, so the same clipboard can be pasted multiple times.

### 23.2 Pasting
- Press **`Ctrl+V`** or click the **📋 paste** button to start the paste preview: a translucent ghost of the copied components and connections follows the pointer, anchored at the **top-left corner** of the copied area.
- Target cells that are already occupied are highlighted red.
- **Click a cell** to place the clipboard with its top-left corner at that cell; **`Escape`** cancels the preview.
- **Right-click** rotates the whole preview 90° clockwise (components, ports and connectors together); repeated right-clicks keep rotating, and the paste uses the rotated layout.
- Paste is **all-or-nothing**: if any target cell is occupied or crossed by a connector, or any copied connection cannot be recreated, nothing is pasted and an error is shown.
- Connections are **re-routed** between the pasted components; a connection is pasted only when both of its endpoints are part of the clipboard. Copied connectors keep their creation order and fixed output roles.
- Starting a paste cancels placement, a pending connector, single selection and selection mode. Selecting a toolbox component or entering selection mode cancels the paste preview.

### 23.3 Fresh Instances
- Every paste creates **new component instances**: the clipboard templates are never placed directly, and pasted instances start idle and unlocked.
- Tech-derived values (container capacity, filter and accelerator time reduction) are applied to pasted components from the current tech tree.

---

## 24. Blueprints

**Purpose:** Save a configured group of components and connections so it can be placed again later.

### 24.1 Saving
- With a component, connection or area selection active, the grid controls show a **💾 save blueprint** button.
- Pressing it opens a dialog with a name input. **OK** saves the blueprint; **Enter** also confirms, and **Escape** or **Cancel** closes the dialog.
- Names are unique (case-insensitive): saving with an existing name is rejected with an error and nothing is overwritten.
- A blueprint stores every selected component's **type, rotation, port layout and user configuration/upgrades** (Core Stabilizer nucleus and output side, filter conditions and time reduction, Atom Accelerator time reduction, Rotator direction, Electron Emitter upgrade level, and container alarm configurations without latched notifications), plus every connection whose **both endpoints** are selected.
- Runtime state, buffers, stored container contents and the lock flag are **not** saved.
- Blueprints are stored per player on the server file system (`blueprints/{userId}.json`) and survive restarts.
- Loading validates component port/connector metadata and the connector network against the normal connection rules. A malformed blueprint is skipped without affecting other saved blueprints.

### 24.2 Toolbox
- The toolbox has a **Blueprints** section listing every saved blueprint with its component and connection counts.
- Clicking a blueprint starts its placement preview; clicking it again deselects it.

### 24.3 Placing
- The preview draws a translucent ghost of the blueprint's components and connections, anchored at the blueprint's top-left corner, and follows the pointer (the same preview as copy/paste, Section 23.2).
- **Click a cell** to place the blueprint with its top-left corner at that cell; **`Escape`** cancels the preview.
- **Right-click** rotates the whole preview 90° clockwise: every component, its port layout and the connectors between them turn together. Repeated right-clicks continue rotating; the placed blueprint uses the rotated layout.
- Placement is **all-or-nothing** and creates **fresh instances** exactly like a paste: connections are re-routed, tech-derived values are applied from the current tech tree, and connector creation order and fixed output roles are preserved.

---

## 25. Accounts, Security & Multi-User

**Purpose:** Every player has an account and their own isolated game instance, while one server hosts many players.

### 25.1 Registration & Activation
- Registering requires an email, a password (at least 8 characters, including a lowercase letter and a digit) and an optional display name. Email addresses are unique.
- New accounts are inactive until activated with a six-digit code.
- The code is valid for 15 minutes, is stored only as a salted hash, and allows 5 incorrect attempts before a new code is required.
- A code can be reissued from the activation page. Reissuing invalidates the previous code and resets attempts.
- Sign-in is refused for unactivated accounts.
- Code delivery goes through `IAccountEmailSender`. The repository ships a logging sender for local development (the code is also shown on the activation page in Development); a production email transport must be configured.

### 25.2 Sign-in & Sign-out
- Sign-in uses email and password, with "remember me" support.
- Five failed attempts lock the account for five minutes.
- Sign-out is a POST that clears the authentication cookie; the game UI posts to `/Account/Logout` with an antiforgery token.
- Unauthenticated requests to the game, its SignalR hub or `_Host` are redirected to `/Account/Login`.

### 25.3 Single Active Instance
- Each user may have exactly one active game instance. Opening a second connection (another tab, browser or device) supersedes the first: the newest circuit wins.
- The superseded instance shows a blocking "Session ended" overlay and is sent to `/Account/Disconnected`; it cannot keep playing.
- Closing a superseded circuit never removes the newer session.
- The registry is in-process: running several web servers requires a distributed session registry to enforce this globally.

### 25.4 Per-User Isolation
- `GameStateService` is scoped per Blazor circuit and resolved from `GameSessionManager` by the authenticated user id: grid, inventory, tech tree, money and owned schematics are per player.
- `GameSettings` and the blueprint library are per player as well; blueprints persist at `blueprints/{userId}.json` and display settings at `settings/{userId}.json`.
- The Schematix market is a server-wide singleton shared by all players; listings and pending seller earnings persist at `Web/market.json`.
- The shared `GameLoopService` advances every player's production independently.
- Game progress is autosaved per player to `saves/{userId}.json` every 10 seconds and on graceful shutdown, and restored when the player's session is first created (Section 11.1).

### 25.5 Identity Persistence
- Accounts are stored with ASP.NET Core Identity in SQL Server through `ApplicationDbContext` (`AspNetUsers`, `AspNetRoles`, ...).
- The schema is created at startup with `EnsureCreated` until migrations are added.
- Connection strings come from configuration (`DefaultConnection`); secrets are never committed.

---

## 26. Power-ups

**Purpose:** Collectible, manually activated boosts earned from atlas exploration, qualifying container sales, and full-container storage milestones.

### 26.1 Tiers, Charges and Inventory
- There are thirteen power-ups: Stable Production, Side Odds, Magic Gnomes, Overcharge, Full Circle, We are rich!, Useless, Overclock, Stabilizer Field, Market Boom, Surveyor's Charter, Elemental Vision and Pattern Insight.
- Power-ups have **small** and **big** tiers. Timed effects last **2 minutes (small)** or **4 minutes (big)** measured in game-loop seconds, so they pause while the server/player is offline and persist in saves.
- Charge-based exceptions: **Magic Gnomes** has 30 (small) / 40 (big) charges. **Surveyor's Charter** has 1 (small) / 3 (big) charges.
- Atlas power-up prizes grant small on Legendary nodes and big on Mythic nodes. All container-sale recipe rewards grant small.
- Owned power-ups live on the dedicated **Power-ups** page in the sidebar, not in inventory slots. Each owned item keeps its tier and rolled payload; payloads are generated when the item is obtained.
- Activation is manual. Activating an item consumes it into an active effect. **Same-type activation is blocked while any instance of that type is active**; different types stack. Charge-based effects that reach zero charges end automatically.
- Timed and charged effect state, rolled payloads and the full-container move counter are saved.

### 26.2 Targeting, Timing and Snapshots
- Targeted power-ups: Stable Production, Side Odds and Overcharge target an **Atom Producer (AP)**; Full Circle targets a **Link Enhancer (LE)**; We are rich! and Stabilizer Field target a **Compound Enricher (CE)**.
- Activating a targeted power-up opens a "Select target" flow on the game grid and consumes nothing until a valid component is clicked. Clicking any other cell/component shows an error and keeps targeting active. Escape or Cancel cancels targeting and leaves the item owned.
- Only **one targeted buff per component** may be active at a time; selecting a component that already has a targeted buff is rejected.
- Moving a target keeps the effect attached to it. Storing a target in inventory pauses its timer and suspends its effect. Restoring it resumes the effect on the grid. Removing/deleting the target cancels the effect.
- Effects snapshot at operation start: activating a power-up while an item/cycle is already processing affects the **next** item/cycle; expiring mid-operation does not interrupt the current one. Overclock only affects filters that start processing while it is active.

### 26.3 Effect Reference
- **Stable Production** (AP-targeted, 2/4 min): each AP cycle outputs the payload's exact blueprint atom (nucleus 1-99, sides 0-4, at least one electron), ignoring the buffered nucleus value and EE cap. It still requires a connected EE and CS nucleus and consumes one buffered nucleus per cycle.
- **Side Odds** (AP-targeted, 2/4 min): payload is a random side plus 1-4 electrons. That guaranteed side receives its payload electrons and ignores its EE cost; the other sides roll normally using the full EE cap. Still requires EE and CS.
- **Magic Gnomes** (30/40 charges, no pause/deactivation): automatically moves any full grid container into a free inventory slot, ignoring container locks. It uses normal store rules including Efficient Handling. Each successful move consumes one charge; a full inventory or no full container does nothing and consumes no charge. Ends at 0 charges.
- **Overcharge** (AP-targeted, 2/4 min): raises AP's next-side continuation chance from 25% to 80%; the EE cap still applies.
- **Full Circle** (LE-targeted, 2/4 min): normal processing time; on completion creates all possible links at once with no randomness. No possible links = unchanged pass-through.
- **We are rich!** (CE-targeted, 2/4 min): guaranteed success with no break roll; every 0-electron side gains a random 1-4 electrons. With no empty sides the compound passes through.
- **Useless** (global, 2/4 min): +25% money on all sale paths. Additive with Market Boom.
- **Overclock** (global, 2/4 min): all filters (EF, NF and all compound filters) process items in 1 second. AA, AC, LE, CE and CH are unaffected.
- **Stabilizer Field** (CE-targeted, 2/4 min): CE break outcomes become an unchanged pass-through instead of destroying the compound.
- **Market Boom** (global, 2/4 min): +25% money on all sale paths. Additive with Useless (both active = +50% total).
- **Surveyor's Charter** (global, 1/3 charges): each successful Atlas exploration costs 50% less and consumes one charge. Failed explorations consume no charge. Another Surveyor's Charter cannot be activated while charges remain.
- **Elemental Vision** (global, 2/4 min): Core Stabilizers may select any nucleus 1-99 ignoring the Nucleus Enhancer limit. When it expires, the configured high nucleus continues producing, but new over-limit selections are blocked.
- **Pattern Insight** (global, 2/4 min): Pattern Match scans each item in 5 seconds instead of 20. Scans starting while active stay at 5 seconds even if the effect expires mid-scan; scans already in progress when it activates finish at 20 seconds.

### 26.4 Container-Sale Recipe Rewards
Selling an inventory container evaluates its contents before consumption and grants every matching power-up (small tier, one each except Side Odds). All "full" checks compare against the container's current capacity (`50 + 10 * container_capacity` tech level).
- **Stable Production**: full container of identical single atoms. Grants a random blueprint, not the sold atom's blueprint.
- **Side Odds**: full container of only single atoms. Compare the first atom's four sides against every atom; each side where all atoms share the same count 1-4 grants one matching power-up. Shared 0 is ignored; multiple matching sides can grant multiple power-ups.
- **Overcharge**: full container where every stored item is a compound with an odd atom count and there are at least 40 structurally distinct compounds (using `Compound.SameAs`).
- **Full Circle**: any container (any fill level) containing at least one cyclic compound.
- **We are rich!**: full container where every stored item is non-inert (has at least one open side using the Inert Filter rule).
- **Useless**: full container where every stored item is inert (no open side using the Inert Filter rule).
- **Overclock**: full container where all stored items are odd-atom compounds and there are at least 40 structurally distinct compounds.
- **Stabilizer Field**: full container where every stored item is a compound with at least one 0-electron side and at least 25 such compounds are present.
- **Market Boom**: full container where every stored item is a compound with at least one strength-4 bond; single atoms disqualify.
- **Surveyor's Charter**: full container where every stored item is a single atom with nucleus >= 25 and at least 5 distinct nuclei are present.
- **Elemental Vision**: full container where every stored item is a single atom with nucleus >= 40 and at least one electron.
- **Magic Gnomes** and **Pattern Insight** are not container-sale rewards; Magic Gnomes comes from the 100-move lifetime counter (Section 8.4) and both can be granted by atlas power-up prizes.

---

## 27. Achievements

**Purpose:** One-time milestones that reward the player with money and free components. The dedicated **Achievements** page in the sidebar lists every achievement with its condition, progress (for multi-step targets), reward and status: locked, completed (unlocked but unclaimed) or claimed.

### 27.1 General Rules
- Achievements are per player and unlock when their condition is met **from now on**. Old saves load with no achievements unlocked and no retroactive unlocks; threshold achievements (`wealthy`, `stockpile`) use the restored values as their baseline, and container fill/compound achievement events are detected only for new production events.
- Each achievement unlocks once and its reward is **claimable once** on the Achievements page (a `ClaimAchievementCommand` dispatched through MediatR). Claimed status is persisted.
- Claiming credits money immediately. Component rewards are delivered to inventory as fresh component instances (no purchase price, bypassing tech placement locks; containers receive the current container capacity and start with alarms disabled). When inventory is full, component rewards are queued in the same persistent pending-reward queue as Atlas component prizes and delivered automatically when a slot frees up.
- Compound achievements evaluate newly produced compounds from successful Atomic Fuser, Compound Fuser, Link Enhancer, Compound Enricher, Compound Enhancer and Compound Splitter outputs (split pieces only, not pass-through); failed, destroyed and pass-through operations do not count. A "compound" has at least two atoms. "Inert" uses the Compound Inert Filter open-link rule; "cyclic" uses the Compound Cyclic Filter cycle rule.
- Achievement tracking counters, unlocked ids and claimed ids are saved in `GameSaveData.Achievements`; unknown/malformed saved ids and progress are skipped. Progress is capped below the target until the achievement unlocks.

### 27.2 Achievement List

| Id | Name | Condition | Reward |
|----|------|-----------|--------|
| `fill_container` | Packed Container | Fill a container to capacity | 10,000 money + 1x EE + 1x CS |
| `create_compound` | First Compound | Create a compound (2+ atoms) | 10,000 money + 1x CF |
| `create_cycle` | Full Circle | Create a compound whose bond graph contains a cycle | 25,000 money + 1x CCF |
| `square_compound` | Perfect Square | Create a four-atom cyclic compound | 20,000 money |
| `large_compound` | Giant Molecule | Create a compound with at least 5 atoms | 25,000 money + 1x CF |
| `inert_compound` | Inert Matter | Create a compound with no open links | 15,000 money + 1x IF |
| `first_codex` | Codex Entry | Record a partial match in the Codex | 15,000 money |
| `first_schematic` | Schematix Author | Create and list a schematic on the market | 20,000 money + 1x CON |
| `first_market_sale` | Market Seller | Earn money from a schematic sale (when seller earnings are credited) | 25,000 money |
| `first_powerup` | Power Play | Activate a power-up (targeted power-ups count when their target is chosen) | 10,000 money |
| `atlas_explorer` | Atlas Explorer | Explore 10 atlas nodes | 25,000 money |
| `mythic_explorer` | Mythic Discovery | Explore a Mythic atlas node | 50,000 money |
| `wealthy` | Wealthy | Reach 100,000 money | 25,000 money |
| `stockpile` | Stockpile | Store 100 items across containers (grid and inventory) | 25,000 money + 1x CON |

---

## 28. Quests

**Purpose:** Optional objectives obtained from Rare and Epic Atlas nodes, stored in a dedicated Quests inventory and completed automatically by producing or obtaining matching atoms/compounds.

### 28.1 Obtaining Quests
- Exploring a Rare or Epic Atlas node rolls a **25% quest chance** at explore time. On success, the node yields a quest in place of its normal prize; the quest objective is generated when the node is explored.
- A Rare node grants an **atom quest**: produce an atom with an exact nucleus number rolled from 5 to 95. Any electron configuration qualifies.
- An Epic node grants a **compound quest** chosen uniformly from three types:
  - **Exact compound:** produce a structurally identical compound matching a randomly generated valid connected compound with 3–32 atoms.
  - **Chain count:** produce a compound with at least a rolled number of atoms (3–32).
  - **Nucleus threshold:** produce a compound with at least 2 atoms where **every** atom has nucleus number strictly greater than a rolled threshold (5–95).
- Quests are saved in the player's **Quests inventory** (a dedicated sidebar **Quests** page). Stored quests are unlimited; at most **3** can be active at a time.

### 28.2 Activation, Completion and Abandoning
- Activating a stored quest moves it to an active (in-progress) slot if fewer than 3 quests are active.
- Only active quests detect completion. Detection applies to atoms/compounds newly produced or newly obtained after activation; existing stored items do not retroactively count.
- A newly obtained item is not consumed and can complete every active quest it satisfies.
- Completing a quest credits its reward immediately and removes the quest from the inventory.
- Abandoning either a stored or an active quest removes it without reward.
- Completion detection covers new production-component outputs (atoms and compounds) and compound prizes delivered from the Atlas.

### 28.3 Rewards
- Every quest grants **10,000 money + 10 × item value**.
- Atom quests use the value of the atom that completed the quest (`AtomMoneyCalculator.CalculateMoney(atom)`).
- Compound quests use the value of their generated target (the exact target for exact quests; the minimal qualifying target for threshold quests) and store the resulting fixed reward with the quest.
- Quest state (type, number, target notation, reward and active status) is persisted in `GameSaveData.Quests`; old saves load with no quests.

---

**How to use this spec:** This document is the single source of truth for the design. For the actual .NET/Blazor stack and build commands, see `AGENTS.md`. When implementing, refer to Section 16 (data structures), Section 18 (milestones), Section 14 (MediatR & logging pipelines), and Sections 20–25 (coding standards, implemented features and accounts).

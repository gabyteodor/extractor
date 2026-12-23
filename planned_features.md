# Planned Features (Backlog)

Ideas noted for later - not scheduled and listed in capture order, not priority order. Expand each into a spec entry (`GAME_SPEC.md`) before implementing it.

- **Alarm component** - has a trigger and an action to execute when the trigger fires.
- **Playergod (debug only)** - debug command that upgrades all research at once.
- **Hide animations toggle** - setting to turn off UI/game animations.
- **Hide warnings** - setting to suppress warning messages.
- **Atom Collider (AC)** - smash 2 atoms and get an atom with sides equal to the sum of the collided atoms.
- **Achievements** - e.g. "build a square", "build a cycle".
- **Purge container** - empty/clear a container in one action.
- **Bigger compound preview** - show the compound preview enlarged in a popup.
- **Inert filter (IF)** - filters out compounds that do not have any open links.
- **Link enhancer (LE)** - if there is a possible link between 2 atoms of the same compound, this creates it.
- **Compound enricher (CE)** - upgrades an atom with a 0 electron side to a non-zero electron side. Has a chance of succeeding and a chance of breaking the compound.
- **Splitter** - has 1 input and 2 outputs, permitting one container to have 2 outs.
- **Compound enhancer** - 2 ins 1 out: joins an atom with a compound on a random possible link. If the link is not possible, the atom is dropped and the compound waits for a new atom. 1 s between operations, has last successful preview, linking is random if multiple found.
- **Power ups** - obtained from exploration and from selling containers of certain combinations.
- **Pattern match limitation** - matching a 2-link and unlimited links makes the win compound too easy to find, so a special coin (found while exploring and selling things) is introduced as a limitation.
- **Quests** - produce a certain compound quantity to get something special.

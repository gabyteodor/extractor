// File: ComponentCatalog.cs
// Purpose: Static catalog of placeable component types and toolbox unlock rules.
// Spec: Section 4 - Factory Components
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Catalog of all placeable component types with toolbox display and unlock metadata.
/// </summary>
public static class ComponentCatalog
{
    /// <summary>
    /// All component types in toolbox display order.
    /// Components with an existing unlock node require that node to be purchased;
    /// components without an unlock node are available at game start.
    /// </summary>
    public static IReadOnlyList<ComponentCatalogEntry> All { get; } = new List<ComponentCatalogEntry>
    {
        // Production (Spec 4.2)
        new("EE", "Electron Emitter", ComponentCategory.Production, "⚡", "ee_unlock", availableAtStart: false,
            description: "Supplies its upgrade level as an electron charge cap to connected Atom Producers through each of its 4 outputs.",
            inputs: (false, false, false, false), outputs: (true, true, true, true), maxConnectors: 4),
        new("CS", "Core Stabilizer", ComponentCategory.Production, "⚛️", "cs_unlock", availableAtStart: false,
            description: "Produces nucleus X per second from its single configured output side. Contains no electrons and does not produce atoms.",
            inputs: (false, false, false, false), outputs: (true, false, false, false), maxConnectors: 1),
        new("AP", "Atom Producer", ComponentCategory.Production, "🏭", "ap_unlock", availableAtStart: false,
            description: "Consumes one CS nucleus per cycle and uses one connected EE's charge cap to produce an atom with randomized electrons.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),
        new("AA", "Atom Accelerator", ComponentCategory.Production, "💥", "aa_unlock", availableAtStart: false,
            description: "Fuses 2 same-type atoms into 1 atom with nucleus X→2X using exponential probability. 2X must be < 100.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),
        new("AC", "Atom Collider", ComponentCategory.Production, "💢", null, availableAtStart: true,
            description: "Collides 2 atoms with the same nucleus into 1 atom: each electron area is the sum of the inputs, capped at 4.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),

        // Filters (Spec 4.3 and 4.9)
        new("EF", "Electron Filter", ComponentCategory.Filters, "🎛️", availableAtStart: true,
            description: "Routes atoms based on per-side electron conditions (any/exact/less/more, combined with AND).",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),
        new("NF", "Nucleus Filter", ComponentCategory.Filters, "🎯", availableAtStart: true,
            description: "Routes atoms based on nucleus number match.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),
        new("CNF", "Compound Number Filter", ComponentCategory.Filters, "🔢", availableAtStart: true,
            description: "Routes a compound to success when it contains an atom matching a nucleus condition.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),
        new("CLF", "Compound Length Filter", ComponentCategory.Filters, "📏", availableAtStart: true,
            description: "Routes a compound to success when its atom count matches a condition.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),
        new("CCF", "Compound Cyclic Filter", ComponentCategory.Filters, "🔁", availableAtStart: true,
            description: "Routes a compound to success when its bond graph contains a cycle.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),
        new("CBF", "Compound Bound Filter", ComponentCategory.Filters, "🔗", availableAtStart: true,
            description: "Routes a compound to success when its total bond count matches a condition (1-10000).",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),
        new("CSF", "Compound Shape Filter", ComponentCategory.Filters, "🧩", availableAtStart: true,
            description: "Routes a compound to success when it matches the drawn skeleton (exact or contains, per-link strength).",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),
        new("IF", "Compound Inert Filter", ComponentCategory.Filters, "🧊", availableAtStart: true,
            description: "Routes a compound to success when it has no open links (inert); compounds that can still link go to fail.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),

        // Enhancer (Spec 4.4)
        new("EH", "Electron Enhancer", ComponentCategory.Enhancer, "✨", "enhancer_unlock", availableAtStart: false,
            description: "Adds 1 electron to the Top area of an atom (max 4) and passes it through.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 2),
        new("LE", "Link Enhancer", ComponentCategory.Enhancer, "🪢", null, availableAtStart: true,
            description: "Creates one possible link between two adjacent atoms of a compound. Compounds with no possible link pass through unchanged.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 2),
        new("CE", "Compound Enricher", ComponentCategory.Enhancer, "🧬", null, availableAtStart: true,
            description: "Adds electrons to a random 0-electron side of a compound, with a chance to break it instead.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 2),
        new("CH", "Compound Enhancer", ComponentCategory.Enhancer, "🧲", null, availableAtStart: true,
            description: "Joins an atom with a compound on a random possible link. If no link is possible, the atom is dropped and the compound waits for a new atom.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),

        // Transformation (Spec 4.5 - 4.7)
        new("FZ", "Atomic Fuser", ComponentCategory.Transformation, "⚗️", "fz_unlock", availableAtStart: false,
            description: "Fuses 2 atoms into 1 compound using opposite-side pairing (top↔bottom, left↔right). Tier 20.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),
        new("CF", "Compound Fuser", ComponentCategory.Transformation, "🧪", "cf_unlock", availableAtStart: false,
            description: "Fuses 2 compounds using a 6-step fusion algorithm with overlap detection.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),
        new("ROT", "Rotator", ComponentCategory.Transformation, "🔄", null, availableAtStart: true,
            description: "Rotates an atom's electron areas 90° (clockwise or counter-clockwise).",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 2),
        new("MIR", "Atom Mirror", ComponentCategory.Transformation, "🪞", availableAtStart: true,
            description: "Swaps an atom's Top↔Bottom and Left↔Right electron areas.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 2),
        new("REV", "Reverser", ComponentCategory.Transformation, "↩️", availableAtStart: true,
            description: "Fully reverses an atom's electron areas: Top↔Left and Right↔Bottom.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 2),
        new("PM", "Pattern Match", ComponentCategory.Transformation, "🏁", availableAtStart: true,
            description: "Win condition component. Compares an incoming compound with the win compound: no match goes to fail, a subcompound to success, an identical compound to win.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 4),
        new("SPL", "Splitter", ComponentCategory.Transformation, "🔀", availableAtStart: true,
            description: "Routes matter from 1 input to 2 fixed output roles, alternating between them and falling back when a buffer or target is blocked.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),
        new("CSP", "Compound Splitter", ComponentCategory.Transformation, "✂️", availableAtStart: true,
            description: "Breaks one bridge bond of a compound into two pieces on fixed output roles; compounds without a bridge pass through unchanged.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 3),

        // Storage (Container)
        new("CON", "Container", ComponentCategory.Production, "📦", null, availableAtStart: true,
            description: "Stores atoms or compounds. 1 input, 1 output.",
            inputs: (true, true, true, true), outputs: (true, true, true, true), maxConnectors: 2)
    };

    /// <summary>
    /// Gets all catalog entries belonging to a category, in display order.
    /// </summary>
    /// <param name="category">The category to filter by.</param>
    /// <returns>The entries in the category.</returns>
    public static IReadOnlyList<ComponentCatalogEntry> ByCategory(ComponentCategory category)
    {
        return All.Where(e => e.Category == category).ToList();
    }

    /// <summary>
    /// Finds a catalog entry by component type id.
    /// </summary>
    /// <param name="typeId">The component type identifier.</param>
    /// <returns>The entry, or null when the type id is unknown.</returns>
    public static ComponentCatalogEntry? Find(string typeId)
    {
        ArgumentNullException.ThrowIfNull(typeId);
        return All.FirstOrDefault(e => e.TypeId == typeId);
    }

    /// <summary>
    /// Determines whether a component type is currently placeable.
    /// Starter components are always available; tech-gated components require
    /// their unlock node to be purchased; types without a tech node stay locked.
    /// </summary>
    /// <param name="entry">The catalog entry to check.</param>
    /// <param name="techTree">The player's tech tree.</param>
    /// <returns>true when the component is unlocked for placement.</returns>
    public static bool IsUnlocked(ComponentCatalogEntry entry, TechTree techTree)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(techTree);

        if (entry.AvailableAtStart) return true;
        if (entry.UnlockTechId is null) return false;

        return techTree.GetNode(entry.UnlockTechId)?.IsPurchased == true;
    }

    /// <summary>
    /// Gets the lock badge text for a locked component, or null when unlocked.
    /// </summary>
    /// <param name="entry">The catalog entry to check.</param>
    /// <param name="techTree">The player's tech tree.</param>
    /// <returns>The required tech name, a pending-tech label, or null when unlocked.</returns>
    public static string? GetLockReason(ComponentCatalogEntry entry, TechTree techTree)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(techTree);

        if (IsUnlocked(entry, techTree)) return null;
        if (entry.UnlockTechId is null) return "Tech pending";

        return techTree.GetNode(entry.UnlockTechId)?.Name ?? "Tech pending";
    }
}

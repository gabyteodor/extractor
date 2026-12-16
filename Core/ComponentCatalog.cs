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
    /// Every component is currently unlocked at game start; tech ids are retained
    /// as metadata so gating can be re-enabled per entry later.
    /// </summary>
    public static IReadOnlyList<ComponentCatalogEntry> All { get; } = new List<ComponentCatalogEntry>
    {
        // Production (Spec 4.2)
        new("EE", "Electron Emitter", ComponentCategory.Production, "⚡", "ee_unlock", availableAtStart: true),
        new("CS", "Core Stabilizer", ComponentCategory.Production, "⚛️", "cs_unlock", availableAtStart: true),
        new("AP", "Atom Producer", ComponentCategory.Production, "🏭", "ap_unlock", availableAtStart: true),
        new("AA", "Atom Accelerator", ComponentCategory.Production, "💥", "aa_unlock", availableAtStart: true),

        // Filters (Spec 4.3 and 4.9)
        new("EF", "Electron Filter", ComponentCategory.Filters, "🎛️", availableAtStart: true),
        new("NF", "Nucleus Filter", ComponentCategory.Filters, "🎯", availableAtStart: true),
        new("CNF", "Compound Number Filter", ComponentCategory.Filters, "🔢", availableAtStart: true),
        new("CLF", "Compound Length Filter", ComponentCategory.Filters, "📏", availableAtStart: true),
        new("CCF", "Compound Cyclic Filter", ComponentCategory.Filters, "🔁", availableAtStart: true),
        new("CBF", "Compound Bound Filter", ComponentCategory.Filters, "🔗", availableAtStart: true),
        new("CSF", "Compound Shape Filter", ComponentCategory.Filters, "🧩", availableAtStart: true),

        // Enhancer (Spec 4.4)
        new("EH", "Electron Enhancer", ComponentCategory.Enhancer, "✨", "enhancer_unlock", availableAtStart: true),

        // Transformation (Spec 4.5 - 4.7)
        new("FZ", "Atomic Fuser", ComponentCategory.Transformation, "⚗️", "fz_unlock", availableAtStart: true),
        new("CF", "Compound Fuser", ComponentCategory.Transformation, "🧪", "cf_unlock", availableAtStart: true),
        new("ROT", "Rotator", ComponentCategory.Transformation, "🔄", null, availableAtStart: true),
        new("MIR", "Atom Mirror", ComponentCategory.Transformation, "🪞", availableAtStart: true),
        new("REV", "Reverser", ComponentCategory.Transformation, "↩️", availableAtStart: true),
        new("PM", "Pattern Match", ComponentCategory.Transformation, "🏁", availableAtStart: true)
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

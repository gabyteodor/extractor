// File: ComponentCatalogEntry.cs
// Purpose: Display and unlock metadata for one placeable component type.
// Spec: Section 4 - Factory Components
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// Catalog metadata for a single component type shown in the toolbox.
/// </summary>
public class ComponentCatalogEntry
{
    /// <summary>
    /// The component type identifier (matches Core component TypeId values).
    /// </summary>
    public string TypeId { get; }

    /// <summary>
    /// The human-readable component name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The category this component belongs to.
    /// </summary>
    public ComponentCategory Category { get; }

    /// <summary>
    /// Emoji icon used by the toolbox entry.
    /// </summary>
    public string Icon { get; }

    /// <summary>
    /// The tech node that unlocks this component, or null when no tech node exists yet.
    /// </summary>
    public string? UnlockTechId { get; }

    /// <summary>
    /// Whether the component is available from game start without any tech.
    /// </summary>
    public bool AvailableAtStart { get; }

    /// <summary>
    /// Creates a new catalog entry.
    /// </summary>
    /// <param name="typeId">The component type identifier.</param>
    /// <param name="name">The human-readable name.</param>
    /// <param name="category">The component category.</param>
    /// <param name="icon">The toolbox emoji icon.</param>
    /// <param name="unlockTechId">The unlocking tech node id, or null.</param>
    /// <param name="availableAtStart">Whether the component is available at game start.</param>
    public ComponentCatalogEntry(string typeId, string name, ComponentCategory category, string icon,
        string? unlockTechId = null, bool availableAtStart = false)
    {
        TypeId = typeId;
        Name = name;
        Category = category;
        Icon = icon;
        UnlockTechId = unlockTechId;
        AvailableAtStart = availableAtStart;
    }
}

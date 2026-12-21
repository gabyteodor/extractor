// File: Blueprint.cs
// Purpose: A named, reusable snapshot of configured components and their connections.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// A named group of configured component templates and the connectors between
/// them, stored with offsets relative to the blueprint's top-left origin.
/// </summary>
public sealed class Blueprint
{
    /// <summary>
    /// Creates a blueprint.
    /// </summary>
    /// <param name="name">The unique display name.</param>
    /// <param name="components">The configured component templates with their offsets.</param>
    /// <param name="connectors">The connectors between the templates.</param>
    /// <param name="savedAt">When the blueprint was saved; defaults to now.</param>
    public Blueprint(
        string name,
        IReadOnlyList<BlueprintComponent>? components = null,
        IReadOnlyList<BlueprintConnector>? connectors = null,
        DateTime? savedAt = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A blueprint needs a name.", nameof(name));

        Name = name.Trim();
        Components = components ?? Array.Empty<BlueprintComponent>();
        Connectors = connectors ?? Array.Empty<BlueprintConnector>();
        SavedAt = savedAt ?? DateTime.Now;
    }

    /// <summary>
    /// The unique display name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The configured component templates with their offsets from the origin.
    /// </summary>
    public IReadOnlyList<BlueprintComponent> Components { get; }

    /// <summary>
    /// The connectors between the templates.
    /// </summary>
    public IReadOnlyList<BlueprintConnector> Connectors { get; }

    /// <summary>
    /// When the blueprint was saved.
    /// </summary>
    public DateTime SavedAt { get; }
}

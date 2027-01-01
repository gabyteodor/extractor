// File: Schematic.cs
// Purpose: A market-ready schematic blueprint with derived cost and requirements.
// Spec: Section 10 - Schematix feature
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// A named arrangement of configured components and connections that can be
/// listed on the Schematix market, purchased once and used without a usage
/// limit while its component and money costs can be paid.
/// </summary>
public sealed class Schematic
{
    /// <summary>The highest schematic price accepted from a seller.</summary>
    public const double MaximumPrice = 1_000_000_000;

    private readonly IReadOnlyList<BlueprintComponent> _components;
    private readonly IReadOnlyList<BlueprintConnector> _connections;

    /// <summary>
    /// Creates and validates a schematic. The footprint, component cost, input
    /// requirements and output description are derived from the arrangement.
    /// </summary>
    /// <param name="name">The unique market display name.</param>
    /// <param name="components">Configured component templates with offsets from the top-left.</param>
    /// <param name="connections">Connections between the templates.</param>
    /// <param name="sellerId">Identity of the seller that listed the schematic.</param>
    /// <param name="schematicPrice">One-time purchase price paid to the seller.</param>
    /// <param name="id">Stable schematic identity, or null to generate one.</param>
    /// <param name="listedAt">When the schematic was listed, or null for now.</param>
    /// <param name="isListed">Whether the schematic is currently on the market.</param>
    public Schematic(
        string name,
        IReadOnlyList<BlueprintComponent> components,
        IReadOnlyList<BlueprintConnector>? connections,
        string sellerId,
        double schematicPrice,
        string? id = null,
        DateTimeOffset? listedAt = null,
        bool isListed = true)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A schematic needs a name.", nameof(name));
        if (string.IsNullOrWhiteSpace(sellerId))
            throw new ArgumentException("A schematic needs a seller.", nameof(sellerId));
        if (!double.IsFinite(schematicPrice) || schematicPrice < 0 || schematicPrice > MaximumPrice)
            throw new ArgumentOutOfRangeException(nameof(schematicPrice),
                $"The schematic price must be between 0 and {MaximumPrice:F0}.");
        ArgumentNullException.ThrowIfNull(components);
        if (components.Count == 0)
            throw new ArgumentException("A schematic needs at least one component.", nameof(components));

        var componentArray = components.ToArray();
        var connectionArray = (connections ?? Array.Empty<BlueprintConnector>()).ToArray();
        if (componentArray.Any(component => component is null))
            throw new ArgumentException("A schematic component cannot be null.", nameof(components));
        if (connectionArray.Any(connection => connection is null))
            throw new ArgumentException("A schematic connection cannot be null.", nameof(connections));
        ValidateLayout(componentArray, connectionArray);

        Name = name.Trim();
        SellerId = sellerId.Trim();
        Id = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id.Trim();
        SchematicPrice = schematicPrice;
        ListedAt = listedAt ?? DateTimeOffset.UtcNow;
        IsListed = isListed;
        _components = componentArray;
        _connections = connectionArray;
        GridWidth = componentArray.Max(component => component.OffsetX) + 1;
        GridHeight = componentArray.Max(component => component.OffsetY) + 1;

        var analysis = SchematicAnalyzer.Analyze(_components, _connections);
        InputRequirements = analysis.InputRequirements;
        OutputDescription = analysis.OutputDescription;
        ComponentCost = analysis.ComponentCost;
    }

    /// <summary>Stable schematic identity.</summary>
    public string Id { get; }

    /// <summary>Market display name.</summary>
    public string Name { get; }

    /// <summary>Footprint width in cells.</summary>
    public int GridWidth { get; }

    /// <summary>Footprint height in cells.</summary>
    public int GridHeight { get; }

    /// <summary>Configured component templates with offsets from the top-left.</summary>
    public IReadOnlyList<BlueprintComponent> Components => _components;

    /// <summary>Connections between the templates.</summary>
    public IReadOnlyList<BlueprintConnector> Connections => _connections;

    /// <summary>Alias for <see cref="Connections"/>.</summary>
    public IReadOnlyList<BlueprintConnector> Connectors => _connections;

    /// <summary>Atom shapes supplied from outside the arrangement per use.</summary>
    public IReadOnlyList<AtomRequirement> InputRequirements { get; }

    /// <summary>Deterministic human-readable description of the arrangement's output.</summary>
    public string OutputDescription { get; }

    /// <summary>Money charged on every use, derived from component types and levels.</summary>
    public double ComponentCost { get; }

    /// <summary>One-time purchase price paid to the seller.</summary>
    public double SchematicPrice { get; }

    /// <summary>Identity of the seller.</summary>
    public string SellerId { get; }

    /// <summary>When the schematic was listed.</summary>
    public DateTimeOffset ListedAt { get; }

    /// <summary>Whether the schematic is currently listed on the market.</summary>
    public bool IsListed { get; }

    /// <summary>Number of distinct component types in the arrangement.</summary>
    public int DistinctComponentTypeCount => _components
        .Select(component => component.Template.TypeId)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Count();

    /// <summary>
    /// Validates offsets, overlap and the connector topology of a candidate
    /// arrangement. Throws when the arrangement is not usable as a schematic.
    /// </summary>
    private static void ValidateLayout(
        IReadOnlyList<BlueprintComponent> components,
        IReadOnlyList<BlueprintConnector> connections)
    {
        if (components.Any(component => component.OffsetX < 0 || component.OffsetY < 0))
            throw new ArgumentException("Schematic component offsets must not be negative.", nameof(components));

        if (components.Select(component => (component.OffsetX, component.OffsetY)).Distinct().Count()
            != components.Count)
            throw new ArgumentException("Schematic component offsets must be unique.", nameof(components));

        var grid = new ComponentGrid();
        foreach (var component in components)
        {
            var placed = ComponentCloner.CreateFreshCopy(
                component.Template, (component.OffsetX, component.OffsetY));
            if (!grid.TryPlace(placed))
                throw new ArgumentException("Schematic components overlap.", nameof(components));
        }

        var validConnections = connections.Select(connector => new Connector(
            (connector.FromOffsetX, connector.FromOffsetY), connector.FromSide,
            (connector.ToOffsetX, connector.ToOffsetY), connector.ToSide,
            connector.Cells.ToArray(), connector.OutputIndex)).ToArray();

        if (!ConnectorNetworkValidator.TryValidate(grid, validConnections, out _))
            throw new ArgumentException("Schematic connections are invalid.", nameof(connections));
    }
}

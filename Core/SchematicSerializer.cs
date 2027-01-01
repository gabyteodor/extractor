// File: SchematicSerializer.cs
// Purpose: JSON-friendly capture and restoration of schematic arrangements.
// Spec: Section 10.3 - Schematic data
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Converts schematics to and from their persisted shape. Derived values are
/// recalculated from the restored arrangement, so old files cannot inject a
/// zero component cost or a misleading footprint.
/// </summary>
public static class SchematicSerializer
{
    /// <summary>
    /// Captures a schematic, including its derived values for readability.
    /// </summary>
    /// <param name="schematic">The schematic to capture.</param>
    /// <returns>The persisted representation.</returns>
    public static SchematicData Capture(Schematic schematic)
    {
        ArgumentNullException.ThrowIfNull(schematic);

        return new SchematicData
        {
            Id = schematic.Id,
            Name = schematic.Name,
            GridWidth = schematic.GridWidth,
            GridHeight = schematic.GridHeight,
            Components = schematic.Components
                .Select(component => BlueprintComponentSerializer.Capture(
                    component.Template, component.OffsetX, component.OffsetY))
                .ToList(),
            Connections = schematic.Connections.Select(connector => new SchematicConnectorData
            {
                FromOffsetX = connector.FromOffsetX,
                FromOffsetY = connector.FromOffsetY,
                FromSide = (int)connector.FromSide,
                ToOffsetX = connector.ToOffsetX,
                ToOffsetY = connector.ToOffsetY,
                ToSide = (int)connector.ToSide,
                OutputIndex = connector.OutputIndex,
                Cells = connector.Cells.Select(cell => new SchematicCellData
                {
                    X = cell.X,
                    Y = cell.Y
                }).ToList()
            }).ToList(),
            InputRequirements = schematic.InputRequirements.Select(requirement =>
                new SchematicAtomRequirementData
                {
                    NucleusNumber = requirement.NucleusNumber,
                    Top = requirement.Top,
                    Right = requirement.Right,
                    Bottom = requirement.Bottom,
                    Left = requirement.Left,
                    Count = requirement.Count
                }).ToList(),
            OutputDescription = schematic.OutputDescription,
            ComponentCost = schematic.ComponentCost,
            SchematicPrice = schematic.SchematicPrice,
            SellerId = schematic.SellerId,
            IsListed = schematic.IsListed,
            ListedAt = schematic.ListedAt
        };
    }

    /// <summary>
    /// Recreates and validates a schematic from persisted data.
    /// </summary>
    /// <param name="data">The persisted schematic.</param>
    /// <returns>The validated schematic with recalculated derived values.</returns>
    /// <exception cref="ArgumentException">The saved layout is invalid.</exception>
    /// <exception cref="InvalidOperationException">The saved connector network is invalid.</exception>
    public static Schematic Restore(SchematicData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var components = (data.Components ?? new List<BlueprintComponentSerializer.ComponentData>())
            .Select(component =>
            {
                if (component is null || component.Inputs is null || component.Outputs is null)
                    throw new ArgumentException("A saved schematic component is missing its configuration.", nameof(data));
                return new BlueprintComponent(
                    BlueprintComponentSerializer.Restore(component), component.OffsetX, component.OffsetY);
            })
            .ToArray();
        if (components.Length == 0)
            throw new ArgumentException("A saved schematic has no components.", nameof(data));

        var connections = (data.Connections ?? new List<SchematicConnectorData>())
            .Select(connector =>
            {
                if (connector is null)
                    throw new ArgumentException("A saved schematic connection is missing.", nameof(data));
                if (connector.Cells is not null && connector.Cells.Any(cell => cell is null))
                    throw new ArgumentException("A saved schematic connection has an empty route cell.", nameof(data));
                return new BlueprintConnector(
                    connector.FromOffsetX,
                    connector.FromOffsetY,
                    (PortSide)connector.FromSide,
                    connector.ToOffsetX,
                    connector.ToOffsetY,
                    (PortSide)connector.ToSide,
                    (connector.Cells ?? new List<SchematicCellData>())
                        .Select(cell => (cell.X, cell.Y)).ToArray(),
                    connector.OutputIndex);
            })
            .ToArray();

        return new Schematic(
            data.Name,
            components,
            connections,
            data.SellerId,
            data.SchematicPrice,
            data.Id,
            data.ListedAt,
            data.IsListed);
    }
}

/// <summary>The persisted shape of a schematic.</summary>
public sealed class SchematicData
{
    /// <summary>Stable identity.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Market display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Footprint width, stored for readability and recalculated on restore.</summary>
    public int GridWidth { get; set; }

    /// <summary>Footprint height, stored for readability and recalculated on restore.</summary>
    public int GridHeight { get; set; }

    /// <summary>Configured components and offsets.</summary>
    public List<BlueprintComponentSerializer.ComponentData> Components { get; set; } = new();

    /// <summary>Connections between the components.</summary>
    public List<SchematicConnectorData> Connections { get; set; } = new();

    /// <summary>Stored requirement analysis, recalculated on restore.</summary>
    public List<SchematicAtomRequirementData> InputRequirements { get; set; } = new();

    /// <summary>Stored output description, recalculated on restore.</summary>
    public string OutputDescription { get; set; } = string.Empty;

    /// <summary>Stored component cost, recalculated on restore.</summary>
    public double ComponentCost { get; set; }

    /// <summary>One-time purchase price.</summary>
    public double SchematicPrice { get; set; }

    /// <summary>Seller identity.</summary>
    public string SellerId { get; set; } = string.Empty;

    /// <summary>Whether the schematic is listed on the market.</summary>
    public bool IsListed { get; set; } = true;

    /// <summary>When the schematic was listed.</summary>
    public DateTimeOffset ListedAt { get; set; }
}

/// <summary>One persisted schematic connection.</summary>
public sealed class SchematicConnectorData
{
    /// <summary>Source column offset.</summary>
    public int FromOffsetX { get; set; }

    /// <summary>Source row offset.</summary>
    public int FromOffsetY { get; set; }

    /// <summary>Source port side.</summary>
    public int FromSide { get; set; }

    /// <summary>Target column offset.</summary>
    public int ToOffsetX { get; set; }

    /// <summary>Target row offset.</summary>
    public int ToOffsetY { get; set; }

    /// <summary>Target port side.</summary>
    public int ToSide { get; set; }

    /// <summary>Fixed output role slot, or -1 for legacy data.</summary>
    public int OutputIndex { get; set; } = Connector.UnspecifiedOutputIndex;

    /// <summary>The route captured with the schematic.</summary>
    public List<SchematicCellData> Cells { get; set; } = new();
}

/// <summary>One routed cell in a persisted schematic connection.</summary>
public sealed class SchematicCellData
{
    /// <summary>Cell X coordinate.</summary>
    public int X { get; set; }

    /// <summary>Cell Y coordinate.</summary>
    public int Y { get; set; }
}

/// <summary>One persisted atom requirement.</summary>
public sealed class SchematicAtomRequirementData
{
    /// <summary>Nucleus number.</summary>
    public int NucleusNumber { get; set; } = 1;

    /// <summary>Top electrons.</summary>
    public int Top { get; set; }

    /// <summary>Right electrons.</summary>
    public int Right { get; set; }

    /// <summary>Bottom electrons.</summary>
    public int Bottom { get; set; }

    /// <summary>Left electrons.</summary>
    public int Left { get; set; }

    /// <summary>Atoms of this shape needed per use.</summary>
    public int Count { get; set; } = 1;
}

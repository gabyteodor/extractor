// File: Connector.cs
// Purpose: A directional link between two component ports, routed through empty cells.
// Spec: Section 5 - Connections & Transformation
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// A connector from one component port to another. The path lists the empty cells
/// it passes through, in order; each cell is crossed straight or bent 90 degrees
/// at its center. An empty path means the two ports touch directly.
/// </summary>
/// <param name="From">Source component position.</param>
/// <param name="FromSide">Source output port side.</param>
/// <param name="To">Target component position.</param>
/// <param name="ToSide">Target input port side.</param>
/// <param name="Cells">Routed empty cells in path order.</param>
/// <param name="OutputIndex">Fixed output role slot, or -1 for legacy connectors without one.</param>
public record Connector(
    (int X, int Y) From,
    PortSide FromSide,
    (int X, int Y) To,
    PortSide ToSide,
    IReadOnlyList<(int X, int Y)> Cells,
    int OutputIndex = -1)
{
    /// <summary>
    /// Marker for connectors that predate fixed output roles or were created without one.
    /// </summary>
    public const int UnspecifiedOutputIndex = -1;

    /// <summary>
    /// Compares connector endpoints, output role and routed cells by value.
    /// </summary>
    public virtual bool Equals(Connector? other)
    {
        if (ReferenceEquals(this, other)) return true;
        return other is not null
            && EqualityContract == other.EqualityContract
            && From == other.From
            && FromSide == other.FromSide
            && To == other.To
            && ToSide == other.ToSide
            && OutputIndex == other.OutputIndex
            && Cells.SequenceEqual(other.Cells);
    }

    /// <summary>
    /// Builds a hash from connector endpoints, output role and routed cell order.
    /// </summary>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(EqualityContract);
        hash.Add(From);
        hash.Add(FromSide);
        hash.Add(To);
        hash.Add(ToSide);
        hash.Add(OutputIndex);
        foreach (var cell in Cells) hash.Add(cell);
        return hash.ToHashCode();
    }
}

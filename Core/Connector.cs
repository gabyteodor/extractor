// File: Connector.cs
// Purpose: A directional link between two component ports, routed through empty cells.
// Spec: Section 5 - Connections & Transformation
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Generic;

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
}

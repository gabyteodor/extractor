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
public record Connector(
    (int X, int Y) From,
    PortSide FromSide,
    (int X, int Y) To,
    PortSide ToSide,
    IReadOnlyList<(int X, int Y)> Cells);

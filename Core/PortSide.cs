// File: PortSide.cs
// Purpose: Enumerates the four sides of a component cell used by ports and connectors.
// Spec: Section 4.1 / Section 5 - ports and connections
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// The four sides of a grid cell, in clockwise order from top.
/// </summary>
public enum PortSide
{
    /// <summary>
    /// The top side (north).
    /// </summary>
    Top = 0,

    /// <summary>
    /// The right side (east).
    /// </summary>
    Right = 1,

    /// <summary>
    /// The bottom side (south).
    /// </summary>
    Bottom = 2,

    /// <summary>
    /// The left side (west).
    /// </summary>
    Left = 3
}

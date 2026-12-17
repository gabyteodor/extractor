// File: ConnectionVisualState.cs
// Purpose: Defines the visual state of a connection between two components.
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// Describes whether a connection is idle, transferring resources, or blocked.
/// </summary>
public enum ConnectionVisualState
{
    /// <summary>
    /// No recent transfer and no blocked endpoint; render teal.
    /// </summary>
    Default,

    /// <summary>
    /// Resources recently crossed the connection; render green.
    /// </summary>
    Working,

    /// <summary>
    /// At least one endpoint is output-blocked, full, or in error; render red.
    /// </summary>
    Blocked
}

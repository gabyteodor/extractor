// File: GameSettings.cs
// Purpose: Holds user-configurable display settings for the game UI.
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Shared, mutable UI settings. Registered as a singleton so every Blazor
/// circuit reads the same values.
/// </summary>
public class GameSettings
{
    /// <summary>
    /// Gets or sets whether zero electron counts are drawn in the compound
    /// preview. Defaults to false: only non-zero counts are drawn.
    /// </summary>
    public bool ShowZeroElectrons { get; set; }
}

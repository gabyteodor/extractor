// File: GameSettings.cs
// Purpose: Holds user-configurable display settings for the game UI.
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Mutable UI settings for one player. Registered per Blazor circuit so each
/// connected user has their own values.
/// </summary>
public class GameSettings
{
    /// <summary>
    /// Gets or sets whether zero electron counts are drawn in the compound
    /// preview. Defaults to false: only non-zero counts are drawn.
    /// </summary>
    public bool ShowZeroElectrons { get; set; }
}

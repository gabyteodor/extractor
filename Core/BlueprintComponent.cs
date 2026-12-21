// File: BlueprintComponent.cs
// Purpose: A configured component template stored in a blueprint.
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// A component inside a blueprint: a configured template plus its position
/// relative to the blueprint origin.
/// </summary>
/// <param name="Template">A clean component carrying the saved configuration and upgrades.</param>
/// <param name="OffsetX">Column offset from the blueprint origin.</param>
/// <param name="OffsetY">Row offset from the blueprint origin.</param>
public sealed record BlueprintComponent(Component Template, int OffsetX, int OffsetY);

// File: CompoundBoundFilter.cs
// Purpose: CBF (Bound Filter) checks the number of bonds in a compound.
// Spec: Section 4.9 - Compound Filters
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Compound Bound Filter (CBF). Routes a compound to success when its total number
/// of bonds satisfies the configured condition. Every bond in the compound is
/// counted, regardless of where its atoms are positioned.
/// </summary>
public class CompoundBoundFilter : CompoundFilterComponent
{
    /// <summary>
    /// Minimum value selectable for the bond-count condition.
    /// </summary>
    public const int MinimumValue = 1;

    /// <summary>
    /// Maximum value selectable for the bond-count condition.
    /// </summary>
    public const int MaximumValue = 10000;

    /// <summary>
    /// Gets or sets the condition mode: "any", "exact", "less", "more".
    /// </summary>
    public string Mode { get; set; } = "any";

    /// <summary>
    /// Gets or sets the bond count used by exact/less/more modes (1..10000).
    /// </summary>
    public int Value { get; set; } = 1;

    /// <summary>
    /// Creates a Compound Bound Filter at a grid position.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public CompoundBoundFilter((int X, int Y) position, int rotation = 0)
        : base("CBF", position, rotation)
    {
    }

    /// <summary>
    /// Evaluates whether the compound's total bond count satisfies the condition.
    /// All bonds are counted, regardless of their position in the compound.
    /// </summary>
    /// <param name="compound">The compound to evaluate.</param>
    /// <returns>true when the bond count matches.</returns>
    public override bool Evaluate(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);
        return Matches(compound.Bonds.Count, Mode, Value);
    }

    public override string ToString() =>
        $"CompoundBoundFilter(Position=({Position.X},{Position.Y}), Mode={Mode}, Value={Value})";
}

// File: CompoundLengthFilter.cs
// Purpose: CLF (Length Filter) checks a compound's atom count.
// Spec: Section 4.9 - Compound Filters
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Compound Length Filter (CLF). Routes a compound to success when its atom count
/// satisfies the configured condition.
/// </summary>
public class CompoundLengthFilter : CompoundFilterComponent
{
    /// <summary>
    /// Gets or sets the condition mode: "any", "exact", "less", "more".
    /// </summary>
    public string Mode { get; set; } = "any";

    /// <summary>
    /// Gets or sets the atom count used by exact/less/more modes.
    /// </summary>
    public int Value { get; set; } = 1;

    /// <summary>
    /// Creates a Compound Length Filter at a grid position.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public CompoundLengthFilter((int X, int Y) position, int rotation = 0)
        : base("CLF", position, rotation)
    {
    }

    /// <summary>
    /// Evaluates whether the compound's atom count satisfies the condition.
    /// </summary>
    /// <param name="compound">The compound to evaluate.</param>
    /// <returns>true when the atom count matches.</returns>
    public override bool Evaluate(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);
        return Matches(compound.Atoms.Count, Mode, Value);
    }

    public override string ToString() =>
        $"CompoundLengthFilter(Position=({Position.X},{Position.Y}), Mode={Mode}, Value={Value})";
}

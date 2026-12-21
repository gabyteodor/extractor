// File: CompoundNumberFilter.cs
// Purpose: CNF (Number Filter) detects nucleus numbers inside a compound.
// Spec: Section 4.9 - Compound Filters
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Compound Number Filter (CNF). Routes a compound to success when it contains an
/// atom whose nucleus number satisfies the configured condition.
/// </summary>
public class CompoundNumberFilter : CompoundFilterComponent
{
    /// <summary>
    /// Gets or sets the condition mode: "any", "exact", "less", "more".
    /// </summary>
    public string Mode { get; set; } = "any";

    /// <summary>
    /// Gets or sets the nucleus number used by exact/less/more modes (1..99).
    /// </summary>
    public int Value { get; set; } = 1;

    /// <summary>
    /// Creates a Compound Number Filter at a grid position.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public CompoundNumberFilter((int X, int Y) position, int rotation = 0)
        : base("CNF", position, rotation)
    {
    }

    /// <summary>
    /// Evaluates whether any atom in the compound satisfies the nucleus condition.
    /// </summary>
    /// <param name="compound">The compound to evaluate.</param>
    /// <returns>true when at least one atom matches.</returns>
    public override bool Evaluate(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);
        return compound.Atoms.Any(positioned => Matches(positioned.Atom.NucleusNumber, Mode, Value));
    }

    public override string ToString() =>
        $"CompoundNumberFilter(Position=({Position.X},{Position.Y}), Mode={Mode}, Value={Value})";
}

// File: CompoundShapeFilter.cs
// Purpose: CSF (Shape Filter) checks a compound's grid footprint.
// Spec: Section 4.9 - Compound Filters
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Compound Shape Filter (CSF). Routes a compound to success when its bounding-box
/// footprint (width × height) equals the configured dimensions.
/// </summary>
public class CompoundShapeFilter : CompoundFilterComponent
{
    /// <summary>
    /// Gets or sets the expected footprint width in grid cells.
    /// </summary>
    public int Width { get; set; } = 1;

    /// <summary>
    /// Gets or sets the expected footprint height in grid cells.
    /// </summary>
    public int Height { get; set; } = 1;

    /// <summary>
    /// Creates a Compound Shape Filter at a grid position.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public CompoundShapeFilter((int X, int Y) position, int rotation = 0)
        : base("CSF", position, rotation)
    {
    }

    /// <summary>
    /// Evaluates whether the compound's bounding-box footprint matches the dimensions.
    /// </summary>
    /// <param name="compound">The compound to evaluate.</param>
    /// <returns>true when the footprint matches.</returns>
    public override bool Evaluate(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);
        if (compound.Atoms.Count == 0) return false;

        var width = compound.Atoms.Max(atom => atom.X) - compound.Atoms.Min(atom => atom.X) + 1;
        var height = compound.Atoms.Max(atom => atom.Y) - compound.Atoms.Min(atom => atom.Y) + 1;
        return width == Width && height == Height;
    }

    public override string ToString() =>
        $"CompoundShapeFilter(Position=({Position.X},{Position.Y}), Width={Width}, Height={Height})";
}

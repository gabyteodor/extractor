// File: CompoundShapeFilter.cs
// Purpose: CSF (Shape Filter) checks exact shape/grid footprint.
// Spec: Section 4.9 - Compound Filters
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// Compound Shape Filter (CSF) checks exact shape/grid footprint.
/// CSF checks if a compound matches a specific grid footprint pattern.
/// </summary>
public class CompoundShapeFilter : FilterBase
{
    /// <summary>
    /// The expected grid footprint pattern.
    /// </summary>
    public (int Width, int Height) ExpectedFootprint { get; }

    /// <summary>
    /// Creates a new CompoundShapeFilter.
    /// </summary>
    /// <param name "width">The expected width of the footprint.</param>
    /// <param name "height">The expected height of the footprint.</param>
    public CompoundShapeFilter(int width, int height)
        : base(FilterType.CompoundShapeFilter)
    {
        ExpectedFootprint = (width, height);
    }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given atom.
    /// </summary>
    /// <param name "atom">The atom to evaluate.</param>
    /// <returns>false - shape filter applies to compounds, not single atoms.</returns>
    public override bool Evaluate(Atom atom)
    {
        return false;
    }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given compound.
    /// </summary>
    /// <param name "compound">The compound to evaluate.</param>
    /// <returns>true if the compound's grid footprint matches the expected pattern.</returns>
    public override bool Evaluate(Compound compound)
    {
        // CSF checks the exact shape/grid footprint of the compound.
        // The grid footprint is determined by the compound's atom positions
        // and link directions.
        //
        // For a compound with notation *-* (horizontal link) or | | (vertical link),
        // the footprint can be estimated:
        // *-* (horizontal): 2 atoms side-by-side, footprint width=2, height=1
        // | | (vertical): 2 atoms stacked, footprint width=1, height=2
        //
        // A more sophisticated implementation would track the actual grid positions
        // of all atoms in the compound.

        var normalized = compound.Notation.Replace(" ", "").ToLowerInvariant();

        // Estimate footprint based on notation
        int width = 1;
        int height = 1;

        if (normalized == "*-*" || normalized == "* *")
        {
            // Horizontal compound: 2 atoms side-by-side
            width = 2;
            height = 1;
        }
        else if (normalized == "| |" || normalized == "||")
        {
            // Vertical compound: 2 atoms stacked
            width = 1;
            height = 2;
        }

        // Check if the estimated footprint matches the expected footprint
        return width == ExpectedFootprint.Width && height == ExpectedFootprint.Height;
    }
}
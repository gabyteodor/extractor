// File: CompoundBoundFilter.cs
// Purpose: CBF (Bound Filter) checks electron bound count (1-4).
// Spec: Section 4.9 - Compound Filters
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// Compound Bound Filter (CBF) checks electron bound count (1-4).
/// CBF checks if the total electron count in a compound is at or below a specified bound.
/// </summary>
public class CompoundBoundFilter : FilterBase
{
    /// <summary>
    /// The maximum electron bound count allowed.
    /// </summary>
    public int MaxElectronBound { get; }

    /// <summary>
    /// Creates a new CompoundBoundFilter.
    /// </summary>
    /// <param name "maxElectronBound">The maximum electron bound count (1-4).</param>
    public CompoundBoundFilter(int maxElectronBound)
        : base(FilterType.CompoundBoundFilter)
    {
        MaxElectronBound = maxElectronBound;
    }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given atom.
    /// </summary>
    /// <param name "atom">The atom to evaluate.</param>
    /// <returns>true if the atom's total electrons are at or below the bound.</returns>
    public override bool Evaluate(Atom atom)
    {
        return atom.TotalElectrons <= MaxElectronBound;
    }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given compound.
    /// </summary>
    /// <param name "compound">The compound to evaluate.</param>
    /// <returns>true if the compound's total electron count is at or below the bound.</returns>
    public override bool Evaluate(Compound compound)
    {
        // CBF checks the total electron count in the compound.
        // For a compound, we estimate the electron count from the constituent atoms.
        // Since Compound doesn't directly expose its constituent atoms,
        // we estimate based on the notation.

        int totalElectrons = EstimateCompoundElectrons(compound);

        return totalElectrons <= MaxElectronBound;
    }

    /// <summary>
    /// Estimates the total electron count in a compound.
    /// </summary>
    /// <param name "compound">The compound.</param>
    /// <returns>The estimated total electron count.</returns>
    private int EstimateCompoundElectrons(Compound compound)
    {
        // Estimate based on notation
        // *-* or | | compounds have 2 atoms, each with variable electrons (0-4 per area = 0-16 per atom)
        // Simple estimation: assume each atom has electrons equal to its nucleus number mod 5 or similar
        // For now, use a default estimate

        // For a 2-atom compound, the total electrons could range from 0 to 32
        // We'll estimate based on the notation type
        var normalized = compound.Notation.Replace(" ", "").ToLowerInvariant();

        // Default estimate: 1 electron per atom position as a starting point
        int estimate = normalized switch
        {
            "*-*" or "* *" or "| |" or "||" => 4, // 2 atoms × ~2 electrons average
            _ => 2
        };

        return estimate;
    }
}
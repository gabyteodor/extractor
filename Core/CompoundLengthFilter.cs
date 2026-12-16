// File: CompoundLengthFilter.cs
// Purpose: CLF (Length Filter) determines max atom count in compound.
// Spec: Section 4.9 - Compound Filters
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// Compound Length Filter (CLF) determines max atom count in compound.
/// CLF checks if the number of atoms in a compound is at or below a specified threshold.
/// </summary>
public class CompoundLengthFilter : FilterBase
{
    /// <summary>
    /// The maximum allowed atom count in the compound.
    /// </summary>
    public int MaxAtomCount { get; }

    /// <summary>
    /// Creates a new CompoundLengthFilter.
    /// </summary>
    /// <param name "maxAtomCount">The maximum allowed atom count.</param>
    public CompoundLengthFilter(int maxAtomCount)
        : base(FilterType.CompoundLengthFilter)
    {
        MaxAtomCount = maxAtomCount;
    }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given atom.
    /// </summary>
    /// <param name "atom">The atom to evaluate.</param>
    /// <returns>true if the atom count condition is satisfied (always false for single atoms).</returns>
    public override bool Evaluate(Atom atom)
    {
        // Length filter applies to compounds, not single atoms
        return false;
    }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given compound.
    /// </summary>
    /// <param name "compound">The compound to evaluate.</param>
    /// <returns>true if the atom count is at or below the threshold.</returns>
    public override bool Evaluate(Compound compound)
    {
        // CLF determines the atom count in the compound.
        // The compound notation (e.g., "*-*" for 2 atoms, "| |" for 2 atoms)
        // and the atom positions determine the count.
        // For a compound with notation *-* or | |, there are typically 2 atoms.
        // We can estimate the atom count from the notation and structure.

        // Based on the notation, determine the number of atoms:
        // *-* or * *: 2 atoms connected horizontally
        // | | or ||: 2 atoms connected vertically
        // More complex compounds would have additional atoms

        int atomCount = EstimateAtomCount(compound);

        return atomCount <= MaxAtomCount;
    }

    /// <summary>
    /// Estimates the atom count in a compound based on its notation.
    /// </summary>
    /// <param name "compound">The compound.</param>
    /// <returns>The estimated atom count.</returns>
    private int EstimateAtomCount(Compound compound)
    {
        // Simple estimation based on notation
        // *-* or * * typically = 2 atoms
        // | | or || typically = 2 atoms
        // A more sophisticated implementation would parse the full compound structure

        var normalized = compound.Notation.Replace(" ", "").ToLowerInvariant();

        // Check for multi-atom patterns
        // For now, compounds with *-* or | | have 2 atoms
        // Compounds could be extended for more complex structures

        if (normalized == "*-*" || normalized == "* *" || normalized == "| |" || normalized == "||")
        {
            return 2;
        }

        // Default: assume at least 1 atom if we can parse the notation
        return 1;
    }
}
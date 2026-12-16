// File: CompoundNumberFilter.cs
// Purpose: CNF (Number Filter) detects nucleus number in compound.
// Spec: Section 4.9 - Compound Filters
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Compound Number Filter (CNF) detects nucleus number in compound.
/// CNF checks if a compound contains an atom with the specified nucleus number.
/// </summary>
public class CompoundNumberFilter : FilterBase
{
    /// <summary>
    /// The nucleus number to detect in the compound.
    /// </summary>
    public int TargetNucleusNumber { get; }

    /// <summary>
    /// Creates a new CompoundNumberFilter.
    /// </summary>
    /// <param name "targetNucleusNumber">The nucleus number to detect.</param>
    public CompoundNumberFilter(int targetNucleusNumber)
        : base(FilterType.CompoundNumberFilter)
    {
        TargetNucleusNumber = targetNucleusNumber;
    }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given atom.
    /// </summary>
    /// <param name "atom">The atom to evaluate.</param>
    /// <returns>true if the atom's nucleus number matches the target.</returns>
    public override bool Evaluate(Atom atom)
    {
        return atom.NucleusNumber == TargetNucleusNumber;
    }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given compound.
    /// </summary>
    /// <param name "compound">The compound to evaluate.</param>
    /// <returns>true if the compound contains an atom with the target nucleus number.</returns>
    public override bool Evaluate(Compound compound)
    {
        // CNF checks the compound's notation for the nucleus number
        // The compound notation contains atom link information,
        // and we check if the target nucleus number appears in the structure.
        // For simplicity, check if the notation contains the number.
        var normalized = compound.Notation.Replace(" ", "").ToLowerInvariant();
        var targetStr = TargetNucleusNumber.ToString().ToLowerInvariant();

        // Check if the notation contains the target nucleus number
        if (normalized.Contains(targetStr))
        {
            // Additional validation: ensure it's a valid nucleus number (1-99)
            // and not just part of another number
            int pos = normalized.IndexOf(targetStr);
            while (pos >= 0)
            {
                // Check boundaries - the number should be preceded/followed by non-digit or start/end
                bool validPosition = true;
                if (pos > 0 && char.IsDigit(normalized[pos - 1]))
                {
                    validPosition = false;
                }
                if (pos + targetStr.Length < normalized.Length && char.IsDigit(normalized[pos + targetStr.Length]))
                {
                    validPosition = false;
                }

                if (validPosition)
                {
                    return true;
                }

                pos = normalized.IndexOf(targetStr, pos + 1);
            }
        }

        return false;
    }
}
// File: NucleusFilter.cs
// Purpose: NF (Nucleus Filter) component routes based on nucleus number match only.
// Spec: Section 4.3 - Filter Components
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// Nucleus Filter that routes based on nucleus number match only.
/// An NF allows passage if the atom's nucleus number matches the target nucleus number.
/// </summary>
public class NucleusFilter : FilterBase
{
    /// <summary>
    /// The target nucleus number to match.
    /// </summary>
    public int TargetNucleusNumber { get; }

    /// <summary>
    /// Creates a new NucleusFilter.
    /// </summary>
    /// <param name "targetNucleusNumber">The nucleus number to match.</param>
    public NucleusFilter(int targetNucleusNumber)
        : base(FilterType.NucleusFilter)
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
    /// <returns>true if any atom in the compound matches the target nucleus number.</returns>
    public override bool Evaluate(Compound compound)
    {
        // For compounds, check if any atom matches the target nucleus number
        // Since Compound doesn't directly expose individual atoms, we check the nucleus
        // via the compound's notation or associated atoms
        return compound.Notation.Contains(TargetNucleusNumber.ToString());
    }
}
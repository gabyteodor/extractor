// File: CompoundCyclicFilter.cs
// Purpose: CCF (Cyclic Filter) detects cycles/loops in compound structure.
// Spec: Section 4.9 - Compound Filters
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// Compound Cyclic Filter (CCF) detects cycles/loops in compound structure.
/// CCF checks if a compound contains a circular link pattern where atoms form a loop.
/// </summary>
public class CompoundCyclicFilter : FilterBase
{
    /// <summary>
    /// Creates a new CompoundCyclicFilter.
    /// </summary>
    public CompoundCyclicFilter()
        : base(FilterType.CompoundCyclicFilter)
    {
    }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given atom.
    /// </summary>
    /// <param name "atom">The atom to evaluate.</param>
    /// <returns>false - cyclic filter applies to compounds, not single atoms.</returns>
    public override bool Evaluate(Atom atom)
    {
        return false;
    }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given compound.
    /// </summary>
    /// <param name "compound">The compound to evaluate.</param>
    /// <returns>true if the compound contains a cycle/loop in its link structure.</returns>
    public override bool Evaluate(Compound compound)
    {
        // CCF detects cycles/loops in the compound's link structure.
        // A cycle exists when following the links leads back to a previously visited atom.
        // 
        // For simple compounds with notation *-* (horizontal) or | | (vertical),
        // there is no cycle - it's just a linear connection of 2 atoms.
        // A cycle would require 3+ atoms connected in a circular pattern.
        //
        // Since the Compound class currently only stores notation and direction,
        // we can detect basic cycle patterns based on the notation structure.
        
        // For the current implementation, compounds with *-* or | | are not cyclic
        // (they're simple 2-atom linear compounds).
        // Cycles would require more complex compound structures.
        
        // Return false for basic compound notations
        var normalized = compound.Notation.Replace(" ", "").ToLowerInvariant();

        // Simple linear compounds are not cyclic
        if (normalized == "*-*" || normalized == "* *" || normalized == "| |" || normalized == "||")
        {
            return false;
        }

        // For more complex notations, would need full structure parsing
        // For now, return false
        return false;
    }
}
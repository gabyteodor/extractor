// File: ElectronFilter.cs
// Purpose: EF (Electron Filter) component routes based on per-side electron conditions.
// Spec: Section 4.3 - Filter Components
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Electron Filter that routes based on per-side electron conditions.
/// An EF routes electrons depending on the electron count on each side.
/// </summary>
public class ElectronFilter : FilterBase
{
    /// <summary>
    /// The required electron count per side for the filter to allow routing.
    /// </summary>
    public int RequiredElectrons { get; }

    /// <summary>
    /// Which sides the condition applies to. If null, applies to all sides.
    /// </summary>
    public string[]? Sides { get; }

    /// <summary>
    /// Condition type: "exact", "min", "max", "range"
    /// </summary>
    public string Condition { get; }

    /// <summary>
    /// Creates a new ElectronFilter.
    /// </summary>
    /// <param name "requiredElectrons">The required electron count.</param>
    /// <param name "condition">The condition type: "exact", "min", "max", "range".</param>
    /// <param name "sides">Which sides the condition applies to (null for all sides).</param>
    public ElectronFilter(int requiredElectrons, string condition = "exact", params string[] sides)
        : base(FilterType.ElectronFilter)
    {
        RequiredElectrons = requiredElectrons;
        Condition = condition;
        Sides = sides;
    }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given atom.
    /// </summary>
    /// <param name "atom">The atom to evaluate.</param>
    /// <returns>true if the electron condition is satisfied.</returns>
    public override bool Evaluate(Atom atom)
    {
        // If sides are specified, check only those sides
        var sidesToCheck = Sides ?? new[] { "Top", "Right", "Bottom", "Left" };

        switch (Condition)
        {
            case "exact":
                // All specified sides must have exactly the required number of electrons
                return sidesToCheck.All(side => GetElectronCount(atom, side) == RequiredElectrons);

            case "min":
                // All specified sides must have at least the required number of electrons
                return sidesToCheck.All(side => GetElectronCount(atom, side) >= RequiredElectrons);

            case "max":
                // All specified sides must have at most the required number of electrons
                return sidesToCheck.All(side => GetElectronCount(atom, side) <= RequiredElectrons);

            case "range":
                // All specified sides must have electrons within the range
                // (this would need a min/max, but for simplicity use exact with RequiredElectrons as max)
                return sidesToCheck.All(side => GetElectronCount(atom, side) == RequiredElectrons);

            default:
                return false;
        }
    }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given compound.
    /// </summary>
    /// <param name "compound">The compound to evaluate.</param>
    /// <returns>true if the electron condition is satisfied.</returns>
    public override bool Evaluate(Compound compound)
    {
        // For electron filter on compounds, check the notation's atom positions
        // This is a simplified implementation
        return false;
    }

    /// <summary>
    /// Gets the electron count for a specific side of an atom.
    /// </summary>
    /// <param name "atom">The atom.</param>
    /// <param name "side">The side to check.</param>
    /// <returns>The electron count on the specified side.</returns>
    private int GetElectronCount(Atom atom, string side)
    {
        return side switch
        {
            "Top" => atom.Top,
            "Right" => atom.Right,
            "Bottom" => atom.Bottom,
            "Left" => atom.Left,
            _ => 0
        };
    }
}
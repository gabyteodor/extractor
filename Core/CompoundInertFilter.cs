// File: CompoundInertFilter.cs
// Purpose: IF (Inert Filter) routes compounds without any open link to success.
// Spec: Section 4.9 - Compound Filters
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Compound Inert Filter (IF). Routes a compound to success when it is inert:
/// no atom side can still form a bond. A side is open when it has 1-4 electrons
/// and is not already consumed by an existing bond. Compounds with at least one
/// open link go to fail.
/// </summary>
public class CompoundInertFilter : CompoundFilterComponent
{
    private static readonly string[] Sides = { "Top", "Right", "Bottom", "Left" };

    /// <summary>
    /// Creates a Compound Inert Filter at a grid position.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public CompoundInertFilter((int X, int Y) position, int rotation = 0)
        : base("IF", position, rotation)
    {
    }

    /// <summary>
    /// Counts the atom sides that can still form a bond: sides with 1-4 electrons
    /// that are not already used by an existing bond.
    /// </summary>
    /// <param name="compound">The compound to inspect.</param>
    /// <returns>The number of open links.</returns>
    public static int CountOpenLinks(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);

        var open = 0;
        foreach (var atom in compound.Atoms)
        {
            foreach (var side in Sides)
            {
                if (Electrons(atom.Atom, side) >= 1 && !HasBondOnSide(compound, atom, side)) open++;
            }
        }

        return open;
    }

    /// <summary>
    /// Evaluates whether the compound is inert (has no open links).
    /// </summary>
    /// <param name="compound">The compound to evaluate.</param>
    /// <returns>true when no atom side can still form a bond.</returns>
    public override bool Evaluate(Compound compound) => CountOpenLinks(compound) == 0;

    private static int Electrons(Atom atom, string side) => side switch
    {
        "Top" => atom.Top,
        "Right" => atom.Right,
        "Bottom" => atom.Bottom,
        "Left" => atom.Left,
        _ => 0
    };

    private static string SideFromTo((int X, int Y) from, (int X, int Y) to)
    {
        if (to.X == from.X + 1 && to.Y == from.Y) return "Right";
        if (to.X == from.X - 1 && to.Y == from.Y) return "Left";
        if (to.X == from.X && to.Y == from.Y + 1) return "Top";
        if (to.X == from.X && to.Y == from.Y - 1) return "Bottom";
        return string.Empty;
    }

    private static bool HasBondOnSide(Compound compound, PositionedAtom atom, string side)
    {
        foreach (var bond in compound.Bonds)
        {
            if (bond.From == (atom.X, atom.Y) && SideFromTo(bond.From, bond.To) == side) return true;
            if (bond.To == (atom.X, atom.Y) && SideFromTo(bond.To, bond.From) == side) return true;
        }

        return false;
    }

    public override string ToString() =>
        $"CompoundInertFilter(Position=({Position.X},{Position.Y}))";
}

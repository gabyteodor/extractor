// File: PatternMatcher.cs
// Purpose: Subgraph matching used by the Pattern Match win component.
// Spec: Section 7 - Goal & Progression
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Result of matching a tested compound against the win compound.
/// </summary>
public enum PatternMatchOutcome
{
    /// <summary>No embedding of the tested compound exists in the win compound.</summary>
    NoMatch,

    /// <summary>The tested compound embeds as a proper subcompound of the win compound.</summary>
    PartialMatch,

    /// <summary>The tested compound is identical to the win compound.</summary>
    FullMatch
}

/// <summary>
/// Tests whether one compound is a subgraph of another. Atoms match when their
/// nucleus number and all four electron areas match; links match when the
/// corresponding atoms are linked in the win compound.
/// </summary>
public static class PatternMatcher
{
    /// <summary>Minimum atom count for a compound to be considered a match.</summary>
    public const int MinimumAtoms = 3;

    /// <summary>Minimum link count for a compound to be considered a match.</summary>
    public const int MinimumLinks = 2;

    /// <summary>
    /// Matches a tested compound against the win compound. Both compounds are
    /// normalized first (translation only), so absolute grid offsets do not matter
    /// while rotation and mirroring still do. Tested compounds smaller than
    /// <see cref="MinimumAtoms"/> atoms or <see cref="MinimumLinks"/> links never match.
    /// </summary>
    /// <param name="tested">The compound produced by the player's network.</param>
    /// <param name="target">The win compound.</param>
    /// <returns>No match, a proper subcompound match, or an identical match.</returns>
    public static PatternMatchOutcome Match(Compound tested, Compound target)
    {
        ArgumentNullException.ThrowIfNull(tested);
        ArgumentNullException.ThrowIfNull(target);

        var source = NormalizedCopy(tested);
        var win = NormalizedCopy(target);
        if (source.Atoms.Count < MinimumAtoms || source.Bonds.Count < MinimumLinks)
            return PatternMatchOutcome.NoMatch;
        if (win.Atoms.Count == 0) return PatternMatchOutcome.NoMatch;
        if (source.Atoms.Count > win.Atoms.Count) return PatternMatchOutcome.NoMatch;

        var winAtoms = new Dictionary<(int X, int Y), PositionedAtom>();
        foreach (var atom in win.Atoms) winAtoms[(atom.X, atom.Y)] = atom;

        var winBonds = new HashSet<((int X, int Y) From, (int X, int Y) To)>();
        foreach (var bond in win.Bonds) winBonds.Add(Canonical(bond.From, bond.To));

        // Atoms are normalized top-left first, so the origin atom is the anchor.
        var origin = source.Atoms[0];
        foreach (var candidate in win.Atoms)
        {
            if (!origin.Atom.SameAs(candidate.Atom)) continue;

            var offsetX = candidate.X - origin.X;
            var offsetY = candidate.Y - origin.Y;
            var mapped = new Dictionary<(int X, int Y), (int X, int Y)>();
            var atomsMatch = true;

            foreach (var atom in source.Atoms)
            {
                var position = (atom.X + offsetX, atom.Y + offsetY);
                if (!winAtoms.TryGetValue(position, out var winAtom) || !atom.Atom.SameAs(winAtom.Atom))
                {
                    atomsMatch = false;
                    break;
                }
                mapped[(atom.X, atom.Y)] = position;
            }

            if (!atomsMatch) continue;

            var bondsMatch = source.Bonds.All(bond =>
                mapped.TryGetValue((bond.From.X, bond.From.Y), out var from)
                && mapped.TryGetValue((bond.To.X, bond.To.Y), out var to)
                && winBonds.Contains(Canonical(from, to)));

            if (!bondsMatch) continue;

            return source.Atoms.Count == win.Atoms.Count && source.Bonds.Count == win.Bonds.Count
                ? PatternMatchOutcome.FullMatch
                : PatternMatchOutcome.PartialMatch;
        }

        return PatternMatchOutcome.NoMatch;
    }

    private static ((int X, int Y) From, (int X, int Y) To) Canonical(
        (int X, int Y) from, (int X, int Y) to) =>
        from.X < to.X || (from.X == to.X && from.Y <= to.Y) ? (from, to) : (to, from);

    private static Compound NormalizedCopy(Compound compound)
    {
        var copy = new Compound(compound.Notation)
        {
            Direction = compound.Direction,
            AtomPositions = compound.AtomPositions
        };
        foreach (var atom in compound.Atoms)
            copy.Atoms.Add(new PositionedAtom(atom.Atom, atom.X, atom.Y));
        foreach (var bond in compound.Bonds)
            copy.Bonds.Add(new CompoundBond(bond.From, bond.To, bond.Strength));
        copy.Normalize();
        return copy;
    }
}

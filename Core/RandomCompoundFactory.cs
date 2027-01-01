// File: RandomCompoundFactory.cs
// Purpose: Builds random valid connected compounds of a requested size.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Creates random valid connected compounds with orthogonal bonds and matching
/// bond-side electron counts.
/// </summary>
public static class RandomCompoundFactory
{
    /// <summary>
    /// Creates a random valid connected compound with the requested number of atoms.
    /// </summary>
    /// <param name="atomCount">Number of atoms to include (at least 2).</param>
    /// <param name="rng">Random source for shape, bonds, nuclei and electrons.</param>
    /// <returns>A normalized valid compound.</returns>
    public static Compound Create(int atomCount, Random rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        if (atomCount < 2) throw new ArgumentOutOfRangeException(nameof(atomCount));

        var positions = new List<(int X, int Y)> { (0, 0) };
        var edges = new List<((int X, int Y) From, (int X, int Y) To, int Strength)>();
        var directions = new[] { (X: 1, Y: 0), (X: -1, Y: 0), (X: 0, Y: 1), (X: 0, Y: -1) };

        while (positions.Count < atomCount)
        {
            var candidates = new List<((int X, int Y) Parent, (int X, int Y) Position)>();
            foreach (var position in positions)
            {
                foreach (var direction in directions)
                {
                    var neighbor = (position.X + direction.X, position.Y + direction.Y);
                    if (!positions.Contains(neighbor))
                        candidates.Add((position, neighbor));
                }
            }

            var choice = candidates[rng.Next(candidates.Count)];
            positions.Add(choice.Position);
            edges.Add((choice.Parent, choice.Position, rng.Next(1, 5)));
        }

        var sides = new Dictionary<(int X, int Y), int[]>();
        foreach (var position in positions)
        {
            var electronSides = new int[4];
            for (var side = 0; side < electronSides.Length; side++)
                electronSides[side] = rng.Next(0, 5);
            sides[position] = electronSides;
        }

        foreach (var edge in edges)
        {
            var fromSide = SideIndexForStep(edge.To.X - edge.From.X, edge.To.Y - edge.From.Y);
            var toSide = SideIndexForStep(edge.From.X - edge.To.X, edge.From.Y - edge.To.Y);
            sides[edge.From][fromSide] = edge.Strength;
            sides[edge.To][toSide] = edge.Strength;
        }

        var compound = new Compound("*");
        foreach (var position in positions)
        {
            var electronSides = sides[position];
            var atom = new Atom(
                electronSides[0], electronSides[1], electronSides[2], electronSides[3],
                rng.Next(1, 100));
            compound.Atoms.Add(new PositionedAtom(atom, position.X, position.Y));
        }

        foreach (var edge in edges)
            compound.Bonds.Add(new CompoundBond(edge.From, edge.To, edge.Strength));

        compound.Normalize();
        return compound;
    }

    private static int SideIndexForStep(int dx, int dy) => (dx, dy) switch
    {
        (0, 1) => 0,  // Top
        (1, 0) => 1,  // Right
        (0, -1) => 2, // Bottom
        (-1, 0) => 3, // Left
        _ => 0
    };
}

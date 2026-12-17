// File: AtomPattern.cs
// Purpose: Creates deterministic electron distributions for newly produced atoms.
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Builds atom patterns by filling four-electron areas clockwise from a starting side.
/// </summary>
public static class AtomPattern
{
    /// <summary>
    /// Creates an atom with a deterministic electron distribution.
    /// </summary>
    /// <param name="nucleusNumber">The atom nucleus number.</param>
    /// <param name="electronCount">The total electrons, from 1 to 16.</param>
    /// <param name="rotation">The starting side rotation: 0, 90, 180, or 270 degrees.</param>
    /// <returns>The constructed atom.</returns>
    public static Atom Create(int nucleusNumber, int electronCount, int rotation = 0)
    {
        if (electronCount < 1 || electronCount > 16)
            throw new ArgumentOutOfRangeException(nameof(electronCount));

        var electrons = new int[4];
        var startingSide = ((rotation / 90) % 4 + 4) % 4;
        for (var index = 0; index < electronCount; index++)
        {
            electrons[(startingSide + index / 4) % 4]++;
        }

        return new Atom(electrons[0], electrons[1], electrons[2], electrons[3], nucleusNumber);
    }
}

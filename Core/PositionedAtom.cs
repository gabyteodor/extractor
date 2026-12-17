// File: PositionedAtom.cs
// Purpose: Associates an atom with its coordinates in a compound grid.
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents an atom at a position in a compound's orthogonal grid.
/// </summary>
public class PositionedAtom
{
    /// <summary>
    /// Gets or sets the atom at this position.
    /// </summary>
    public Atom Atom { get; set; }

    /// <summary>
    /// Gets or sets the horizontal grid coordinate.
    /// </summary>
    public int X { get; set; }

    /// <summary>
    /// Gets or sets the vertical grid coordinate.
    /// </summary>
    public int Y { get; set; }

    /// <summary>
    /// Creates a positioned atom.
    /// </summary>
    /// <param name="atom">The atom to place.</param>
    /// <param name="x">The horizontal grid coordinate.</param>
    /// <param name="y">The vertical grid coordinate.</param>
    public PositionedAtom(Atom atom, int x, int y)
    {
        Atom = atom ?? throw new ArgumentNullException(nameof(atom));
        X = x;
        Y = y;
    }
}

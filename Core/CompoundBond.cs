// File: CompoundBond.cs
// Purpose: Defines an orthogonal link between two positions in a compound grid.
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents a bond between two orthogonally adjacent atom positions.
/// Bond strength equals the number of electrons consumed on each connecting side
/// (all electrons on that side are committed to the bond). The strength is known
/// when the bond is created and stored as a read-only property.
/// </summary>
public class CompoundBond
{
    /// <summary>
    /// Gets the first atom position.
    /// </summary>
    public (int X, int Y) From { get; }

    /// <summary>
    /// Gets the second atom position.
    /// </summary>
    public (int X, int Y) To { get; }

    /// <summary>
    /// Gets the bond strength: electrons consumed on each connecting side (1–4).
    /// Defaults to 1 (weak bond).
    /// </summary>
    public int Strength { get; }

    /// <summary>
    /// Creates a bond between two orthogonally adjacent positions with default strength 1.
    /// </summary>
    /// <param name="from">The first atom position.</param>
    /// <param name="to">The second atom position.</param>
    /// <exception cref="ArgumentException">Thrown when the positions are not adjacent.</exception>
    public CompoundBond((int X, int Y) from, (int X, int Y) to)
        : this(from, to, 1)
    {
    }

    /// <summary>
    /// Creates a bond between two orthogonally adjacent positions with the specified strength.
    /// </summary>
    /// <param name="from">The first atom position.</param>
    /// <param name="to">The second atom position.</param>
    /// <param name="strength">Bond strength: electrons consumed on each side (1–4).</param>
    /// <exception cref="ArgumentException">Thrown when the positions are not adjacent.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when strength is outside 1–4.</exception>
    public CompoundBond((int X, int Y) from, (int X, int Y) to, int strength)
    {
        var distance = Math.Abs(from.X - to.X) + Math.Abs(from.Y - to.Y);
        if (distance != 1)
        {
            throw new ArgumentException("A compound bond must connect orthogonally adjacent atom positions.", nameof(to));
        }
        if (strength < 1 || strength > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(strength), "Bond strength must be between 1 and 4.");
        }

        From = from;
        To = to;
        Strength = strength;
    }
}

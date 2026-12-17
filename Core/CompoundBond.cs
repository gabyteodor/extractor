// File: CompoundBond.cs
// Purpose: Defines an orthogonal link between two positions in a compound grid.
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents a bond between two orthogonally adjacent atom positions.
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
    /// Creates a bond between two orthogonally adjacent positions.
    /// </summary>
    /// <param name="from">The first atom position.</param>
    /// <param name="to">The second atom position.</param>
    /// <exception cref="ArgumentException">Thrown when the positions are not adjacent.</exception>
    public CompoundBond((int X, int Y) from, (int X, int Y) to)
    {
        var distance = Math.Abs(from.X - to.X) + Math.Abs(from.Y - to.Y);
        if (distance != 1)
        {
            throw new ArgumentException("A compound bond must connect orthogonally adjacent atom positions.", nameof(to));
        }

        From = from;
        To = to;
    }
}

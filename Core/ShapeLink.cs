// File: ShapeLink.cs
// Purpose: One drawn link (line) of a Compound Shape Filter skeleton.
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// One link of a Compound Shape Filter skeleton: two orthogonally adjacent atom
/// positions plus an optional bond-strength condition. The atoms are the endpoints
/// of the drawn line.
/// </summary>
public sealed class ShapeLink
{
    /// <summary>Strength condition meaning "any bond strength".</summary>
    public const int AnyStrength = 0;

    /// <summary>Minimum required bond strength.</summary>
    public const int MinimumStrength = 1;

    /// <summary>Maximum required bond strength.</summary>
    public const int MaximumStrength = 4;

    /// <summary>
    /// Gets the first atom position (one end of the line).
    /// </summary>
    public (int X, int Y) From { get; }

    /// <summary>
    /// Gets the second atom position (the other end of the line).
    /// </summary>
    public (int X, int Y) To { get; }

    /// <summary>
    /// Gets or sets the required bond strength, or <see cref="AnyStrength"/> when
    /// any bond strength satisfies the link.
    /// </summary>
    public int Strength { get; set; }

    /// <summary>
    /// Creates a skeleton link between two orthogonally adjacent positions.
    /// </summary>
    /// <param name="from">The first atom position.</param>
    /// <param name="to">The second atom position.</param>
    /// <param name="strength">Required bond strength, or <see cref="AnyStrength"/> for any.</param>
    /// <exception cref="ArgumentException">Thrown when the positions are not orthogonally adjacent.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when strength is outside 0–4.</exception>
    public ShapeLink((int X, int Y) from, (int X, int Y) to, int strength = AnyStrength)
    {
        if (Math.Abs(from.X - to.X) + Math.Abs(from.Y - to.Y) != 1)
        {
            throw new ArgumentException("A shape link must connect orthogonally adjacent atom positions.", nameof(to));
        }
        if (strength < AnyStrength || strength > MaximumStrength)
        {
            throw new ArgumentOutOfRangeException(nameof(strength), "Link strength must be any (0) or between 1 and 4.");
        }

        From = from;
        To = to;
        Strength = strength;
    }

    /// <summary>
    /// Returns true when the bond endpoints are the same pair, in either order.
    /// </summary>
    public bool Connects((int X, int Y) a, (int X, int Y) b) =>
        (From == a && To == b) || (From == b && To == a);

    public override string ToString() =>
        $"({From.X},{From.Y})-({To.X},{To.Y}):{(Strength == AnyStrength ? "*" : Strength.ToString())}";
}

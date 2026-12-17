// File: Atom.cs
// Purpose: Defines the Atom type and electron area logic.
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents an atom with electron distribution across four areas: Top, Right, Bottom, Left.
/// Orientation matters: an atom with 1 electron on the left is different from one with 1 electron on the right.
/// </summary>
public class Atom
{
    /// <summary>
    /// Gets or sets the electron count on the top area.
    /// </summary>
    public int Top { get; set; }

    /// <summary>
    /// Gets or sets the electron count on the right area.
    /// </summary>
    public int Right { get; set; }

    /// <summary>
    /// Gets or sets the electron count on the bottom area.
    /// </summary>
    public int Bottom { get; set; }

    /// <summary>
    /// Gets or sets the electron count on the left area.
    /// </summary>
    public int Left { get; set; }

    /// <summary>
    /// Total electron count across all areas.
    /// </summary>
    public int TotalElectrons => Top + Right + Bottom + Left;

    /// <summary>
    /// The nucleus number (atom type) of this atom, ranging from 1 to 99.
    /// Determines the element and affects probability calculations.
    /// </summary>
    public int NucleusNumber { get; set; }

    /// <summary>
    /// Creates a new atom with the specified electron distribution.
    /// Each area can hold 0-4 electrons.
    /// </summary>
    /// <param name="top">Electrons on top area (0-4)</param>
    /// <param name="right">Electrons on right area (0-4)</param>
    /// <param name="bottom">Electrons on bottom area (0-4)</param>
    /// <param name="left">Electrons on left area (0-4)</param>
    /// <param name="nucleusNumber">The nucleus number (atom type, 1-99). Defaults to 1.</param>
    public Atom(int top, int right, int bottom, int left, int nucleusNumber = 1)
    {
        Top = top > 4 ? 4 : top < 0 ? 0 : top;
        Right = right > 4 ? 4 : right < 0 ? 0 : right;
        Bottom = bottom > 4 ? 4 : bottom < 0 ? 0 : bottom;
        Left = left > 4 ? 4 : left < 0 ? 0 : left;
        NucleusNumber = nucleusNumber;
    }

    /// <summary>
    /// Checks if the atom is saturated (all 4 areas have electrons).
    /// </summary>
    public bool IsSaturated => TotalElectrons >= 16; // 4 per area × 4 areas

    /// <summary>
    /// Gets the number of loose (available) electron sides.
    /// A side is "loose" if it has fewer than 4 electrons and can accept a link.
    /// </summary>
    public int LooseSides => (Top < 4 ? 1 : 0) + (Right < 4 ? 1 : 0) + (Bottom < 4 ? 1 : 0) + (Left < 4 ? 1 : 0);

    /// <summary>
    /// Returns a string representation of the atom's notation.
    /// </summary>
    public string ToNotation()
    {
        var parts = new[] { Top, Right, Bottom, Left };
        return string.Join(" ", parts);
    }

    /// <summary>
    /// Determines if this atom can link on the specified side.
    /// </summary>
    /// <param name="side">The side to check (Top, Right, Bottom, Left)</param>
    /// <returns>true if the side has fewer than 4 electrons (can accept a link)</returns>
    public bool CanLink(string side)
    {
        return side switch
        {
            "Top" => Top < 4,
            "Right" => Right < 4,
            "Bottom" => Bottom < 4,
            "Left" => Left < 4,
            _ => false
        };
    }

    /// <summary>
    /// Creates a new atom with an electron added to the specified side.
    /// </summary>
    /// <param name="side">The side to add the electron to</param>
    /// <returns>A new atom with the electron added</returns>
    public Atom AddElectron(string side)
    {
        return side switch
        {
            "Top" => new Atom(Top + 1, Right, Bottom, Left),
            "Right" => new Atom(Top, Right + 1, Bottom, Left),
            "Bottom" => new Atom(Top, Right, Bottom + 1, Left),
            "Left" => new Atom(Top, Right, Bottom, Left + 1),
            _ => this
        };
    }

    /// <summary>
    /// Removes an electron from the specified side.
    /// </summary>
    /// <param name="side">The side to remove the electron from</param>
    /// <returns>A new atom with the electron removed</returns>
    public Atom RemoveElectron(string side)
    {
        return side switch
        {
            "Top" => Top > 0 ? new Atom(Top - 1, Right, Bottom, Left) : this,
            "Right" => Right > 0 ? new Atom(Top, Right - 1, Bottom, Left) : this,
            "Bottom" => Bottom > 0 ? new Atom(Top, Right, Bottom - 1, Left) : this,
            "Left" => Left > 0 ? new Atom(Top, Right, Bottom, Left - 1) : this,
            _ => this
        };
    }

    public override string ToString()
    {
        return $"Atom(T:{Top},R:{Right},B:{Bottom},L:{Left}) [e={TotalElectrons}]";
    }

    public bool Equals(Atom? other)
    {
        if (other is null) return false;
        return Top == other.Top && Right == other.Right && Bottom == other.Bottom && Left == other.Left;
    }

    public override bool Equals(object? obj)
    {
        return obj is Atom other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Top, Right, Bottom, Left);
    }

    /// <summary>
    /// Determines whether this atom is the same as another atom: same nucleus number
    /// and the same electron configuration on all four areas. Orientation matters,
    /// so electrons on different areas are not interchangeable.
    /// </summary>
    /// <param name="other">The other atom to compare with.</param>
    /// <returns>true when both atoms have the same nucleus number and electron configuration.</returns>
    public bool SameAs(Atom? other)
    {
        if (other is null) return false;
        return NucleusNumber == other.NucleusNumber
            && Top == other.Top
            && Right == other.Right
            && Bottom == other.Bottom
            && Left == other.Left;
    }
}
// File: CompoundNotation.cs
// Purpose: Parses and validates compound notation: *-* (horizontal), | | (vertical)
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents the notation of a compound link between two atoms.
/// Supports two formats:
/// - *-* : horizontal (horizontal link)
/// - | | : vertical (vertical link)
/// Rotations are not equivalent; only 90-degree links are allowed.
/// </summary>
public enum LinkDirection
{
    /// <summary>
    /// Horizontal link: *-* format
    /// </summary>
    Horizontal,

    /// <summary>
    /// Vertical link: | | format
    /// </summary>
    Vertical
}

/// <summary>
/// Parses a compound notation string into a LinkDirection.
/// Supported formats:
/// - " *-* " or "*-*" : horizontal link
/// - " | | " or "| |" : vertical link
/// </summary>
public static class CompoundNotationParser
{
    /// <summary>
    /// Tries to parse a notation string into a LinkDirection.
    /// </summary>
    /// <param name="notation">The notation string to parse.</param>
    /// <param name="direction">The parsed LinkDirection, if successful.</param>
    /// <returns>true if the notation was successfully parsed; otherwise, false.</returns>
    public static bool TryParse(string notation, out LinkDirection direction)
    {
        if (string.IsNullOrWhiteSpace(notation))
        {
            direction = LinkDirection.Horizontal;
            return false;
        }

        // Normalize the notation: remove spaces, convert to lowercase for comparison
        var normalized = notation.Replace(" ", "").ToLowerInvariant();

        // Check for horizontal link: *-*
        if (normalized == "*-*")
        {
            direction = LinkDirection.Horizontal;
            return true;
        }

        // Check for vertical link: | |
        if (normalized == "| |" || normalized == "||")
        {
            direction = LinkDirection.Vertical;
            return true;
        }

        direction = LinkDirection.Horizontal;
        return false;
    }

    /// <summary>
    /// Returns the notation string for the specified LinkDirection.
    /// </summary>
    /// <param name="direction">The LinkDirection.</param>
    /// <returns>The notation string.</returns>
    public static string ToNotation(LinkDirection direction)
    {
        return direction switch
        {
            LinkDirection.Horizontal => "*-*",
            LinkDirection.Vertical => "| |",
            _ => "*-*"
        };
    }

    /// <summary>
    /// Determines if the link is valid according to the spec rules.
    /// - 90-degree links only
    /// - Rotations are not equivalent
    /// </summary>
    /// <param name="direction">The link direction to validate.</param>
    /// <returns>true if the link direction is valid.</returns>
    public static bool IsValidDirection(LinkDirection direction)
    {
        return direction == LinkDirection.Horizontal || direction == LinkDirection.Vertical;
    }
}

/// <summary>
/// Represents a compound with its notation and link information.
/// </summary>
public class Compound
{
    /// <summary>
    /// Gets the notation string (e.g., "*-*", "| |").
    /// </summary>
    public string Notation { get; set; }

    /// <summary>
    /// Gets the link direction.
    /// </summary>
    public LinkDirection Direction { get; set; }

    /// <summary>
    /// Gets the atom positions involved in the link.
    /// </summary>
    public (int Top, int Right, int Bottom, int Left) AtomPositions { get; set; }

    /// <summary>
    /// Gets or sets the atoms and their positions in the compound grid.
    /// </summary>
    public IList<PositionedAtom> Atoms { get; set; } = new List<PositionedAtom>();

    /// <summary>
    /// Gets or sets the bonds connecting atoms in the compound grid.
    /// </summary>
    public IList<CompoundBond> Bonds { get; set; } = new List<CompoundBond>();

    /// <summary>
    /// Creates a compound containing one atom and no bonds.
    /// </summary>
    /// <param name="atom">The atom to wrap in a single-atom compound.</param>
    public Compound(Atom atom)
        : this("*")
    {
        Atoms.Add(new PositionedAtom(atom, 0, 0));
    }

    /// <summary>
    /// Creates a new Compound with the specified notation.
    /// </summary>
    /// <param name="notation">The notation string (e.g., "*", "*-*", "| |").</param>
    public Compound(string notation)
    {
        Notation = notation.Trim();
        if (CompoundNotationParser.TryParse(notation, out var direction))
        {
            Direction = direction;
        }
        else
        {
            Direction = LinkDirection.Horizontal;
        }
    }

    public override string ToString()
    {
        return $"Compound(Notation={Notation}, Direction={Direction})";
    }
}
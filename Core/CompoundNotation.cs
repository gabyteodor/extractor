// File: CompoundNotation.cs
// Purpose: Parses and validates compound notation: *-* (horizontal), | | (vertical)
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Generic;
using System.Linq;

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

    /// <summary>
    /// Normalizes this compound in place. The top-left atom (highest Y, then lowest X)
    /// becomes the (0,0) origin, every other atom is shifted by the same delta,
    /// bonds are shifted with their atoms, and atoms are reordered top-left first
    /// (descending Y, then ascending X).
    /// </summary>
    public void Normalize()
    {
        if (Atoms.Count == 0) return;

        var origin = Atoms
            .OrderByDescending(a => a.Y)
            .ThenBy(a => a.X)
            .First();

        int deltaX = -origin.X;
        int deltaY = -origin.Y;

        foreach (var atom in Atoms)
        {
            atom.X += deltaX;
            atom.Y += deltaY;
        }

        var shiftedBonds = Bonds
            .Select(b =>
            {
                var (from, to) = OrderBondEndpoints(
                    (b.From.X + deltaX, b.From.Y + deltaY),
                    (b.To.X + deltaX, b.To.Y + deltaY));
                return new CompoundBond(from, to, b.Strength);
            })
            .ToList();
        Bonds.Clear();
        foreach (var bond in shiftedBonds) Bonds.Add(bond);

        var orderedAtoms = Atoms
            .OrderByDescending(a => a.Y)
            .ThenBy(a => a.X)
            .ToList();
        Atoms.Clear();
        foreach (var atom in orderedAtoms) Atoms.Add(atom);
    }

    /// <summary>
    /// Determines whether this compound is the same as another compound: same atoms,
    /// the same electron configuration, and the same orientation (relative positions
    /// and bonds). Absolute offset in the grid does not matter; rotation or mirroring
    /// does, so two compounds with the same atoms arranged differently are not the same.
    /// </summary>
    /// <param name="other">The other compound to compare with.</param>
    /// <returns>true when both compounds are identical in atoms, configuration, and orientation.</returns>
    public bool SameAs(Compound? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (Atoms.Count != other.Atoms.Count || Bonds.Count != other.Bonds.Count) return false;

        if (!AtomSignatures(Atoms).SequenceEqual(AtomSignatures(other.Atoms))) return false;

        var thisMinX = Atoms.Min(a => a.X);
        var thisMinY = Atoms.Min(a => a.Y);
        var otherMinX = other.Atoms.Min(a => a.X);
        var otherMinY = other.Atoms.Min(a => a.Y);

        return BondSignatures(Bonds, thisMinX, thisMinY)
            .SequenceEqual(BondSignatures(other.Bonds, otherMinX, otherMinY));
    }

    /// <summary>
    /// Produces a sortable, offset-normalized signature for each atom in a compound:
    /// "relX,relY|nucleus|top|right|bottom|left". Sorting makes comparison order-independent.
    /// </summary>
    private static IList<string> AtomSignatures(IList<PositionedAtom> atoms)
    {
        var minX = atoms.Min(a => a.X);
        var minY = atoms.Min(a => a.Y);
        return atoms
            .Select(a => $"{a.X - minX},{a.Y - minY}|{a.Atom.NucleusNumber}|{a.Atom.Top}|{a.Atom.Right}|{a.Atom.Bottom}|{a.Atom.Left}")
            .OrderBy(s => s)
            .ToList();
    }

    /// <summary>
    /// Produces a sortable, offset-normalized signature for each bond:
    /// "fromX,fromY|toX,toY|strength". Bond endpoints are unordered, so they are
    /// canonicalized before comparison.
    /// </summary>
    private static IList<string> BondSignatures(IList<CompoundBond> bonds, int minX, int minY)
    {
        return bonds
            .Select(b =>
            {
                var (from, to) = OrderBondEndpoints(
                    (b.From.X - minX, b.From.Y - minY),
                    (b.To.X - minX, b.To.Y - minY));
                return $"{from.X},{from.Y}|{to.X},{to.Y}|{b.Strength}";
            })
            .OrderBy(s => s)
            .ToList();
    }

    /// <summary>
    /// Orders a bond's endpoints deterministically: by X, then Y. A bond is an
    /// undirected link, so its endpoint order carries no meaning.
    /// </summary>
    private static ((int X, int Y) From, (int X, int Y) To) OrderBondEndpoints(
        (int X, int Y) from, (int X, int Y) to)
    {
        return from.X < to.X || (from.X == to.X && from.Y <= to.Y)
            ? (from, to)
            : (to, from);
    }
}
// File: CompoundShapeFilter.cs
// Purpose: CSF (Shape Filter) matches a compound against a user-drawn skeleton.
// Spec: Section 4.9 - Compound Filters
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Compound Shape Filter (CSF). Routes a compound to success when it matches the
/// skeleton drawn by the user: a set of links (lines) between adjacent atom
/// positions, each with an optional bond-strength condition. Matching compares
/// atom positions and links in the drawn orientation (no rotation or mirroring).
/// In <see cref="ExactMode"/> the compound must contain exactly the drawn atoms and
/// links; in <see cref="ContainsMode"/> the skeleton may appear anywhere inside a
/// larger compound.
/// </summary>
public class CompoundShapeFilter : CompoundFilterComponent
{
    /// <summary>Match mode: the compound must equal the skeleton.</summary>
    public const string ExactMode = "exact";

    /// <summary>Match mode: the skeleton must appear inside the compound.</summary>
    public const string ContainsMode = "contains";

    private readonly List<ShapeLink> _links = new();

    /// <summary>
    /// Gets or sets the match mode: <see cref="ExactMode"/> or <see cref="ContainsMode"/>.
    /// </summary>
    public string MatchMode { get; set; } = ExactMode;

    /// <summary>
    /// Gets the drawn skeleton links.
    /// </summary>
    public IReadOnlyList<ShapeLink> Links => _links;

    /// <summary>
    /// Creates a Compound Shape Filter at a grid position.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public CompoundShapeFilter((int X, int Y) position, int rotation = 0)
        : base("CSF", position, rotation)
    {
    }

    /// <summary>
    /// Replaces the skeleton links.
    /// </summary>
    /// <param name="links">The links to draw.</param>
    public void SetLinks(IEnumerable<ShapeLink>? links)
    {
        _links.Clear();
        if (links is null) return;
        foreach (var link in links) _links.Add(link);
    }

    /// <summary>
    /// Finds the drawn link connecting two positions, in either direction.
    /// </summary>
    public ShapeLink? FindLink((int X, int Y) from, (int X, int Y) to) =>
        _links.FirstOrDefault(link => link.Connects(from, to));

    /// <summary>
    /// Adds a link when absent, or removes it when already drawn.
    /// </summary>
    /// <returns>true when the link was added.</returns>
    public bool ToggleLink((int X, int Y) from, (int X, int Y) to)
    {
        var existing = FindLink(from, to);
        if (existing is not null)
        {
            _links.Remove(existing);
            return false;
        }

        _links.Add(new ShapeLink(from, to));
        return true;
    }

    /// <summary>
    /// Sets the strength condition of a drawn link.
    /// </summary>
    public void SetLinkStrength((int X, int Y) from, (int X, int Y) to, int strength)
    {
        var link = FindLink(from, to);
        if (link is null) return;
        link.Strength = Math.Clamp(strength, ShapeLink.AnyStrength, ShapeLink.MaximumStrength);
    }

    /// <summary>
    /// Encodes the skeleton links as text: "x,y>x,y:s" entries separated by ';',
    /// where s is '*' (any strength) or 1–4.
    /// </summary>
    public string EncodeSkeleton() => EncodeSkeleton(_links);

    /// <summary>
    /// Encodes skeleton links as text: "x,y>x,y:s" entries separated by ';'.
    /// </summary>
    public static string EncodeSkeleton(IEnumerable<ShapeLink> links)
    {
        ArgumentNullException.ThrowIfNull(links);
        return string.Join(";", links.Select(link =>
            string.Format(CultureInfo.InvariantCulture, "{0},{1}>{2},{3}:{4}",
                link.From.X, link.From.Y, link.To.X, link.To.Y,
                link.Strength == ShapeLink.AnyStrength ? "*" : link.Strength.ToString(CultureInfo.InvariantCulture))));
    }

    /// <summary>
    /// Parses skeleton text produced by <see cref="EncodeSkeleton(IEnumerable{ShapeLink})"/>.
    /// Invalid entries are skipped.
    /// </summary>
    public static IList<ShapeLink> DecodeSkeleton(string? text)
    {
        var links = new List<ShapeLink>();
        if (string.IsNullOrWhiteSpace(text)) return links;

        foreach (var entry in text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = entry.Split(':', 2);
            if (parts.Length != 2) continue;

            var ends = parts[0].Split('>', 2);
            if (ends.Length != 2) continue;

            var from = ParsePosition(ends[0]);
            var to = ParsePosition(ends[1]);
            if (from is null || to is null) continue;

            if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var strength))
            {
                if (parts[1] != "*") continue;
                strength = ShapeLink.AnyStrength;
            }

            try
            {
                links.Add(new ShapeLink(from.Value, to.Value, strength));
            }
            catch (ArgumentException)
            {
                // Skip malformed entries such as non-adjacent positions or invalid strength.
            }
        }

        return links;
    }

    private static (int X, int Y)? ParsePosition(string text)
    {
        var parts = text.Split(',', 2);
        if (parts.Length != 2) return null;
        if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var x)) return null;
        if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var y)) return null;
        return (x, y);
    }

    /// <summary>
    /// Evaluates whether the compound matches the drawn skeleton.
    /// </summary>
    /// <param name="compound">The compound to evaluate.</param>
    /// <returns>true when every drawn link (and its strength condition) matches.</returns>
    public override bool Evaluate(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);
        if (_links.Count == 0 || compound.Atoms.Count == 0) return false;

        var skeletonAtoms = new HashSet<(int X, int Y)>();
        foreach (var link in _links)
        {
            skeletonAtoms.Add(link.From);
            skeletonAtoms.Add(link.To);
        }

        var compoundAtoms = new HashSet<(int X, int Y)>(compound.Atoms.Select(atom => (atom.X, atom.Y)));
        var exact = !string.Equals(MatchMode, ContainsMode, StringComparison.OrdinalIgnoreCase);
        if (exact && (compoundAtoms.Count != skeletonAtoms.Count || compound.Bonds.Count != _links.Count))
            return false;

        var bonds = new Dictionary<((int X, int Y) A, (int X, int Y) B), List<int>>();
        foreach (var bond in compound.Bonds)
        {
            var key = Ordered(bond.From, bond.To);
            if (!bonds.TryGetValue(key, out var strengths))
                bonds[key] = strengths = new List<int>();
            strengths.Add(bond.Strength);
        }

        var skeletonMinX = skeletonAtoms.Min(atom => atom.X);
        var skeletonMinY = skeletonAtoms.Min(atom => atom.Y);
        var compoundMinX = compoundAtoms.Min(atom => atom.X);
        var compoundMinY = compoundAtoms.Min(atom => atom.Y);

        IEnumerable<(int X, int Y)> offsets;
        if (exact)
        {
            offsets = new[] { (compoundMinX - skeletonMinX, compoundMinY - skeletonMinY) };
        }
        else
        {
            // Any embedding maps at least one skeleton atom onto a compound atom,
            // so anchoring every skeleton atom to every compound atom covers all
            // possible placements of the skeleton inside the compound.
            var anchor = skeletonAtoms.First();
            offsets = compoundAtoms.Select(atom => (atom.X - anchor.X, atom.Y - anchor.Y)).Distinct();
        }

        foreach (var (offsetX, offsetY) in offsets)
        {
            if (!skeletonAtoms.All(atom => compoundAtoms.Contains((atom.X + offsetX, atom.Y + offsetY))))
                continue;

            var linksMatch = _links.All(link =>
            {
                var key = Ordered(
                    (link.From.X + offsetX, link.From.Y + offsetY),
                    (link.To.X + offsetX, link.To.Y + offsetY));
                return bonds.TryGetValue(key, out var strengths)
                    && (link.Strength == ShapeLink.AnyStrength || strengths.Contains(link.Strength));
            });

            if (linksMatch) return true;
        }

        return false;
    }

    private static ((int X, int Y) A, (int X, int Y) B) Ordered((int X, int Y) from, (int X, int Y) to) =>
        from.X < to.X || (from.X == to.X && from.Y <= to.Y) ? (from, to) : (to, from);

    public override string ToString() =>
        $"CompoundShapeFilter(Position=({Position.X},{Position.Y}), Mode={MatchMode}, Skeleton={EncodeSkeleton()})";
}

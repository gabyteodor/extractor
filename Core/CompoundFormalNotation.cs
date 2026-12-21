// File: CompoundFormalNotation.cs
// Purpose: Parses, validates, and serializes the formal compound notation C = { atoms, links }.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace ElementalSynthesis.Core;

/// <summary>
/// Result of parsing a formal compound notation.
/// </summary>
public sealed class FormalNotationParseResult
{
    /// <summary>
    /// Whether parsing and validation succeeded.
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    /// The parsed compound, if successful.
    /// </summary>
    public Compound? Compound { get; init; }

    /// <summary>
    /// Validation errors, if unsuccessful.
    /// </summary>
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Static lookup table for base-5 electron encoding.
/// <para>
/// Each atom stores its 4 electron areas (Top, Right, Bottom, Left) as a single
/// integer E in base 10, where E is the base-5 value of the 4 digits:
/// <c>E = eTop * 5^3 + eRight * 5^2 + eBottom * 5^1 + eLeft * 5^0</c>.
/// </para>
/// <para>
/// Valid range: 0 to 624 (all digits 0-4).  Example: (1,3,0,1) base 5 = 201 base 10.
/// </para>
/// <para>
/// Deserialization is a dictionary lookup: <c>ElectronMap[201] = [1,3,0,1]</c>.
/// </para>
/// </summary>
public static class ElectronEncoding
{
    /// <summary>
    /// Lookup table: key = base-10 encoded electron value (0–624),
    /// value = int[4] with base-5 digits [eTop, eRight, eBottom, eLeft].
    /// </summary>
    public static readonly IReadOnlyDictionary<int, int[]> ElectronMap;

    static ElectronEncoding()
    {
        var map = new Dictionary<int, int[]>(625);
        for (int e = 0; e <= 624; e++)
        {
            int[] digits = new int[4];
            int remaining = e;
            digits[0] = remaining / 125; remaining %= 125; // eTop   (5^3)
            digits[1] = remaining / 25;  remaining %= 25;  // eRight (5^2)
            digits[2] = remaining / 5;   remaining %= 5;   // eBottom(5^1)
            digits[3] = remaining;                 // eLeft  (5^0)
            map[e] = digits;
        }
        ElectronMap = map;
    }

    /// <summary>
    /// Encodes four electron areas (each 0–4) into a single base-10 integer (0–624).
    /// </summary>
    public static int Encode(int top, int right, int bottom, int left)
    {
        return top * 125 + right * 25 + bottom * 5 + left;
    }

    /// <summary>
    /// Decodes a base-10 encoded electron value into [eTop, eRight, eBottom, eLeft].
    /// Returns null if the value is outside 0–624.
    /// </summary>
    public static int[]? Decode(int encoded)
    {
        return ElectronMap.TryGetValue(encoded, out var digits) ? digits : null;
    }
}

/// <summary>
/// Parses and validates the formal compound notation:
/// <c>C = { atoms, links }</c>
/// where <c>atoms = (X,Y) A E</c> repeated n times,
/// and <c>links = (i, j)</c> repeated m times (1-based indices, canonicalized to i &lt; j).
/// </summary>
public static class CompoundFormalNotation
{
    private record ParsedAtom(int X, int Y, int Nucleus, int EncodedElectrons);

    private static readonly Regex AtomRegex = new(
        @"\(\s*(-?\d+)\s*,\s*(-?\d+)\s*\)\s*(\d+)\s*(\d+)",
        RegexOptions.Compiled);

    private static readonly Regex LinkRegex = new(
        @"\(\s*(\d+)\s*,\s*(\d+)\s*\)",
        RegexOptions.Compiled);

    /// <summary>
    /// Tries to parse a formal compound notation string into a <see cref="Compound"/>.
    /// </summary>
    /// <param name="notation">The notation string, e.g. <c>{ ((0,0) 1 201, (1,0) 1 201), ((1,2)) }</c>.</param>
    /// <returns>A <see cref="FormalNotationParseResult"/> with the compound or validation errors.</returns>
    public static FormalNotationParseResult TryParse(string notation)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(notation))
        {
            return new FormalNotationParseResult { Success = false, Errors = new[] { "Notation is empty." } };
        }

        var trimmed = notation.Trim();

        if (!trimmed.StartsWith("{") || !trimmed.EndsWith("}"))
        {
            return new FormalNotationParseResult
            {
                Success = false,
                Errors = new[] { "Notation must be enclosed in { }." }
            };
        }

        var content = trimmed[1..^1].Trim();

        // Split the content into atoms group and links group at the depth-0 comma.
        int splitIndex = FindDepthZeroComma(content);
        if (splitIndex < 0)
        {
            return new FormalNotationParseResult
            {
                Success = false,
                Errors = new[] { "Could not separate atoms and links groups. Expected format: { (atoms), (links) }." }
            };
        }

        var atomsPart = content[..splitIndex].Trim();
        var linksPart = content[(splitIndex + 1)..].Trim();

        // Atoms group must be wrapped in parentheses: ( a1, a2, ... )
        if (!atomsPart.StartsWith("(") || !atomsPart.EndsWith(")"))
        {
            return new FormalNotationParseResult
            {
                Success = false,
                Errors = new[] { "Atoms group must be wrapped in parentheses." }
            };
        }

        // Links group must be wrapped in parentheses: ( (i,j), (k,l), ... )
        if (!linksPart.StartsWith("(") || !linksPart.EndsWith(")"))
        {
            return new FormalNotationParseResult
            {
                Success = false,
                Errors = new[] { "Links group must be wrapped in parentheses." }
            };
        }

        // Parse atoms (strip the outer parentheses of the atoms group)
        var atomStrings = SplitTopLevel(atomsPart[1..^1]);
        var atoms = new List<ParsedAtom>();
        for (int i = 0; i < atomStrings.Count; i++)
        {
            var atomStr = atomStrings[i].Trim();
            var match = AtomRegex.Match(atomStr);
            if (!match.Success)
            {
                errors.Add($"Atom {i + 1} is invalid: '{atomStr}'. Expected (X,Y) A E where E is base-10 encoded electrons.");
                continue;
            }

            int x = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            int y = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            int nucleus = int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
            int encodedElectrons = int.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture);

            var digits = ElectronEncoding.Decode(encodedElectrons);
            if (digits is null)
            {
                errors.Add($"Atom {i + 1}: encoded electron value {encodedElectrons} is out of range (0–624).");
                continue;
            }

            atoms.Add(new ParsedAtom(x, y, nucleus, encodedElectrons));
        }

        if (errors.Count > 0)
        {
            return new FormalNotationParseResult { Success = false, Errors = errors };
        }

        // Parse links (strip the outer parentheses of the links group)
        var linksInner = linksPart[1..^1].Trim();
        var linkStrings = string.IsNullOrWhiteSpace(linksInner)
            ? new List<string>()
            : SplitTopLevel(linksInner);
        var links = new List<(int I, int J)>();
        var seenPairs = new HashSet<(int, int)>();

        for (int i = 0; i < linkStrings.Count; i++)
        {
            var linkStr = linkStrings[i].Trim();
            var match = LinkRegex.Match(linkStr);
            if (!match.Success)
            {
                errors.Add($"Link {i + 1} is invalid: '{linkStr}'. Expected (i,j) with 1-based atom indices.");
                continue;
            }

            int a = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            int b = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);

            if (a < 1 || a > atoms.Count)
            {
                errors.Add($"Link {i + 1}: atom index {a} is out of range (1–{atoms.Count}).");
                continue;
            }
            if (b < 1 || b > atoms.Count)
            {
                errors.Add($"Link {i + 1}: atom index {b} is out of range (1–{atoms.Count}).");
                continue;
            }
            if (a == b)
            {
                errors.Add($"Link {i + 1}: an atom cannot link to itself ({a},{a}).");
                continue;
            }

            var pair = a < b ? (a, b) : (b, a);
            if (!seenPairs.Add(pair))
            {
                errors.Add($"Link {i + 1}: duplicate link ({a},{b}) — each atom pair may appear only once.");
                continue;
            }

            links.Add(pair);
        }

        if (errors.Count > 0)
        {
            return new FormalNotationParseResult { Success = false, Errors = errors };
        }

        // Validate compound rules
        ValidateCompound(atoms, links, errors);
        if (errors.Count > 0)
        {
            return new FormalNotationParseResult { Success = false, Errors = errors };
        }

        // Build the Compound
        var compound = new Compound("*");
        foreach (var a in atoms)
        {
            var digits = ElectronEncoding.Decode(a.EncodedElectrons)!;
            var atom = new Atom(digits[0], digits[1], digits[2], digits[3], a.Nucleus);
            compound.Atoms.Add(new PositionedAtom(atom, a.X, a.Y));
        }

        foreach (var (i, j) in links)
        {
            var posI = compound.Atoms[i - 1];
            var posJ = compound.Atoms[j - 1];

            // Bond strength = electron count on the connected side (both sides match per validation)
            int strength = GetLinkedSideElectronCount(posI.Atom, posJ.Atom, posI.X, posI.Y, posJ.X, posJ.Y);
            compound.Bonds.Add(new CompoundBond((posI.X, posI.Y), (posJ.X, posJ.Y), strength));
        }

        compound.Normalize();

        return new FormalNotationParseResult { Success = true, Compound = compound };
    }

    /// <summary>
    /// Serializes a <see cref="Compound"/> to the formal notation string.
    /// The top-left atom (highest Y, then lowest X) is the (0,0) origin and is
    /// written first; atoms are ordered top-left first and links use the
    /// substituted 1-based indices of that order.
    /// </summary>
    /// <param name="compound">The compound to serialize.</param>
    /// <returns>The formal notation string.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the compound has fewer than 2 atoms.</exception>
    public static string ToNotation(Compound compound)
    {
        if (compound is null)
            throw new ArgumentNullException(nameof(compound));
        if (compound.Atoms.Count < 2)
            throw new InvalidOperationException("A compound must have at least 2 atoms to be serialized.");

        // The top-left atom (highest Y, then lowest X) defines the (0,0) origin.
        var origin = compound.Atoms
            .OrderByDescending(a => a.Y)
            .ThenBy(a => a.X)
            .First();

        var normalized = compound.Atoms
            .Select(a => new
            {
                X = a.X - origin.X,
                Y = a.Y - origin.Y,
                Atom = a.Atom
            })
            .OrderByDescending(a => a.Y)
            .ThenBy(a => a.X)
            .Select((a, idx) => new
            {
                Index = idx + 1, // 1-based after top-left ordering
                a.X,
                a.Y,
                a.Atom
            })
            .ToList();

        var positionToIndex = normalized.ToDictionary(
            n => (n.X, n.Y),
            n => n.Index
        );

        // Build atoms string: (X,Y) A E where E is base-10 encoded electrons
        var atomStrings = normalized.Select(n =>
        {
            int encoded = ElectronEncoding.Encode(n.Atom.Top, n.Atom.Right, n.Atom.Bottom, n.Atom.Left);
            return $"({n.X},{n.Y}) {n.Atom.NucleusNumber} {encoded}";
        });

        // Build links string using the substituted indices.
        var linkStrings = new List<string>();
        foreach (var bond in compound.Bonds)
        {
            var fromNorm = (bond.From.X - origin.X, bond.From.Y - origin.Y);
            var toNorm = (bond.To.X - origin.X, bond.To.Y - origin.Y);

            if (!positionToIndex.TryGetValue(fromNorm, out int i) ||
                !positionToIndex.TryGetValue(toNorm, out int j))
            {
                throw new InvalidOperationException($"Bond connects position {bond.From} or {bond.To} that is not an atom in the compound.");
            }

            if (i > j) (i, j) = (j, i);
            linkStrings.Add($"({i},{j})");
        }

        var atomsText = string.Join(", ", atomStrings);
        var linksText = string.Join(", ", linkStrings);

        return $"{{ ({atomsText}), ({linksText}) }}";
    }

    /// <summary>
    /// Validates all compound rules for the parsed atoms and links.
    /// </summary>
    private static void ValidateCompound(List<ParsedAtom> atoms, List<(int I, int J)> links, List<string> errors)
    {
        int n = atoms.Count;

        // Rule 1: n >= 2
        if (n < 2)
        {
            errors.Add($"A compound must have at least 2 atoms (found {n}).");
        }

        // Rule 2: nucleus in [1, 99]
        foreach (var a in atoms)
        {
            if (a.Nucleus < 1 || a.Nucleus > 99)
            {
                errors.Add($"Atom at ({a.X},{a.Y}) has nucleus number {a.Nucleus} — must be between 1 and 99.");
            }
        }

        // Rule 4: unique positions
        var positions = new HashSet<(int, int)>();
        foreach (var a in atoms)
        {
            if (!positions.Add((a.X, a.Y)))
            {
                errors.Add($"Duplicate position ({a.X},{a.Y}) — no two atoms may share a cell.");
            }
        }

        // Rule 5: minimum links m >= n-1 (connected)
        if (links.Count < n - 1)
        {
            errors.Add($"Compound needs at least {n - 1} link(s) to connect {n} atom(s), found {links.Count}.");
        }

        // Rule 6+7: each link connects orthogonally adjacent atoms, and linked sides have matching e >= 1
        foreach (var (i, j) in links)
        {
            var a = atoms[i - 1];
            var b = atoms[j - 1];

            var digitsA = ElectronEncoding.Decode(a.EncodedElectrons)!;
            var digitsB = ElectronEncoding.Decode(b.EncodedElectrons)!;

            int dx = b.X - a.X;
            int dy = b.Y - a.Y;
            int distance = Math.Abs(dx) + Math.Abs(dy);

            if (distance != 1)
            {
                errors.Add($"Link ({i},{j}): atoms at ({a.X},{a.Y}) and ({b.X},{b.Y}) are not orthogonally adjacent.");
                continue;
            }

            // Derive linked sides from relative position (Y increases upward)
            string sideA, sideB;
            int electronsA, electronsB;

            if (dx == 1) // b is right of a
            {
                sideA = "Right"; sideB = "Left";
                electronsA = digitsA[1]; electronsB = digitsB[3];
            }
            else if (dx == -1) // b is left of a
            {
                sideA = "Left"; sideB = "Right";
                electronsA = digitsA[3]; electronsB = digitsB[1];
            }
            else if (dy == 1) // b is above a (Y up)
            {
                sideA = "Top"; sideB = "Bottom";
                electronsA = digitsA[0]; electronsB = digitsB[2];
            }
            else // dy == -1, b is below a
            {
                sideA = "Bottom"; sideB = "Top";
                electronsA = digitsA[2]; electronsB = digitsB[0];
            }

            if (electronsA == 0)
            {
                errors.Add($"Link ({i},{j}): atom {i} side {sideA} has 0 electrons — cannot link.");
            }
            if (electronsB == 0)
            {
                errors.Add($"Link ({i},{j}): atom {j} side {sideB} has 0 electrons — cannot link.");
            }
            if (electronsA != electronsB)
            {
                errors.Add($"Link ({i},{j}): electron counts differ (atom {i} {sideA}={electronsA}, atom {j} {sideB}={electronsB}) — both sides must have the same electron count.");
            }
        }
    }

    /// <summary>
    /// Returns the electron count on the side used by a bond between two positioned atoms.
    /// Both sides must have the same count (validated during parsing).
    /// </summary>
    private static int GetLinkedSideElectronCount(Atom a, Atom b, int x1, int y1, int x2, int y2)
    {
        int dx = x2 - x1;
        int dy = y2 - y1;

        return (dx, dy) switch
        {
            (1, 0) => a.Right,   // b is right of a
            (-1, 0) => a.Left,   // b is left of a
            (0, 1) => a.Top,     // b is above a (Y up)
            (0, -1) => a.Bottom, // b is below a
            _ => 0
        };
    }

    /// <summary>
    /// Splits a string by commas that are at parenthesis depth 0.
    /// </summary>
    private static List<string> SplitTopLevel(string input)
    {
        var parts = new List<string>();
        int depth = 0;
        int start = 0;

        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (c == '(') depth++;
            else if (c == ')') depth--;
            else if (c == ',' && depth == 0)
            {
                parts.Add(input[start..i]);
                start = i + 1;
            }
        }

        parts.Add(input[start..]);
        return parts;
    }

    /// <summary>
    /// Finds the index of the first comma at parenthesis depth 0.
    /// Returns -1 if none found.
    /// </summary>
    private static int FindDepthZeroComma(string input)
    {
        int depth = 0;
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (c == '(') depth++;
            else if (c == ')') depth--;
            else if (c == ',' && depth == 0)
            {
                return i;
            }
        }
        return -1;
    }
}

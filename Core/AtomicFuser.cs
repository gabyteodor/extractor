// File: AtomicFuser.cs
// Purpose: FZ (Atomic Fuser) component that fuses 2 atoms into 1 compound.
// Random valid fusion direction following linking rules.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents the result of an Atomic Fuser operation.
/// </summary>
public class FzResult
{
    /// <summary>
    /// Whether the fusion was successful.
    /// </summary>
    public bool Success { get; }

    /// <summary>
    /// The first input atom.
    /// </summary>
    public Atom Atom1 { get; }

    /// <summary>
    /// The second input atom.
    /// </summary>
    public Atom Atom2 { get; }

    /// <summary>
    /// The resulting compound from the fusion.
    /// </summary>
    public Compound ResultCompound { get; }

    /// <summary>
    /// The link direction used for the fusion.
    /// </summary>
    public LinkDirection LinkDirection { get; }

    /// <summary>
    /// Creates a new FZ result.
    /// </summary>
    /// <param name "success">Whether fusion was successful.</param>
    /// <param atom1">The first input atom.</param>
    /// <param atom2">The second input atom.</param>
    /// <param resultCompound">The resulting compound.</param>
    /// <param linkDirection">The link direction used.</param>
    public FzResult(bool success, Atom atom1, Atom atom2, Compound resultCompound, LinkDirection linkDirection)
    {
        Success = success;
        Atom1 = atom1;
        Atom2 = atom2;
        ResultCompound = resultCompound;
        LinkDirection = linkDirection;
    }

    public override string ToString()
    {
        return Success ? $"FZ: {Atom1.NucleusNumber}+{Atom2.NucleusNumber} → {LinkDirection} ({ResultCompound.Notation})" : "FZ: Failed";
    }
}

/// <summary>
/// Atomic Fuser component that fuses 2 atoms into 1 compound.
/// Follows linking rules: opposite-side pairing (top↔bottom, left↔right).
/// </summary>
public class AtomicFuser : Component
{
    /// <summary>
    /// Creates a new AtomicFuser component.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The rotation in degrees.</param>
    public AtomicFuser((int X, int Y) position, int rotation = 0)
        : base("FZ", 20, position, rotation,
            inputs: (1, 1, 1, 1), // Needs 1 electron per side from each atom
            outputs: (0, 0, 0, 0), // No outputs (consumed)
            maxConnectors: 4)
    {
        TypeId = "FZ";
        Tier = 20;
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Attempts to fuse two atoms into a compound.
    /// Uses opposite-side pairing rules (top↔bottom, left↔right).
    /// </summary>
    /// <param name "atom1">The first input atom.</param>
    /// <param atom2">The second input atom.</param>
    /// <returns>FzResult if successful, null if fusion cannot occur.</returns>
    public FzResult FuseAtoms(Atom atom1, Atom atom2)
    {
        // Validate: both atoms must have nucleus numbers and be compatible
        if (atom1 == null || atom2 == null)
        {
            return new FzResult(false, atom1, atom2, null, LinkDirection.Horizontal);
        }

        // Atoms must have the same nucleus number to fuse
        if (atom1.NucleusNumber != atom2.NucleusNumber)
        {
            return new FzResult(false, atom1, atom2, null, LinkDirection.Horizontal);
        }

        int x = atom1.NucleusNumber;

        // Validate: 2X < 100 per spec
        if (2 * x >= 100)
        {
            return new FzResult(false, atom1, atom2, null, LinkDirection.Horizontal);
        }

        // Find linkable sides for each atom
        // A side is linkable if it has fewer than 4 electrons (can accept a link)
        var linkableSides = new[] { "Top", "Right", "Bottom", "Left" };

        var atom1LooseSides = linkableSides.Where(s => atom1.CanLink(s)).ToList();
        var atom2LooseSides = linkableSides.Where(s => atom2.CanLink(s)).ToList();

        if (atom1LooseSides.Count == 0 || atom2LooseSides.Count == 0)
        {
            return new FzResult(false, atom1, atom2, null, LinkDirection.Horizontal);
        }

        // Find opposite-side pairings
        // top↔bottom, left↔right
        var validPairings = new List<(string side1, string side2, LinkDirection direction)>();

        foreach (var side1 in atom1LooseSides)
        {
            string opposite2 = oppositeSide(side1);
            if (atom2LooseSides.Contains(opposite2))
            {
                LinkDirection direction = GetDirectionFromSide(side1);
                validPairings.Add((side1, opposite2, direction));
            }
        }

        if (validPairings.Count == 0)
        {
            return new FzResult(false, atom1, atom2, null, LinkDirection.Horizontal);
        }

        // Pick a random valid pairing
        var random = new Random();
        int index = random.Next(validPairings.Count);
        var selected = validPairings[index];

        // Create the compound notation based on the link direction
        string notation = CompoundNotationParser.ToNotation(selected.direction);

        // Store the actual atoms and their bond so the result can be rendered.
        var firstPosition = (X: 0, Y: 0);
        var secondPosition = selected.side1 switch
        {
            "Top" => (X: 0, Y: -1),
            "Right" => (X: 1, Y: 0),
            "Bottom" => (X: 0, Y: 1),
            "Left" => (X: -1, Y: 0),
            _ => (X: 1, Y: 0)
        };

        var compound = new Compound(notation);
        compound.Atoms.Add(new PositionedAtom(atom1, firstPosition.X, firstPosition.Y));
        compound.Atoms.Add(new PositionedAtom(atom2, secondPosition.X, secondPosition.Y));
        compound.Bonds.Add(new CompoundBond(firstPosition, secondPosition));

        // Create the result
        var result = new FzResult(
            true,
            atom1,
            atom2,
            compound,
            selected.direction
        );

        return result;
    }

    /// <summary>
    /// Returns the opposite side for a given side.
    /// top↔bottom, left↔right
    /// </summary>
    /// <param name "side">The side to find the opposite for.</param>
    /// <returns>The opposite side direction.</returns>
    private static string oppositeSide(string side)
    {
        return side switch
        {
            "Top" => "Bottom",
            "Bottom" => "Top",
            "Left" => "Right",
            "Right" => "Left",
            _ => "Left"
        };
    }

    /// <summary>
    /// Gets the LinkDirection from a side string.
    /// </summary>
    /// <param name "side">The side direction.</param>
    /// <returns>The LinkDirection.</returns>
    private static LinkDirection GetDirectionFromSide(string side)
    {
        return side switch
        {
            "Top" or "Bottom" => LinkDirection.Vertical,
            "Left" or "Right" => LinkDirection.Horizontal,
            _ => LinkDirection.Horizontal
        };
    }

    /// <summary>
    /// Updates the component state (called per game tick).
    /// </summary>
    /// <param name="elapsedSeconds">Time elapsed since last update.</param>
    public void Update(double elapsedSeconds)
    {
        // FZ doesn't have continuous production - it's a one-time operation
        State = ComponentState.Idle;
    }

    public override string ToString()
    {
        return $"AtomFuser(Tier={Tier}, State={State})";
    }
}
// File: CompoundFuser.cs
// Purpose: Placeable CF (Compound Fuser) component that fuses 2 compounds into 1.
// Spec: Section 4.6 - Compound Fuser (CF)
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents a fusion result from the Compound Fuser.
/// </summary>
public class CfFusionResult
{
    /// <summary>
    /// Whether the fusion was successful.
    /// </summary>
    public bool Success { get; }

    /// <summary>
    /// The first compound involved in the fusion.
    /// </summary>
    public Compound? CompoundA { get; }

    /// <summary>
    /// The second compound involved in the fusion.
    /// </summary>
    public Compound? CompoundB { get; }

    /// <summary>
    /// The fused compound, or null when the fusion failed.
    /// </summary>
    public Compound? ResultCompound { get; }

    /// <summary>
    /// The link direction that was used for the fusion.
    /// </summary>
    public LinkDirection LinkDirection { get; }

    /// <summary>
    /// The translation applied to the second compound.
    /// </summary>
    public (int X, int Y) Placement { get; }

    /// <summary>
    /// The strength of the newly formed bond (matched electron count).
    /// </summary>
    public int BondStrength { get; }

    /// <summary>
    /// Creates a new CF fusion result.
    /// </summary>
    public CfFusionResult(bool success, Compound? compoundA, Compound? compoundB, Compound? resultCompound,
        LinkDirection linkDirection, (int X, int Y) placement, int bondStrength)
    {
        Success = success;
        CompoundA = compoundA;
        CompoundB = compoundB;
        ResultCompound = resultCompound;
        LinkDirection = linkDirection;
        Placement = placement;
        BondStrength = bondStrength;
    }

    public override string ToString()
    {
        return Success
            ? $"CF Fusion: {CompoundA?.Notation} + {CompoundB?.Notation} → {LinkDirection} at {Placement}"
            : "CF Fusion: Failed";
    }
}

/// <summary>
/// Placeable Compound Fuser component. Collects compounds, fuses the two oldest ones
/// when at least one atom pair has matching opposite sides, and discards both when no
/// valid placement exists. Fusion only translates the second compound (no rotation or
/// mirroring) and rejects placements where atoms overlap.
/// </summary>
public class CompoundFuser : Component
{
    private const int OutputCapacity = 16;

    private static readonly string[] Sides = { "Top", "Right", "Bottom", "Left" };

    private readonly Queue<Compound> _inputQueue = new();
    private readonly Queue<Compound> _outputQueue = new();

    /// <summary>
    /// Gets the last compound produced by this component.
    /// </summary>
    public Compound? LastFused { get; private set; }

    public int PendingCount => _inputQueue.Count;
    public int InputCount => _inputQueue.Count;
    public int OutputCount => _outputQueue.Count;
    public bool IsIdle => _outputQueue.Count < OutputCapacity;

    public CompoundFuser((int X, int Y) position, int rotation = 0)
        : base("CF", 20, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 3)
    {
        TypeId = "CF";
        Tier = 20;
        State = ComponentState.Idle;
    }

    public void EnqueueInput(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        _inputQueue.Enqueue(matter);
        ProcessAvailable();
    }

    public bool TryTakeOutput(out Compound? matter)
    {
        if (_outputQueue.Count == 0)
        {
            matter = null;
            return false;
        }
        matter = _outputQueue.Dequeue();
        ProcessAvailable();
        return true;
    }

    public void Update(double elapsedSeconds)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0) return;
        ProcessAvailable();
    }

    /// <summary>
    /// Fuses two compounds using the 6-step algorithm from the spec:
    /// find linkable atoms, match opposite sides with equal electron counts,
    /// translate the second compound, reject overlaps, and pick a random
    /// valid combination. Only the initiating atom pair forms a bond.
    /// </summary>
    /// <param name="compoundA">The first compound.</param>
    /// <param name="compoundB">The second compound.</param>
    /// <returns>The fusion result; <see cref="CfFusionResult.Success"/> is false when no valid fusion exists.</returns>
    public CfFusionResult Fuse(Compound? compoundA, Compound? compoundB)
    {
        if (compoundA is null || compoundB is null
            || compoundA.Atoms.Count == 0 || compoundB.Atoms.Count == 0)
        {
            return new CfFusionResult(false, compoundA, compoundB, null, LinkDirection.Horizontal, (0, 0), 0);
        }

        var candidates = new List<FusionCandidate>();

        for (var indexA = 0; indexA < compoundA.Atoms.Count; indexA++)
        {
            var atomA = compoundA.Atoms[indexA];
            foreach (var side in Sides)
            {
                var electronsA = Electrons(atomA.Atom, side);
                if (electronsA < 1 || HasBondOnSide(compoundA, atomA, side)) continue;

                var opposite = Opposite(side);
                for (var indexB = 0; indexB < compoundB.Atoms.Count; indexB++)
                {
                    var atomB = compoundB.Atoms[indexB];
                    if (Electrons(atomB.Atom, opposite) != electronsA
                        || HasBondOnSide(compoundB, atomB, opposite)) continue;

                    var offset = Offset(side);
                    var translation = (X: atomA.X + offset.X - atomB.X, Y: atomA.Y + offset.Y - atomB.Y);
                    if (HasAtomOverlap(compoundA, compoundB, translation)) continue;

                    candidates.Add(new FusionCandidate(indexA, indexB, side, electronsA, translation));
                }
            }
        }

        if (candidates.Count == 0)
        {
            return new CfFusionResult(false, compoundA, compoundB, null, LinkDirection.Horizontal, (0, 0), 0);
        }

        var selected = candidates[Random.Shared.Next(candidates.Count)];
        var direction = selected.Side is "Top" or "Bottom" ? LinkDirection.Vertical : LinkDirection.Horizontal;
        var result = Merge(compoundA, compoundB, selected, direction);
        return new CfFusionResult(true, compoundA, compoundB, result, direction, selected.Translation, selected.Strength);
    }

    private sealed record FusionCandidate(int IndexA, int IndexB, string Side, int Strength, (int X, int Y) Translation);

    private static int Electrons(Atom atom, string side) => side switch
    {
        "Top" => atom.Top,
        "Right" => atom.Right,
        "Bottom" => atom.Bottom,
        "Left" => atom.Left,
        _ => 0
    };

    private static string Opposite(string side) => side switch
    {
        "Top" => "Bottom",
        "Bottom" => "Top",
        "Left" => "Right",
        "Right" => "Left",
        _ => "Left"
    };

    private static (int X, int Y) Offset(string side) => side switch
    {
        "Top" => (0, 1),    // neighbour above
        "Bottom" => (0, -1),// neighbour below
        "Left" => (-1, 0),  // neighbour to the left
        _ => (1, 0)        // Right: neighbour to the right
    };

    private static string SideFromTo((int X, int Y) from, (int X, int Y) to)
    {
        if (to.X == from.X + 1 && to.Y == from.Y) return "Right";
        if (to.X == from.X - 1 && to.Y == from.Y) return "Left";
        if (to.X == from.X && to.Y == from.Y + 1) return "Top";
        if (to.X == from.X && to.Y == from.Y - 1) return "Bottom";
        return string.Empty;
    }

    private static bool HasBondOnSide(Compound compound, PositionedAtom atom, string side)
    {
        foreach (var bond in compound.Bonds)
        {
            if (bond.From == (atom.X, atom.Y) && SideFromTo(bond.From, bond.To) == side) return true;
            if (bond.To == (atom.X, atom.Y) && SideFromTo(bond.To, bond.From) == side) return true;
        }
        return false;
    }

    private static bool HasAtomOverlap(Compound compoundA, Compound compoundB, (int X, int Y) translation)
    {
        var occupied = new HashSet<(int X, int Y)>(compoundA.Atoms.Select(atom => (atom.X, atom.Y)));
        return compoundB.Atoms.Any(atom => occupied.Contains((atom.X + translation.X, atom.Y + translation.Y)));
    }

    /// <summary>
    /// Merges both compounds at the chosen translation and adds the initiating bond.
    /// All positions are normalized so the minimum coordinates are zero.
    /// </summary>
    private static Compound Merge(Compound compoundA, Compound compoundB, FusionCandidate candidate, LinkDirection direction)
    {
        var combined = new List<(Atom Atom, int X, int Y)>();
        foreach (var atom in compoundA.Atoms) combined.Add((atom.Atom, atom.X, atom.Y));
        foreach (var atom in compoundB.Atoms)
            combined.Add((atom.Atom, atom.X + candidate.Translation.X, atom.Y + candidate.Translation.Y));

        var minX = combined.Min(entry => entry.X);
        var minY = combined.Min(entry => entry.Y);

        var compound = new Compound(CompoundNotationParser.ToNotation(direction));
        foreach (var (atom, x, y) in combined)
            compound.Atoms.Add(new PositionedAtom(atom, x - minX, y - minY));

        foreach (var bond in compoundA.Bonds)
            compound.Bonds.Add(new CompoundBond(
                (bond.From.X - minX, bond.From.Y - minY),
                (bond.To.X - minX, bond.To.Y - minY),
                bond.Strength));

        foreach (var bond in compoundB.Bonds)
            compound.Bonds.Add(new CompoundBond(
                (bond.From.X + candidate.Translation.X - minX, bond.From.Y + candidate.Translation.Y - minY),
                (bond.To.X + candidate.Translation.X - minX, bond.To.Y + candidate.Translation.Y - minY),
                bond.Strength));

        var atomA = compoundA.Atoms[candidate.IndexA];
        var atomB = compoundB.Atoms[candidate.IndexB];
        compound.Bonds.Add(new CompoundBond(
            (atomA.X - minX, atomA.Y - minY),
            (atomB.X + candidate.Translation.X - minX, atomB.Y + candidate.Translation.Y - minY),
            candidate.Strength));

        return compound;
    }

    private void ProcessAvailable()
    {
        while (_outputQueue.Count < OutputCapacity && _inputQueue.Count >= 2)
        {
            var first = _inputQueue.Dequeue();
            var second = _inputQueue.Dequeue();

            var result = Fuse(first, second);
            if (!result.Success || result.ResultCompound is null)
            {
                // No valid fusion: both compounds are discarded.
                continue;
            }

            _outputQueue.Enqueue(result.ResultCompound);
            LastFused = result.ResultCompound;
        }

        State = _outputQueue.Count >= OutputCapacity ? ComponentState.WaitingOutput
            : _inputQueue.Count > 0 ? ComponentState.WaitingInput
            : ComponentState.Idle;
    }

    public override string ToString() =>
        $"CompoundFuser(Position=({Position.X},{Position.Y}), Input={InputCount}, Output={OutputCount}, Last={LastFused})";
}

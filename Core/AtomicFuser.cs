// File: AtomicFuser.cs
// Purpose: Placeable FZ (Atomic Fuser) component that fuses 2 atoms into 1 compound.
// Spec: Section 4.5 - Atomic Fuser (FZ)
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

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
    public Atom? Atom1 { get; }

    /// <summary>
    /// The second input atom.
    /// </summary>
    public Atom? Atom2 { get; }

    /// <summary>
    /// The resulting compound from the fusion, or null when it failed.
    /// </summary>
    public Compound? ResultCompound { get; }

    /// <summary>
    /// The link direction used for the fusion.
    /// </summary>
    public LinkDirection LinkDirection { get; }

    /// <summary>
    /// Creates a new FZ result.
    /// </summary>
    /// <param name="success">Whether fusion was successful.</param>
    /// <param name="atom1">The first input atom.</param>
    /// <param name="atom2">The second input atom.</param>
    /// <param name="resultCompound">The resulting compound.</param>
    /// <param name="linkDirection">The link direction used.</param>
    public FzResult(bool success, Atom? atom1, Atom? atom2, Compound? resultCompound, LinkDirection linkDirection)
    {
        Success = success;
        Atom1 = atom1;
        Atom2 = atom2;
        ResultCompound = resultCompound;
        LinkDirection = linkDirection;
    }

    public override string ToString()
    {
        return Success
            ? $"FZ: {Atom1?.NucleusNumber}+{Atom2?.NucleusNumber} → {LinkDirection} ({ResultCompound?.Notation})"
            : "FZ: Failed";
    }
}

/// <summary>
/// Placeable Atomic Fuser component. Collects atoms, fuses the two oldest ones
/// into one compound when they have at least one opposite-side pairing with
/// matching electron counts (top↔bottom, left↔right), and discards both atoms
/// when no pairing exists. The bond strength equals the matched electron count.
/// </summary>
public class AtomicFuser : Component
{
    private const int OutputCapacity = 16;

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

    public AtomicFuser((int X, int Y) position, int rotation = 0)
        : base("FZ", 20, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 3)
    {
        TypeId = "FZ";
        Tier = 20;
        State = ComponentState.Idle;
    }

    public void EnqueueInput(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        _inputQueue.Enqueue(matter);
        ProcessAvailable();
    }

    public void EnqueueInput(Atom atom)
    {
        ArgumentNullException.ThrowIfNull(atom);
        EnqueueInput(new Compound(atom));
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
    /// Attempts to fuse two atoms into a compound. A side can link when it has at
    /// least one electron and the opposite side of the other atom has the same
    /// count. When several pairings are possible, one is chosen at random.
    /// </summary>
    /// <param name="atom1">The first input atom.</param>
    /// <param name="atom2">The second input atom.</param>
    /// <returns>The fusion result; <see cref="FzResult.Success"/> is false when no pairing exists.</returns>
    public FzResult FuseAtoms(Atom? atom1, Atom? atom2)
    {
        if (atom1 is null || atom2 is null)
        {
            return new FzResult(false, atom1, atom2, null, LinkDirection.Horizontal);
        }

        var pairings = new List<(string Side, int Strength, LinkDirection Direction)>();
        AddPairing(pairings, "Top", atom1.Top, atom2.Bottom);
        AddPairing(pairings, "Right", atom1.Right, atom2.Left);
        AddPairing(pairings, "Bottom", atom1.Bottom, atom2.Top);
        AddPairing(pairings, "Left", atom1.Left, atom2.Right);

        if (pairings.Count == 0)
        {
            return new FzResult(false, atom1, atom2, null, LinkDirection.Horizontal);
        }

        var selected = pairings[Random.Shared.Next(pairings.Count)];
        var compound = BuildCompound(atom1, atom2, selected.Side, selected.Strength);
        return new FzResult(true, atom1, atom2, compound, selected.Direction);
    }

    private static void AddPairing(List<(string Side, int Strength, LinkDirection Direction)> pairings,
        string side, int first, int second)
    {
        if (first < 1 || first != second) return;

        var direction = side is "Top" or "Bottom" ? LinkDirection.Vertical : LinkDirection.Horizontal;
        pairings.Add((side, first, direction));
    }

    /// <summary>
    /// Builds the two-atom compound for a fusion. The second atom is positioned on
    /// the opposite side of the first, and both atoms keep their electron counts.
    /// </summary>
    private static Compound BuildCompound(Atom first, Atom second, string firstSide, int strength)
    {
        var (dx, dy) = firstSide switch
        {
            "Top" => (0, 1),     // second atom above the first
            "Bottom" => (0, -1), // second atom below the first
            "Left" => (-1, 0),   // second atom left of the first
            _ => (1, 0)         // second atom right of the first
        };

        var firstPosition = (X: 0, Y: 0);
        var secondPosition = (X: dx, Y: dy);
        var minX = Math.Min(firstPosition.X, secondPosition.X);
        var minY = Math.Min(firstPosition.Y, secondPosition.Y);
        firstPosition = (firstPosition.X - minX, firstPosition.Y - minY);
        secondPosition = (secondPosition.X - minX, secondPosition.Y - minY);

        var direction = firstSide is "Top" or "Bottom" ? LinkDirection.Vertical : LinkDirection.Horizontal;
        var compound = new Compound(CompoundNotationParser.ToNotation(direction));
        compound.Atoms.Add(new PositionedAtom(first, firstPosition.X, firstPosition.Y));
        compound.Atoms.Add(new PositionedAtom(second, secondPosition.X, secondPosition.Y));
        compound.Bonds.Add(new CompoundBond(firstPosition, secondPosition, strength));
        compound.Normalize();
        return compound;
    }

    private void ProcessAvailable()
    {
        while (_outputQueue.Count < OutputCapacity && _inputQueue.Count >= 2)
        {
            var first = _inputQueue.Dequeue();
            var second = _inputQueue.Dequeue();
            var atom1 = first.Atoms.Count > 0 ? first.Atoms[0].Atom : null;
            var atom2 = second.Atoms.Count > 0 ? second.Atoms[0].Atom : null;
            if (atom1 is null || atom2 is null) continue;

            var result = FuseAtoms(atom1, atom2);
            if (!result.Success || result.ResultCompound is null)
            {
                // No matching opposite sides: both atoms are discarded.
                continue;
            }

            _outputQueue.Enqueue(result.ResultCompound);
            LastFused = result.ResultCompound;
            MarkProcessed(result.ResultCompound, Component.ProducedCompoundAction);
        }

        State = _outputQueue.Count >= OutputCapacity ? ComponentState.WaitingOutput
            : _inputQueue.Count > 0 ? ComponentState.WaitingInput
            : ComponentState.Idle;
    }

    public override string ToString() =>
        $"AtomicFuser(Position=({Position.X},{Position.Y}), Input={InputCount}, Output={OutputCount}, Last={LastFused})";
}

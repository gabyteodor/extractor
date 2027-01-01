// File: CompoundEnhancer.cs
// Purpose: Placeable CH (Compound Enhancer) component that joins an atom with a
// compound on a random possible link.
// Spec: Section 4.4 - Enhancer Components
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Placeable Compound Enhancer. Accepts atoms and compounds (2 inputs, 1 output).
/// Each operation tries to join one atom to the waiting compound on a random
/// possible link; when no link is possible the atom is dropped and the compound
/// keeps waiting for another atom. Takes 1 second per operation.
/// </summary>
public class CompoundEnhancer : Component
{
    /// <summary>
    /// Processing time in seconds for one link attempt.
    /// </summary>
    public const double BaseProcessingTimeSeconds = 1.0;

    /// <summary>
    /// Maximum number of atoms or compounds buffered per input queue before backpressure applies.
    /// </summary>
    public const int InputCapacity = 16;

    private static readonly string[] Sides = { "Top", "Right", "Bottom", "Left" };

    private readonly Queue<Atom> _atomQueue = new();
    private readonly Queue<Compound> _compoundQueue = new();
    private readonly Queue<Compound> _outputQueue = new();

    private Compound? _waitingCompound;
    private Compound? _currentCompound;
    private Atom? _currentAtom;
    private bool _processing;
    private double _remainingSeconds;

    /// <summary>
    /// Gets the effective processing time for one link attempt.
    /// </summary>
    public double ProcessingTimeSeconds => BaseProcessingTimeSeconds;

    /// <summary>
    /// Gets the last compound successfully joined by this component.
    /// </summary>
    public Compound? LastEnhanced { get; private set; }

    /// <summary>
    /// Gets the compound currently waiting for a linkable atom, if any.
    /// </summary>
    public Compound? WaitingCompound => _waitingCompound;

    /// <summary>
    /// Gets the compound currently held by this component: the one being
    /// processed, the one waiting for a new atom, or the next queued compound.
    /// </summary>
    public Compound? CurrentCompound =>
        _currentCompound ?? _waitingCompound ?? (_compoundQueue.Count > 0 ? _compoundQueue.Peek() : null);

    /// <summary>
    /// Gets the number of atoms waiting or being processed (queued plus in flight).
    /// </summary>
    public int PendingAtoms => _atomQueue.Count + (_currentAtom is null ? 0 : 1);

    /// <summary>
    /// Gets the number of compounds queued, waiting or being processed.
    /// </summary>
    public int PendingCompounds =>
        _compoundQueue.Count + (_waitingCompound is null ? 0 : 1) + (_currentCompound is null ? 0 : 1);

    /// <summary>
    /// Gets the total number of input items waiting or being processed.
    /// </summary>
    public int PendingCount => PendingAtoms + PendingCompounds;

    /// <summary>
    /// Alias for <see cref="PendingCount"/>.
    /// </summary>
    public int InputCount => PendingCount;

    /// <summary>
    /// Gets the number of joined compounds waiting on the output.
    /// </summary>
    public int OutputCount => _outputQueue.Count;

    /// <summary>
    /// Gets whether the component is currently processing a link attempt.
    /// </summary>
    public bool IsProcessing => _processing;

    /// <summary>
    /// Gets whether the atom input queue has room for another atom.
    /// </summary>
    public bool HasAtomRoom => _atomQueue.Count < InputCapacity;

    /// <summary>
    /// Gets whether the compound input queue has room for another compound.
    /// </summary>
    public bool HasCompoundRoom => _compoundQueue.Count < InputCapacity;

    /// <summary>
    /// Gets whether either input queue has room for another item.
    /// </summary>
    public bool HasInputRoom => HasAtomRoom || HasCompoundRoom;

    /// <summary>
    /// Gets whether the component has nothing waiting and is not processing.
    /// </summary>
    public bool IsIdle => !_processing && PendingCount == 0;

    /// <summary>
    /// Creates a Compound Enhancer at a grid position.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public CompoundEnhancer((int X, int Y) position, int rotation = 0)
        : base("CH", 1, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 3)
    {
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Enqueues an atom or compound for processing. Single-atom matter is treated
    /// as an atom; matter with two or more atoms is treated as a compound.
    /// </summary>
    /// <param name="matter">The incoming atom or compound.</param>
    public void EnqueueInput(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        if (matter.Atoms.Count == 1)
        {
            var atom = matter.Atoms[0].Atom;
            _atomQueue.Enqueue(new Atom(atom.Top, atom.Right, atom.Bottom, atom.Left, atom.NucleusNumber));
        }
        else if (matter.Atoms.Count >= 2)
        {
            _compoundQueue.Enqueue(Clone(matter));
        }
        UpdateState();
    }

    /// <summary>
    /// Overload accepting a raw atom.
    /// </summary>
    /// <param name="atom">The incoming atom.</param>
    public void EnqueueInput(Atom atom)
    {
        ArgumentNullException.ThrowIfNull(atom);
        EnqueueInput(new Compound(atom));
    }

    /// <summary>
    /// Attempts to dequeue a joined compound.
    /// </summary>
    /// <param name="matter">The dequeued compound, or null when empty.</param>
    /// <returns>true when a compound was dequeued.</returns>
    public bool TryTakeOutput(out Compound? matter)
    {
        if (_outputQueue.Count == 0)
        {
            matter = null;
            return false;
        }
        matter = _outputQueue.Dequeue();
        UpdateState();
        return true;
    }

    /// <summary>
    /// Advances processing by the supplied elapsed time.
    /// </summary>
    /// <param name="elapsedSeconds">Elapsed time in seconds.</param>
    public void Update(double elapsedSeconds)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0) return;

        var remaining = elapsedSeconds;
        while (remaining > 1e-9)
        {
            if (!_processing && !TryStartOperation()) break;

            var step = Math.Min(_remainingSeconds, remaining);
            _remainingSeconds -= step;
            remaining -= step;

            if (_remainingSeconds <= 1e-9)
            {
                CompleteOperation();
            }
        }

        UpdateState();
    }

    private bool TryStartOperation()
    {
        if (_waitingCompound is null)
        {
            if (_compoundQueue.Count == 0) return false;
            _waitingCompound = _compoundQueue.Dequeue();
        }

        if (_atomQueue.Count == 0) return false;

        _currentCompound = _waitingCompound;
        _waitingCompound = null;
        _currentAtom = _atomQueue.Dequeue();
        _processing = true;
        _remainingSeconds = ProcessingTimeSeconds;
        State = ComponentState.Processing;
        return true;
    }

    private void CompleteOperation()
    {
        var compound = _currentCompound!;
        var atom = _currentAtom!;

        if (TryLink(compound, atom, out var result) && result is not null)
        {
            _outputQueue.Enqueue(result);
            LastEnhanced = result;
            MarkProcessed(result, Component.ProducedCompoundAction);
        }
        else
        {
            // Link not possible: the atom is dropped and the compound waits for a new atom.
            MarkProcessed(compound);
            _waitingCompound = compound;
        }

        _currentCompound = null;
        _currentAtom = null;
        _processing = false;
    }

    private void UpdateState()
    {
        if (_processing)
            State = ComponentState.Processing;
        else if (PendingCount > 0)
            State = ComponentState.WaitingInput;
        else
            State = ComponentState.Idle;
    }

    /// <summary>
    /// Finds every way the atom can link to the compound: a compound atom has an
    /// open side (1-4 electrons, not already used by a bond), the adjacent grid
    /// cell is empty, and the atom's opposite side has the same electron count.
    /// The resulting <see cref="PossibleLink"/> points from the compound atom
    /// to the empty adjacent cell where the atom would be placed.
    /// </summary>
    /// <param name="compound">The compound to attach to.</param>
    /// <param name="atom">The atom to attach.</param>
    /// <returns>The possible links; empty when the atom cannot link to the compound.</returns>
    public static IReadOnlyList<PossibleLink> FindPossibleLinks(Compound compound, Atom atom)
    {
        ArgumentNullException.ThrowIfNull(compound);
        ArgumentNullException.ThrowIfNull(atom);

        var occupied = new HashSet<(int X, int Y)>();
        foreach (var positioned in compound.Atoms)
        {
            occupied.Add((positioned.X, positioned.Y));
        }

        var links = new List<PossibleLink>();
        foreach (var positioned in compound.Atoms)
        {
            var position = (X: positioned.X, Y: positioned.Y);
            foreach (var side in Sides)
            {
                var electrons = Electrons(positioned.Atom, side);
                if (electrons is < 1 or > 4) continue;
                if (HasBondOnSide(compound, position, side)) continue;

                var offset = Offset(side);
                var target = (X: position.X + offset.X, Y: position.Y + offset.Y);
                if (occupied.Contains(target)) continue;

                if (Electrons(atom, Opposite(side)) != electrons) continue;

                links.Add(new PossibleLink(position, target, electrons));
            }
        }

        return links;
    }

    /// <summary>
    /// Joins the atom to the compound on one possible link chosen uniformly at
    /// random, or returns null when no link is possible. The input compound is not modified.
    /// </summary>
    /// <param name="compound">The compound to attach to.</param>
    /// <param name="atom">The atom to attach.</param>
    /// <returns>The joined compound, or null when no link is possible.</returns>
    public static Compound? Enhance(Compound compound, Atom atom) =>
        TryLink(compound, atom, out var result) ? result : null;

    /// <summary>
    /// Attempts to join the atom to the compound on one possible link chosen
    /// uniformly at random. The input compound is not modified.
    /// </summary>
    /// <param name="compound">The compound to attach to.</param>
    /// <param name="atom">The atom to attach.</param>
    /// <param name="result">The joined compound, or null when no link is possible.</param>
    /// <returns>true when a link was created.</returns>
    public static bool TryLink(Compound compound, Atom atom, out Compound? result)
    {
        ArgumentNullException.ThrowIfNull(compound);
        ArgumentNullException.ThrowIfNull(atom);

        var links = FindPossibleLinks(compound, atom);
        if (links.Count == 0)
        {
            result = null;
            return false;
        }

        result = Link(compound, atom, links[Random.Shared.Next(links.Count)]);
        return true;
    }

    /// <summary>
    /// Joins the atom to the compound using the chosen possible link and returns
    /// a new normalized compound. The input compound is not modified.
    /// </summary>
    /// <param name="compound">The compound to attach to.</param>
    /// <param name="atom">The atom to attach.</param>
    /// <param name="link">The chosen possible link.</param>
    /// <returns>The joined compound.</returns>
    public static Compound Link(Compound compound, Atom atom, PossibleLink link)
    {
        ArgumentNullException.ThrowIfNull(compound);
        ArgumentNullException.ThrowIfNull(atom);
        ArgumentNullException.ThrowIfNull(link);

        var result = Clone(compound);
        result.Atoms.Add(new PositionedAtom(
            new Atom(atom.Top, atom.Right, atom.Bottom, atom.Left, atom.NucleusNumber),
            link.To.X, link.To.Y));
        result.Bonds.Add(new CompoundBond(link.From, link.To, link.Strength));
        result.Normalize();
        return result;
    }

    private static Compound Clone(Compound compound)
    {
        var copy = new Compound(compound.Notation);
        foreach (var positioned in compound.Atoms)
        {
            var atom = positioned.Atom;
            copy.Atoms.Add(new PositionedAtom(
                new Atom(atom.Top, atom.Right, atom.Bottom, atom.Left, atom.NucleusNumber),
                positioned.X, positioned.Y));
        }
        foreach (var bond in compound.Bonds)
        {
            copy.Bonds.Add(new CompoundBond(bond.From, bond.To, bond.Strength));
        }
        return copy;
    }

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
        "Top" => (0, 1),
        "Bottom" => (0, -1),
        "Left" => (-1, 0),
        _ => (1, 0)
    };

    private static int Electrons(Atom atom, string side) => side switch
    {
        "Top" => atom.Top,
        "Right" => atom.Right,
        "Bottom" => atom.Bottom,
        "Left" => atom.Left,
        _ => 0
    };

    private static bool HasBondOnSide(Compound compound, (int X, int Y) position, string side)
    {
        var offset = Offset(side);
        var neighbor = (X: position.X + offset.X, Y: position.Y + offset.Y);
        foreach (var bond in compound.Bonds)
        {
            if ((bond.From == position && bond.To == neighbor)
                || (bond.To == position && bond.From == neighbor)) return true;
        }
        return false;
    }

    public override string ToString() =>
        $"CompoundEnhancer(Position=({Position.X},{Position.Y}), Pending={PendingCount}, Output={OutputCount})";
}

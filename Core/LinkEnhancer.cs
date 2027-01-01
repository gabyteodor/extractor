// File: LinkEnhancer.cs
// Purpose: Placeable LE (Link Enhancer) component that creates one possible link inside a compound.
// Spec: Section 4.4 - Enhancer Components
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// One link that can still be created between two adjacent atoms of a compound:
/// both facing sides have the same electron count (1-4) and are not used by a bond.
/// </summary>
/// <param name="From">Grid position of the first atom.</param>
/// <param name="To">Grid position of the adjacent second atom.</param>
/// <param name="Strength">Bond strength: the matched electron count on each side.</param>
public sealed record PossibleLink((int X, int Y) From, (int X, int Y) To, int Strength);

/// <summary>
/// Placeable Link Enhancer. Accepts one compound, and after the processing time
/// creates one possible link chosen uniformly at random between adjacent atoms.
/// Compounds without a possible link pass through unchanged.
/// </summary>
public class LinkEnhancer : Component
{
    /// <summary>
    /// Base processing time in seconds for one compound (shared with compound filters).
    /// </summary>
    public const double BaseProcessingTimeSeconds = CompoundFilterComponent.BaseProcessingTimeSeconds;

    /// <summary>
    /// Maximum tech reduction level (0..300, each level reduces time by 0.03s).
    /// </summary>
    public const int MaximumTimeReductionLevel = FilterTimeReduction.MaximumLevel;

    private readonly Queue<Compound> _inputQueue = new();
    private readonly Queue<Compound> _outputQueue = new();
    private Compound? _current;
    private double _remainingSeconds;
    private bool _currentFullCircle;

    /// <summary>
    /// Gets or sets the tech reduction level applied to the processing time.
    /// </summary>
    public int TimeReductionLevel { get; set; }

    /// <summary>
    /// Gets the effective processing time for one compound.
    /// </summary>
    public double ProcessingTimeSeconds =>
        FilterTimeReduction.Apply(BaseProcessingTimeSeconds, TimeReductionLevel);

    /// <summary>
    /// Gets the number of compounds waiting to be processed (queued plus in flight).
    /// </summary>
    public int PendingCount => _inputQueue.Count + (_current is null ? 0 : 1);

    /// <summary>
    /// Gets the number of enhanced compounds waiting on the output.
    /// </summary>
    public int OutputCount => _outputQueue.Count;

    /// <summary>
    /// Gets whether the component can accept another compound.
    /// </summary>
    public bool IsIdle => PendingCount == 0;

    /// <summary>
    /// Gets the last compound produced by this component.
    /// </summary>
    public Compound? LastEnhanced { get; private set; }

    /// <summary>
    /// Creates a Link Enhancer at a grid position.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public LinkEnhancer((int X, int Y) position, int rotation = 0)
        : base("LE", 1, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 2)
    {
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Enqueues a compound for processing.
    /// </summary>
    /// <param name="matter">The compound to enqueue.</param>
    public void EnqueueInput(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        _inputQueue.Enqueue(matter);
        if (State == ComponentState.Idle) State = ComponentState.WaitingInput;
    }

    /// <summary>
    /// Attempts to dequeue an enhanced compound.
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
        return true;
    }

    /// <summary>
    /// Advances processing by the supplied elapsed time. Full Circle is snapshotted
    /// when an item starts so activation/expiry mid-operation affects the next item.
    /// </summary>
    /// <param name="elapsedSeconds">Elapsed time in seconds.</param>
    /// <param name="effects">Active power-up snapshot for this tick.</param>
    public void Update(double elapsedSeconds, PowerUpEffects? effects = null)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0) return;

        var remaining = elapsedSeconds;
        while (remaining > 1e-9)
        {
            if (_current is null)
            {
                if (_inputQueue.Count == 0)
                {
                    State = ComponentState.Idle;
                    return;
                }
                _current = _inputQueue.Dequeue();
                _remainingSeconds = ProcessingTimeSeconds;
                _currentFullCircle = effects?.IsFullCircleActive(Position) == true;
                State = ComponentState.Processing;
            }

            var step = Math.Min(_remainingSeconds, remaining);
            _remainingSeconds -= step;
            remaining -= step;

            if (_remainingSeconds <= 1e-9)
            {
                var result = _currentFullCircle ? EnhanceAll(_current) : Enhance(_current);
                _outputQueue.Enqueue(result);
                LastEnhanced = result;
                MarkProcessed(result, result.Bonds.Count > _current.Bonds.Count
                    ? Component.ProducedCompoundAction
                    : "Processed");
                _current = null;
                _currentFullCircle = false;
                State = _inputQueue.Count > 0 ? ComponentState.Processing : ComponentState.Idle;
            }
        }
    }

    /// <summary>
    /// Finds every link that can still be created inside a compound: two atoms are
    /// orthogonally adjacent, are not already bonded, and their facing sides have the
    /// same electron count (1-4). Each adjacency can yield at most one link.
    /// </summary>
    /// <param name="compound">The compound to inspect.</param>
    /// <returns>The possible links; empty when the compound cannot link further.</returns>
    public static IReadOnlyList<PossibleLink> FindPossibleLinks(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);

        var links = new List<PossibleLink>();
        for (var i = 0; i < compound.Atoms.Count; i++)
        {
            var first = compound.Atoms[i];
            for (var j = i + 1; j < compound.Atoms.Count; j++)
            {
                var second = compound.Atoms[j];
                var (firstSide, secondSide) = FacingSides(first, second);
                if (firstSide is null || secondSide is null) continue;
                if (HasBondBetween(compound, first, second)) continue;

                var electrons = Electrons(first.Atom, firstSide);
                if (electrons < 1 || electrons != Electrons(second.Atom, secondSide)) continue;

                links.Add(new PossibleLink((first.X, first.Y), (second.X, second.Y), electrons));
            }
        }

        return links;
    }

    /// <summary>
    /// Creates one possible link chosen uniformly at random and returns a new compound.
    /// The input compound is not modified. When no link is possible, an unchanged copy
    /// is returned.
    /// </summary>
    /// <param name="compound">The compound to enhance.</param>
    /// <returns>The enhanced (or unchanged) compound.</returns>
    public static Compound Enhance(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);

        var result = Clone(compound);
        var links = FindPossibleLinks(compound);
        if (links.Count == 0) return result;

        var link = links[Random.Shared.Next(links.Count)];
        result.Bonds.Add(new CompoundBond(link.From, link.To, link.Strength));
        return result;
    }

    /// <summary>
    /// Creates every possible link at once and returns a new compound. When no
    /// link is possible, an unchanged copy (pass-through) is returned.
    /// </summary>
    /// <param name="compound">The compound to enhance.</param>
    /// <returns>The enhanced (or unchanged) compound.</returns>
    public static Compound EnhanceAll(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);

        var result = Clone(compound);
        var links = FindPossibleLinks(compound);
        foreach (var link in links)
            result.Bonds.Add(new CompoundBond(link.From, link.To, link.Strength));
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

    private static (string? FirstSide, string? SecondSide) FacingSides(PositionedAtom first, PositionedAtom second)
    {
        var deltaX = second.X - first.X;
        var deltaY = second.Y - first.Y;
        return (deltaX, deltaY) switch
        {
            (1, 0) => ("Right", "Left"),
            (-1, 0) => ("Left", "Right"),
            (0, 1) => ("Top", "Bottom"),
            (0, -1) => ("Bottom", "Top"),
            _ => (null, null)
        };
    }

    private static int Electrons(Atom atom, string side) => side switch
    {
        "Top" => atom.Top,
        "Right" => atom.Right,
        "Bottom" => atom.Bottom,
        "Left" => atom.Left,
        _ => 0
    };

    private static bool HasBondBetween(Compound compound, PositionedAtom first, PositionedAtom second)
    {
        var firstPosition = (first.X, first.Y);
        var secondPosition = (second.X, second.Y);
        foreach (var bond in compound.Bonds)
        {
            if ((bond.From == firstPosition && bond.To == secondPosition)
                || (bond.From == secondPosition && bond.To == firstPosition)) return true;
        }
        return false;
    }

    public override string ToString() =>
        $"LinkEnhancer(Position=({Position.X},{Position.Y}), Pending={PendingCount}, Output={OutputCount})";
}

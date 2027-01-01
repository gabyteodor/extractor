// File: CompoundEnricher.cs
// Purpose: Placeable CE (Compound Enricher) component that adds electrons to a
// random 0-electron side of a compound, with a chance to break it instead.
// Spec: Section 4.4 - Enhancer Components
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Placeable Compound Enricher. Accepts one compound, and after the processing
/// time either adds electrons to a random 0-electron atom side or destroys the
/// compound. Compounds with no 0-electron side pass through unchanged.
/// </summary>
public class CompoundEnricher : Component
{
    /// <summary>
    /// Base processing time in seconds for one compound (shared with compound filters).
    /// </summary>
    public const double BaseProcessingTimeSeconds = CompoundFilterComponent.BaseProcessingTimeSeconds;

    /// <summary>
    /// Maximum tech reduction level (0..300, each level reduces time by 0.03s).
    /// </summary>
    public const int MaximumTimeReductionLevel = FilterTimeReduction.MaximumLevel;

    /// <summary>
    /// The success chance without tech upgrades, in percent.
    /// </summary>
    public const int BaseSuccessPercent = 50;

    /// <summary>
    /// The maximum success chance, in percent, reached at <see cref="MaximumSuccessChanceLevel"/>.
    /// </summary>
    public const int MaximumSuccessPercent = 95;

    /// <summary>
    /// The number of tech levels needed to reach the maximum success chance.
    /// </summary>
    public const int MaximumSuccessChanceLevel = MaximumSuccessPercent - BaseSuccessPercent;

    private readonly Queue<Compound> _inputQueue = new();
    private readonly Queue<Compound> _outputQueue = new();
    private Compound? _current;
    private double _remainingSeconds;
    private bool _currentWeAreRich;
    private bool _currentStabilizerField;

    /// <summary>
    /// Gets or sets the tech reduction level applied to the processing time.
    /// </summary>
    public int TimeReductionLevel { get; set; }

    /// <summary>
    /// Gets or sets the tech level improving the success chance.
    /// </summary>
    public int SuccessChanceLevel { get; set; }

    /// <summary>
    /// Gets the current success chance in percent (50% base, +1% per tech level, max 95%).
    /// </summary>
    public int SuccessChancePercent =>
        Math.Min(MaximumSuccessPercent, BaseSuccessPercent + Math.Max(0, SuccessChanceLevel));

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
    /// Gets the number of enriched compounds waiting on the output.
    /// </summary>
    public int OutputCount => _outputQueue.Count;

    /// <summary>
    /// Gets whether the component can accept another compound.
    /// </summary>
    public bool IsIdle => PendingCount == 0;

    /// <summary>
    /// Gets the last compound successfully enriched by this component.
    /// </summary>
    public Compound? LastEnriched { get; private set; }

    /// <summary>
    /// Gets the last compound destroyed by a failed operation.
    /// </summary>
    public Compound? LastBroken { get; private set; }

    /// <summary>
    /// Creates a Compound Enricher at a grid position.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public CompoundEnricher((int X, int Y) position, int rotation = 0)
        : base("CE", 1, position, rotation,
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
    /// Attempts to dequeue a processed compound.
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
    /// Advances processing by the supplied elapsed time. Targeted power-up effects
    /// are snapshotted when an item starts processing.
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
                _currentWeAreRich = effects?.IsWeAreRichActive(Position) == true;
                _currentStabilizerField = effects?.IsStabilizerFieldActive(Position) == true;
                State = ComponentState.Processing;
            }

            var step = Math.Min(_remainingSeconds, remaining);
            _remainingSeconds -= step;
            remaining -= step;

            if (_remainingSeconds <= 1e-9)
            {
                Complete();
                State = _inputQueue.Count > 0 ? ComponentState.Processing : ComponentState.Idle;
            }
        }
    }

    private void Complete()
    {
        var compound = _current!;
        var zeroSides = FindZeroSides(compound);

        if (zeroSides.Count == 0)
        {
            // Nothing to enrich: pass the compound through unchanged.
            var passed = Clone(compound);
            _outputQueue.Enqueue(passed);
            MarkProcessed(passed);
        }
        else if (_currentWeAreRich)
        {
            var result = EnrichAllZeroSides(compound);
            _outputQueue.Enqueue(result);
            LastEnriched = result;
            MarkProcessed(result, Component.ProducedCompoundAction);
        }
        else if (Random.Shared.Next(100) < SuccessChancePercent)
        {
            var result = Enrich(compound, Random.Shared.Next(zeroSides.Count), Random.Shared.Next(1, 5), succeeds: true);
            if (result is not null)
            {
                _outputQueue.Enqueue(result);
                LastEnriched = result;
                MarkProcessed(result, Component.ProducedCompoundAction);
            }
        }
        else if (_currentStabilizerField)
        {
            // Stabilizer Field turns break outcomes into an unchanged pass-through.
            var passed = Clone(compound);
            _outputQueue.Enqueue(passed);
            MarkProcessed(passed);
        }
        else
        {
            // Broken: the compound is destroyed and nothing is output.
            LastBroken = compound;
            MarkProcessed(compound);
        }

        _current = null;
        _currentWeAreRich = false;
        _currentStabilizerField = false;
    }

    /// <summary>
    /// Finds every atom side with 0 electrons, in atom order (Top, Right, Bottom, Left).
    /// </summary>
    /// <param name="compound">The compound to inspect.</param>
    /// <returns>The 0-electron sides as (atom index, side name); empty when none exist.</returns>
    public static IReadOnlyList<(int AtomIndex, string Side)> FindZeroSides(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);

        var zeroSides = new List<(int AtomIndex, string Side)>();
        for (var index = 0; index < compound.Atoms.Count; index++)
        {
            var atom = compound.Atoms[index].Atom;
            if (atom.Top == 0) zeroSides.Add((index, "Top"));
            if (atom.Right == 0) zeroSides.Add((index, "Right"));
            if (atom.Bottom == 0) zeroSides.Add((index, "Bottom"));
            if (atom.Left == 0) zeroSides.Add((index, "Left"));
        }

        return zeroSides;
    }

    /// <summary>
    /// Applies one enrichment outcome: on success, adds electrons to the chosen
    /// 0-electron side of a copy; on failure the compound is destroyed (null).
    /// When the compound has no 0-electron side, an unchanged copy is returned.
    /// </summary>
    /// <param name="compound">The compound to enrich.</param>
    /// <param name="zeroSideIndex">Index into <see cref="FindZeroSides"/>; wrapped into range.</param>
    /// <param name="electronsToAdd">Electrons added to the chosen side (clamped to 1–4).</param>
    /// <param name="succeeds">Whether the operation succeeds.</param>
    /// <returns>The resulting compound, or null when the compound is destroyed.</returns>
    public static Compound? Enrich(Compound compound, int zeroSideIndex, int electronsToAdd, bool succeeds)
    {
        ArgumentNullException.ThrowIfNull(compound);
        if (!succeeds) return null;

        var zeroSides = FindZeroSides(compound);
        if (zeroSides.Count == 0) return Clone(compound);

        var index = ((zeroSideIndex % zeroSides.Count) + zeroSides.Count) % zeroSides.Count;
        var target = zeroSides[index];
        var electrons = Math.Clamp(electronsToAdd, 1, 4);

        var result = Clone(compound);
        var atom = result.Atoms[target.AtomIndex].Atom;
        switch (target.Side)
        {
            case "Top": atom.Top = Math.Min(4, atom.Top + electrons); break;
            case "Right": atom.Right = Math.Min(4, atom.Right + electrons); break;
            case "Bottom": atom.Bottom = Math.Min(4, atom.Bottom + electrons); break;
            case "Left": atom.Left = Math.Min(4, atom.Left + electrons); break;
        }

        return result;
    }

    private static Compound EnrichAllZeroSides(Compound compound)
    {
        var zeroSides = FindZeroSides(compound);
        var result = Clone(compound);
        foreach (var target in zeroSides)
        {
            var atom = result.Atoms[target.AtomIndex].Atom;
            var electrons = Random.Shared.Next(1, 5);
            switch (target.Side)
            {
                case "Top": atom.Top = electrons; break;
                case "Right": atom.Right = electrons; break;
                case "Bottom": atom.Bottom = electrons; break;
                case "Left": atom.Left = electrons; break;
            }
        }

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

    public override string ToString() =>
        $"CompoundEnricher(Position=({Position.X},{Position.Y}), Success={SuccessChancePercent}%, Pending={PendingCount}, Output={OutputCount})";
}

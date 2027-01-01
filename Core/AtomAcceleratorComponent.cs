// File: AtomAcceleratorComponent.cs
// Purpose: Placeable AA (Atom Accelerator) component with a timed processing delay.
// Takes 2 same-type atoms and produces 1 atom with nucleus X→Q (X ≤ Q ≤ 2X)
// using the exponential probability distribution. Electrons are preserved.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Placeable Atom Accelerator component. Collects two same-type atoms, then
/// processes them over a timed delay, producing a single heavier atom whose
/// nucleus number is drawn from the exponential probability distribution.
/// </summary>
public class AtomAcceleratorComponent : Component
{
    /// <summary>
    /// Base processing time in seconds for one slam.
    /// </summary>
    public const double BaseProcessingTimeSeconds = 10.0;

    /// <summary>
    /// Maximum tech reduction level (1..99, each level reduces time by 0.01s).
    /// </summary>
    public const int MaximumTimeReductionLevel = 99;

    /// <summary>
    /// Gets or sets the tech reduction level applied to the processing time.
    /// </summary>
    public int TimeReductionLevel { get; set; }

    private readonly Queue<Compound> _inputQueue = new();
    private readonly List<Compound> _collected = new();
    private readonly Queue<Compound> _outputQueue = new();

    private Compound? _currentInput1;
    private Compound? _currentInput2;
    private bool _processing;
    private double _remainingSeconds;

    /// <summary>
    /// Gets the number of atoms currently waiting to be processed (queued or collected).
    /// </summary>
    public int PendingCount => _inputQueue.Count + _collected.Count + (_processing ? 2 : 0);

    /// <summary>
    /// Gets the number of input atoms currently held by the accelerator
    /// (queued, collected, or being processed).
    /// </summary>
    public int InputCount => _inputQueue.Count + _collected.Count + (_processing ? 2 : 0);

    /// <summary>
    /// Alias for <see cref="InputCount"/>.
    /// </summary>
    public int InputAtoms => InputCount;

    /// <summary>
    /// Alias for <see cref="OutputCount"/>.
    /// </summary>
    public int OutputBuffer => OutputCount;

    /// <summary>
    /// Alias for <see cref="OutputCount"/>.
    /// </summary>
    public int ResultCount => OutputCount;

    /// <summary>
    /// Gets the number of resulting atoms waiting in the output buffer.
    /// </summary>
    public int OutputCount => _outputQueue.Count;

    /// <summary>
    /// Gets whether the accelerator is currently processing a slam.
    /// </summary>
    public bool IsProcessing => _processing;

    /// <summary>
    /// Gets whether the accelerator is idle and can accept new input.
    /// </summary>
    public bool IsIdle => !_processing;

    /// <summary>
    /// Gets the effective processing time for one slam.
    /// </summary>
    public double ProcessingTimeSeconds =>
        Math.Max(0.01, BaseProcessingTimeSeconds - 0.01 * TimeReductionLevel);

    public AtomAcceleratorComponent((int X, int Y) position, int rotation = 0)
        : base("AA", 15, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 3)
    {
        TypeId = "AA";
        Tier = 15;
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Enqueues an atom for processing. Processing starts once two same-type
    /// atoms have been collected.
    /// </summary>
    public void EnqueueInput(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        _inputQueue.Enqueue(matter);
        TryStartBatch();
        UpdateState();
    }

    /// <summary>
    /// Overload accepting a raw atom, wrapping it in a single-atom compound.
    /// </summary>
    public void EnqueueInput(Atom atom)
    {
        ArgumentNullException.ThrowIfNull(atom);
        EnqueueInput(new Compound(atom));
    }

    private void TryStartBatch()
    {
        if (_processing) return;

        while (_collected.Count < 2 && _inputQueue.Count > 0)
        {
            _collected.Add(_inputQueue.Dequeue());
            if (_collected.Count == 2)
            {
                var atom1 = _collected[0].Atoms.Count > 0 ? _collected[0].Atoms[0].Atom : null;
                var atom2 = _collected[1].Atoms.Count > 0 ? _collected[1].Atoms[0].Atom : null;

                if (atom1 is not null && atom2 is not null
                    && atom1.NucleusNumber == atom2.NucleusNumber
                    && 2 * atom1.NucleusNumber < 100)
                {
                    _currentInput1 = _collected[0];
                    _currentInput2 = _collected[1];
                    _collected.Clear();
                    _processing = true;
                    _remainingSeconds = ProcessingTimeSeconds;
                    State = ComponentState.Processing;
                }
                else
                {
                    // Invalid pair: discard collected inputs and remain idle.
                    _collected.Clear();
                }
                break;
            }
        }
    }

    /// <summary>
    /// Attempts to dequeue a completed resulting atom.
    /// </summary>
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
    public void Update(double elapsedSeconds)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0) return;

        var remaining = elapsedSeconds;
        while (remaining > 1e-9)
        {
            if (!_processing)
            {
                TryStartBatch();
                if (!_processing)
                {
                    UpdateState();
                    return;
                }
            }

            var step = Math.Min(_remainingSeconds, remaining);
            _remainingSeconds -= step;
            remaining -= step;

            if (_remainingSeconds <= 1e-9)
            {
                CompleteSlam();
                TryStartBatch();
            }
        }

        UpdateState();
    }

    private void CompleteSlam()
    {
        var inputAtom = _currentInput1 is not null && _currentInput1.Atoms.Count > 0
            ? _currentInput1.Atoms[0].Atom
            : null;

        if (inputAtom is not null)
        {
            int x = inputAtom.NucleusNumber;
            try
            {
                var outcomes = ProbabilityCalculator.CalculateDistribution(x);
                var selected = SelectOutcome(outcomes);
                int q = selected?.NucleusNumber ?? (2 * x);

                var newAtom = new Atom(
                    inputAtom.Top, inputAtom.Right, inputAtom.Bottom, inputAtom.Left, q);
                var result = new Compound(newAtom);
                _outputQueue.Enqueue(result);
                MarkProcessed(result, Component.ProducedAtomAction);
            }
            catch (ArgumentException)
            {
                // Invalid input: produce nothing.
            }
        }

        _currentInput1 = null;
        _currentInput2 = null;
        _processing = false;
    }

    private static AaOutcome? SelectOutcome(List<AaOutcome> outcomes)
    {
        if (outcomes is null || outcomes.Count == 0) return null;

        double total = outcomes.Sum(o => o.Probability);
        if (total <= 0) return outcomes[0];

        double randomValue = Random.Shared.NextDouble() * total;
        double cumulative = 0.0;
        foreach (var outcome in outcomes)
        {
            cumulative += outcome.Probability;
            if (randomValue <= cumulative)
                return outcome;
        }
        return outcomes[^1];
    }

    private void UpdateState()
    {
        if (_processing)
            State = ComponentState.Processing;
        else if (_inputQueue.Count > 0 || _collected.Count > 0)
            State = ComponentState.WaitingInput;
        else
            State = ComponentState.Idle;
    }

    public override string ToString() =>
        $"AtomAcceleratorComponent(Position=({Position.X},{Position.Y}), Time={ProcessingTimeSeconds:F2}s, Input={InputCount}, Output={OutputCount})";
}
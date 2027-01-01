// File: AtomColliderComponent.cs
// Purpose: Placeable AC (Atom Collider) component with a timed processing delay.
// Takes 2 atoms with the same nucleus number and produces 1 atom whose
// per-side electron counts are the sums of the inputs (capped at 4).
// Spec: Section 4.2 - Production Components
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Placeable Atom Collider component. Collects two atoms with the same nucleus
/// number, then processes them over a timed delay, producing a single atom
/// whose electron areas are the per-side sums of the inputs (capped at 4).
/// </summary>
public class AtomColliderComponent : Component
{
    /// <summary>
    /// Base processing time in seconds for one collision.
    /// </summary>
    public const double BaseProcessingTimeSeconds = 10.0;

    /// <summary>
    /// Maximum tech reduction level (each level reduces time by 0.01s).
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
    /// Gets the number of atoms currently held by the collider
    /// (queued, collected, or being processed).
    /// </summary>
    public int InputCount => _inputQueue.Count + _collected.Count + (_processing ? 2 : 0);

    /// <summary>
    /// Gets the number of atoms waiting in the output buffer.
    /// </summary>
    public int OutputCount => _outputQueue.Count;

    /// <summary>
    /// Gets whether the collider is currently processing a collision.
    /// </summary>
    public bool IsProcessing => _processing;

    /// <summary>
    /// Gets whether the collider is idle and can accept new input.
    /// </summary>
    public bool IsIdle => !_processing;

    /// <summary>
    /// Gets the effective processing time for one collision.
    /// </summary>
    public double ProcessingTimeSeconds =>
        Math.Max(0.01, BaseProcessingTimeSeconds - 0.01 * TimeReductionLevel);

    /// <summary>
    /// Creates a new Atom Collider component.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The rotation in degrees.</param>
    public AtomColliderComponent((int X, int Y) position, int rotation = 0)
        : base("AC", 15, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 3)
    {
        TypeId = "AC";
        Tier = 15;
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Collides two atoms. The nucleus numbers must match; the result keeps that
    /// nucleus and each electron area is the sum of the inputs, capped at 4.
    /// </summary>
    /// <param name="first">The first atom.</param>
    /// <param name="second">The second atom.</param>
    /// <returns>The resulting atom, or null when the nucleus numbers differ.</returns>
    public static Atom? Collide(Atom first, Atom second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        if (first.NucleusNumber != second.NucleusNumber) return null;

        return new Atom(
            Math.Min(4, first.Top + second.Top),
            Math.Min(4, first.Right + second.Right),
            Math.Min(4, first.Bottom + second.Bottom),
            Math.Min(4, first.Left + second.Left),
            first.NucleusNumber);
    }

    /// <summary>
    /// Enqueues matter for processing. Processing starts once two atoms with the
    /// same nucleus number have been collected.
    /// </summary>
    /// <param name="matter">The incoming atom wrapped as a compound.</param>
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
    /// <param name="atom">The incoming atom.</param>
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
            if (_collected.Count < 2) continue;

            var atom1 = _collected[0].Atoms.Count > 0 ? _collected[0].Atoms[0].Atom : null;
            var atom2 = _collected[1].Atoms.Count > 0 ? _collected[1].Atoms[0].Atom : null;

            if (atom1 is not null && atom2 is not null
                && atom1.NucleusNumber == atom2.NucleusNumber)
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
                // Invalid pair (different nuclei): discard collected inputs and remain idle.
                _collected.Clear();
            }

            break;
        }
    }

    /// <summary>
    /// Attempts to dequeue a completed collided atom.
    /// </summary>
    /// <param name="matter">The dequeued atom, or null when empty.</param>
    /// <returns>true when an atom was dequeued.</returns>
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
    /// <param name="elapsedSeconds">Time elapsed since the last update.</param>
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
                CompleteCollision();
                TryStartBatch();
            }
        }

        UpdateState();
    }

    private void CompleteCollision()
    {
        if (_currentInput1 is not null) MarkProcessed(_currentInput1);
        var first = _currentInput1 is not null && _currentInput1.Atoms.Count > 0
            ? _currentInput1.Atoms[0].Atom
            : null;
        var second = _currentInput2 is not null && _currentInput2.Atoms.Count > 0
            ? _currentInput2.Atoms[0].Atom
            : null;

        if (first is not null && second is not null)
        {
            var result = Collide(first, second);
            if (result is not null)
            {
                var output = new Compound(result);
                _outputQueue.Enqueue(output);
                MarkProcessed(output, Component.ProducedAtomAction);
            }
        }

        _currentInput1 = null;
        _currentInput2 = null;
        _processing = false;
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
        $"AtomColliderComponent(Position=({Position.X},{Position.Y}), Time={ProcessingTimeSeconds:F2}s, Input={InputCount}, Output={OutputCount})";
}

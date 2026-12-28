// File: CompoundFilterComponent.cs
// Purpose: Shared runtime behavior for compound filters: queueing, timed evaluation
//          and success/fail routing.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Base class for placeable compound filters. A compound filter accepts one compound,
/// evaluates it after a processing delay, and routes it to the success or fail output.
/// </summary>
public abstract class CompoundFilterComponent : Component
{
    /// <summary>
    /// Base processing time in seconds for one compound.
    /// </summary>
    public const double BaseProcessingTimeSeconds = 10.0;

    /// <summary>
    /// Maximum tech reduction level (0..300, each level reduces time by 0.03s).
    /// </summary>
    public const int MaximumTimeReductionLevel = FilterTimeReduction.MaximumLevel;

    private readonly Queue<Compound> _inputQueue = new();
    private readonly Queue<Compound> _successQueue = new();
    private readonly Queue<Compound> _failQueue = new();
    private Compound? _current;
    private double _remainingSeconds;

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
    /// Gets the number of compounds waiting to be processed.
    /// </summary>
    public int PendingCount => _inputQueue.Count + (_current is null ? 0 : 1);

    /// <summary>
    /// Gets the number of compounds waiting in the success output buffer.
    /// </summary>
    public int SuccessCount => _successQueue.Count;

    /// <summary>
    /// Gets the number of compounds waiting in the fail output buffer.
    /// </summary>
    public int FailCount => _failQueue.Count;

    /// <summary>
    /// Creates a compound filter component at a grid position.
    /// </summary>
    /// <param name="typeId">The component type identifier (CNF, CLF, CCF, CBF, CSF, IF).</param>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    protected CompoundFilterComponent(string typeId, (int X, int Y) position, int rotation)
        : base(typeId, 1, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 3)
    {
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Evaluates the filter condition for one compound.
    /// </summary>
    /// <param name="compound">The compound to evaluate.</param>
    /// <returns>true when the compound belongs on the success branch.</returns>
    public abstract bool Evaluate(Compound compound);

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
    /// Attempts to dequeue a compound routed to the success branch.
    /// </summary>
    /// <param name="matter">The dequeued compound, or null when empty.</param>
    /// <returns>true when a compound was dequeued.</returns>
    public bool TryTakeSuccess(out Compound? matter)
    {
        if (_successQueue.Count == 0)
        {
            matter = null;
            return false;
        }
        matter = _successQueue.Dequeue();
        return true;
    }

    /// <summary>
    /// Attempts to dequeue a compound routed to the fail branch.
    /// </summary>
    /// <param name="matter">The dequeued compound, or null when empty.</param>
    /// <returns>true when a compound was dequeued.</returns>
    public bool TryTakeFail(out Compound? matter)
    {
        if (_failQueue.Count == 0)
        {
            matter = null;
            return false;
        }
        matter = _failQueue.Dequeue();
        return true;
    }

    /// <summary>
    /// Advances processing by the supplied elapsed time. Overclock is snapshotted
    /// when an item starts processing.
    /// </summary>
    /// <param name="elapsedSeconds">Elapsed time in seconds.</param>
    /// <param name="overclock">Whether Overclock is active when the next item starts.</param>
    public void Update(double elapsedSeconds, bool overclock = false)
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
                _remainingSeconds = overclock ? 1.0 : ProcessingTimeSeconds;
                State = ComponentState.Processing;
            }

            var step = Math.Min(_remainingSeconds, remaining);
            _remainingSeconds -= step;
            remaining -= step;

            if (_remainingSeconds <= 1e-9)
            {
                var current = _current;
                if (current is not null) MarkProcessed(current);
                if (current is not null && Evaluate(current))
                    _successQueue.Enqueue(current);
                else if (current is not null)
                    _failQueue.Enqueue(current);
                _current = null;
                State = _inputQueue.Count > 0 ? ComponentState.Processing : ComponentState.Idle;
            }
        }
    }

    /// <summary>
    /// Compares an actual value with a configured condition mode.
    /// Modes: "any" (always true), "exact", "less", "more".
    /// </summary>
    /// <param name="actual">The observed value.</param>
    /// <param name="mode">The condition mode.</param>
    /// <param name="value">The comparison value.</param>
    /// <returns>true when the condition is satisfied.</returns>
    protected static bool Matches(int actual, string mode, int value)
    {
        return mode?.ToLowerInvariant() switch
        {
            "exact" => actual == value,
            "less" => actual < value,
            "more" => actual > value,
            _ => true
        };
    }
}

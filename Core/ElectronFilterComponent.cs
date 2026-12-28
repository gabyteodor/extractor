// File: ElectronFilterComponent.cs
// Purpose: Placeable EF (Electron Filter) component with per-side electron conditions
//          and a timed processing delay.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Placeable Electron Filter component. Routes an atom to success when all configured
/// per-side electron conditions are satisfied, otherwise to fail. Evaluation is gated
/// by a processing delay that can be reduced through tech upgrades.
/// </summary>
public class ElectronFilterComponent : Component
{
    /// <summary>
    /// Base processing time in seconds for one atom.
    /// </summary>
    public const double BaseProcessingTimeSeconds = 10.0;

    /// <summary>
    /// Maximum tech reduction level (0..300, each level reduces time by 0.03s).
    /// </summary>
    public const int MaximumTimeReductionLevel = FilterTimeReduction.MaximumLevel;

    /// <summary>
    /// Gets or sets the tech reduction level applied to the processing time.
    /// </summary>
    public int TimeReductionLevel { get; set; }

    private readonly Queue<Compound> _inputQueue = new();
    private readonly Queue<Compound> _successQueue = new();
    private readonly Queue<Compound> _failQueue = new();
    private Compound? _current;
    private double _remainingSeconds;

    /// <summary>
    /// Gets the number of atoms waiting to be processed.
    /// </summary>
    public int PendingCount => _inputQueue.Count + (_current is null ? 0 : 1);

    /// <summary>
    /// Gets the number of atoms waiting in the success output buffer.
    /// </summary>
    public int SuccessCount => _successQueue.Count;

    /// <summary>
    /// Gets the number of atoms waiting in the fail output buffer.
    /// </summary>
    public int FailCount => _failQueue.Count;

    /// <summary>
    /// Enqueues an atom for processing.
    /// </summary>
    public void EnqueueInput(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        _inputQueue.Enqueue(matter);
        if (State == ComponentState.Idle) State = ComponentState.WaitingInput;
    }

    /// <summary>
    /// Attempts to dequeue a successfully routed atom.
    /// </summary>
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
    /// Attempts to dequeue a failed atom.
    /// </summary>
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
    /// Advances processing by the supplied elapsed time. <paramref name="overclock"/>
    /// is snapshotted when an item starts processing so Overclock only affects
    /// operations started while it is active.
    /// </summary>
    /// <param name="elapsedSeconds">Elapsed processing time in seconds.</param>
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
                if (current is not null && current.Atoms.Count > 0 && Evaluate(current.Atoms[0].Atom))
                    _successQueue.Enqueue(current);
                else if (current is not null)
                    _failQueue.Enqueue(current);
                _current = null;
                State = _inputQueue.Count > 0 ? ComponentState.Processing : ComponentState.Idle;
            }
        }
    }

    /// <summary>
    /// Gets the effective processing time for one atom.
    /// </summary>
    public double ProcessingTimeSeconds =>
        FilterTimeReduction.Apply(BaseProcessingTimeSeconds, TimeReductionLevel);

    /// <summary>
    /// Per-side condition modes: "any", "exact", "less", "more".
    /// </summary>
    public string TopMode { get; set; } = "any";
    public string RightMode { get; set; } = "any";
    public string BottomMode { get; set; } = "any";
    public string LeftMode { get; set; } = "any";

    /// <summary>
    /// Per-side condition values (0..4), used by exact/less/more modes.
    /// </summary>
    public int TopValue { get; set; }
    public int RightValue { get; set; }
    public int BottomValue { get; set; }
    public int LeftValue { get; set; }

    /// <summary>
    /// Creates a new Electron Filter component.
    /// </summary>
    public ElectronFilterComponent((int X, int Y) position, int rotation = 0)
        : base("EF", 1, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 3)
    {
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Evaluates whether the supplied atom satisfies all configured side conditions.
    /// Conditions are combined with AND; sides set to "any" are always satisfied.
    /// </summary>
    public bool Evaluate(Atom atom)
    {
        ArgumentNullException.ThrowIfNull(atom);

        return EvaluateSide(atom.Top, TopMode, TopValue)
            && EvaluateSide(atom.Right, RightMode, RightValue)
            && EvaluateSide(atom.Bottom, BottomMode, BottomValue)
            && EvaluateSide(atom.Left, LeftMode, LeftValue);
    }

    private static bool EvaluateSide(int electronCount, string mode, int value)
    {
        return mode?.ToLowerInvariant() switch
        {
            "exact" => electronCount == value,
            "less" => electronCount < value,
            "more" => electronCount > value,
            _ => true // "any" or unknown defaults to satisfied
        };
    }

    public override string ToString() =>
        $"ElectronFilterComponent(Position=({Position.X},{Position.Y}), Time={ProcessingTimeSeconds:F2}s)";
}
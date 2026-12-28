// File: NucleusFilterComponent.cs
// Purpose: Placeable NF (Nucleus Filter) component with a nucleus-number condition
//          and a timed processing delay.
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Placeable Nucleus Filter component. Routes an atom to success when its nucleus number
/// satisfies the configured condition, otherwise to fail. Evaluation is gated by a
/// processing delay that can be reduced through tech upgrades.
/// </summary>
public class NucleusFilterComponent : Component
{
    public const double BaseProcessingTimeSeconds = 10.0;
    public const int MaximumTimeReductionLevel = FilterTimeReduction.MaximumLevel;

    public int TimeReductionLevel { get; set; }

    public double ProcessingTimeSeconds =>
        FilterTimeReduction.Apply(BaseProcessingTimeSeconds, TimeReductionLevel);

    /// <summary>
    /// Condition mode: "any", "exact", "less", "more".
    /// </summary>
    public string Mode { get; set; } = "any";

    /// <summary>
    /// Condition value (1..99), used by exact/less/more modes.
    /// </summary>
    public int Value { get; set; } = 1;

    private readonly System.Collections.Generic.Queue<Compound> _inputQueue = new();
    private readonly System.Collections.Generic.Queue<Compound> _successQueue = new();
    private readonly System.Collections.Generic.Queue<Compound> _failQueue = new();
    private Compound? _current;
    private double _remainingSeconds;

    public int PendingCount => _inputQueue.Count + (_current is null ? 0 : 1);
    public int SuccessCount => _successQueue.Count;
    public int FailCount => _failQueue.Count;

    public NucleusFilterComponent((int X, int Y) position, int rotation = 0)
        : base("NF", 1, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 3)
    {
        State = ComponentState.Idle;
    }

    public bool Evaluate(Atom atom)
    {
        ArgumentNullException.ThrowIfNull(atom);
        return Mode?.ToLowerInvariant() switch
        {
            "exact" => atom.NucleusNumber == Value,
            "less" => atom.NucleusNumber < Value,
            "more" => atom.NucleusNumber > Value,
            _ => true
        };
    }

    public void EnqueueInput(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        _inputQueue.Enqueue(matter);
        if (State == ComponentState.Idle) State = ComponentState.WaitingInput;
    }

    public bool TryTakeSuccess(out Compound? matter)
    {
        if (_successQueue.Count == 0) { matter = null; return false; }
        matter = _successQueue.Dequeue();
        return true;
    }

    public bool TryTakeFail(out Compound? matter)
    {
        if (_failQueue.Count == 0) { matter = null; return false; }
        matter = _failQueue.Dequeue();
        return true;
    }

    /// <summary>
    /// Advances processing by the supplied elapsed time. Overclock is snapshotted
    /// when an item starts processing.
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

    public override string ToString() =>
        $"NucleusFilterComponent(Position=({Position.X},{Position.Y}), Time={ProcessingTimeSeconds:F2}s)";
}
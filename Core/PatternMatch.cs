// File: PatternMatch.cs
// Purpose: Win condition component (Pattern Match).
// Compares an incoming compound with the server win compound and routes it to
// fail (no match), success (subcompound) or win (identical compound).
// Spec: Section 4.10 - Pattern Match (Win Condition)
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Pattern Match component that evaluates win conditions. It accepts one compound,
/// scans it over time, compares it with the win compound and queues it on the
/// matching output. Output connectors use fixed roles: fail, success, win.
/// </summary>
public class PatternMatch : Component
{
    /// <summary>Base scan time in seconds for one compound.</summary>
    public const double BaseProcessingTimeSeconds = 20.0;

    /// <summary>Scan time in seconds while the Pattern Insight power-up applies.</summary>
    public const double AcceleratedProcessingTimeSeconds = 5.0;

    private readonly Queue<Compound> _inputQueue = new();
    private readonly Queue<Compound> _failQueue = new();
    private readonly Queue<Compound> _successQueue = new();
    private readonly Queue<Compound> _winQueue = new();
    private Compound? _current;
    private double _remainingSeconds;

    /// <summary>
    /// Gets the number of compounds queued on the fail output.
    /// </summary>
    public int FailCount => _failQueue.Count;

    /// <summary>
    /// Gets the number of compounds queued on the success output.
    /// </summary>
    public int SuccessCount => _successQueue.Count;

    /// <summary>
    /// Gets the number of compounds queued on the win output.
    /// </summary>
    public int WinCount => _winQueue.Count;

    /// <summary>
    /// Gets the number of compounds waiting to be scanned (including the one currently scanning).
    /// </summary>
    public int PendingCount => _inputQueue.Count + (_current is null ? 0 : 1);

    /// <summary>Whether a compound is currently being scanned.</summary>
    public bool IsProcessing => _current is not null;

    /// <summary>Remaining scan seconds for the current compound.</summary>
    public double RemainingSeconds => _remainingSeconds;

    /// <summary>
    /// Creates a Pattern Match component at a grid position.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public PatternMatch((int X, int Y) position, int rotation = 0)
        : base("PM", 25, position, rotation,
            inputs: (1, 1, 1, 1),
            outputs: (1, 1, 1, 1),
            maxConnectors: 4)
    {
        TypeId = "PM";
        Tier = 25;
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Enqueues a compound to be scanned against the win compound.
    /// </summary>
    /// <param name="compound">The compound to scan.</param>
    public void EnqueueInput(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);
        _inputQueue.Enqueue(compound);
        RefreshState();
    }

    /// <summary>
    /// Advances scanning by the supplied elapsed time. A compound takes
    /// <see cref="BaseProcessingTimeSeconds"/> seconds, or
    /// <see cref="AcceleratedProcessingTimeSeconds"/> when Pattern Insight is
    /// active as the scan starts. Partial matches are recorded in the codex.
    /// </summary>
    /// <param name="elapsedSeconds">Elapsed time in seconds.</param>
    /// <param name="winCompound">The server win compound, or null when not configured.</param>
    /// <param name="patternInsightActive">Whether Pattern Insight is active when a scan starts.</param>
    /// <param name="codex">Optional codex that records partial matches.</param>
    public void Update(double elapsedSeconds, Compound? winCompound,
        bool patternInsightActive = false, Codex? codex = null)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0) return;

        var remaining = elapsedSeconds;
        while (remaining > 1e-9)
        {
            if (_current is null)
            {
                if (_inputQueue.Count == 0)
                {
                    RefreshState();
                    return;
                }

                _current = _inputQueue.Dequeue();
                _remainingSeconds = patternInsightActive
                    ? AcceleratedProcessingTimeSeconds
                    : BaseProcessingTimeSeconds;
                State = ComponentState.Processing;
            }

            var step = Math.Min(_remainingSeconds, remaining);
            _remainingSeconds -= step;
            remaining -= step;

            if (_remainingSeconds <= 1e-9)
            {
                var current = _current;
                _current = null;
                _remainingSeconds = 0;
                if (current is not null)
                {
                    var outcome = winCompound is null
                        ? PatternMatchOutcome.NoMatch
                        : PatternMatcher.Match(current, winCompound);
                    MarkProcessed(current);
                    if (outcome == PatternMatchOutcome.PartialMatch) codex?.Add(current);

                    switch (outcome)
                    {
                        case PatternMatchOutcome.FullMatch:
                            _winQueue.Enqueue(current);
                            break;
                        case PatternMatchOutcome.PartialMatch:
                            _successQueue.Enqueue(current);
                            break;
                        default:
                            _failQueue.Enqueue(current);
                            break;
                    }
                }
                RefreshState();
            }
        }

        RefreshState();
    }

    /// <summary>
    /// Attempts to dequeue a compound routed to the fail output.
    /// </summary>
    /// <param name="matter">The dequeued compound, or null when empty.</param>
    /// <returns>true when a compound was dequeued.</returns>
    public bool TryTakeFail(out Compound? matter) => TryTake(_failQueue, out matter);

    /// <summary>
    /// Attempts to dequeue a compound routed to the success output.
    /// </summary>
    /// <param name="matter">The dequeued compound, or null when empty.</param>
    /// <returns>true when a compound was dequeued.</returns>
    public bool TryTakeSuccess(out Compound? matter) => TryTake(_successQueue, out matter);

    /// <summary>
    /// Attempts to dequeue a compound routed to the win output.
    /// </summary>
    /// <param name="matter">The dequeued compound, or null when empty.</param>
    /// <returns>true when a compound was dequeued.</returns>
    public bool TryTakeWin(out Compound? matter) => TryTake(_winQueue, out matter);

    private bool TryTake(Queue<Compound> queue, out Compound? matter)
    {
        if (queue.Count == 0)
        {
            matter = null;
            return false;
        }

        matter = queue.Dequeue();
        RefreshState();
        return true;
    }

    private void RefreshState()
    {
        if (_current is not null)
        {
            State = ComponentState.Processing;
            return;
        }

        if (_failQueue.Count + _successQueue.Count + _winQueue.Count > 0)
        {
            State = ComponentState.WaitingOutput;
            return;
        }

        State = _inputQueue.Count > 0 ? ComponentState.WaitingInput : ComponentState.Idle;
    }

    public override string ToString() =>
        $"PatternMatch(Position=({Position.X},{Position.Y}), Fail={FailCount}, Success={SuccessCount}, Win={WinCount})";
}

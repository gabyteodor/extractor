// File: PatternMatch.cs
// Purpose: Win condition component (Pattern Match).
// Compares an incoming compound with the server win compound and routes it to
// fail (no match), success (subcompound) or win (identical compound).
// Spec: Section 7 - Goal & Progression
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Pattern Match component that evaluates win conditions. It accepts one compound,
/// compares it with the win compound, and queues it on the matching output.
/// Output connectors use fixed roles: fail, success, win.
/// </summary>
public class PatternMatch : Component
{
    private readonly Queue<Compound> _failQueue = new();
    private readonly Queue<Compound> _successQueue = new();
    private readonly Queue<Compound> _winQueue = new();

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
    /// Compares a compound with the win compound and queues it on the matching output.
    /// When no win compound is configured every compound is routed to fail.
    /// </summary>
    /// <param name="compound">The compound to evaluate.</param>
    /// <param name="winCompound">The server win compound, or null when not configured.</param>
    /// <returns>The match outcome.</returns>
    public PatternMatchOutcome Accept(Compound compound, Compound? winCompound)
    {
        ArgumentNullException.ThrowIfNull(compound);
        MarkProcessed(compound);

        var outcome = winCompound is null
            ? PatternMatchOutcome.NoMatch
            : PatternMatcher.Match(compound, winCompound);

        switch (outcome)
        {
            case PatternMatchOutcome.FullMatch:
                _winQueue.Enqueue(compound);
                break;
            case PatternMatchOutcome.PartialMatch:
                _successQueue.Enqueue(compound);
                break;
            default:
                _failQueue.Enqueue(compound);
                break;
        }

        RefreshState();
        return outcome;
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
        State = _failQueue.Count + _successQueue.Count + _winQueue.Count > 0
            ? ComponentState.WaitingOutput
            : ComponentState.Idle;
    }

    public override string ToString() =>
        $"PatternMatch(Position=({Position.X},{Position.Y}), Fail={FailCount}, Success={SuccessCount}, Win={WinCount})";
}

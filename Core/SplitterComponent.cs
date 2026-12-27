// File: SplitterComponent.cs
// Purpose: Placeable SPL (Splitter) component that routes matter from 1 input to 2 outputs.
// Spec: Section 4.11 - Splitter (SPL)
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Placeable Splitter component. Accepts matter on a single input and distributes it
/// between two fixed output roles. Items alternate between the outputs (round-robin);
/// when the next output's buffer is full or its target cannot accept the item, the
/// other output is used.
/// </summary>
public class SplitterComponent : Component
{
    /// <summary>
    /// Maximum number of items buffered per output.
    /// </summary>
    public const int OutputCapacity = 16;

    /// <summary>
    /// Maximum number of items buffered on the input.
    /// </summary>
    public const int InputCapacity = 16;

    private readonly Queue<Compound> _inputQueue = new();
    private readonly Queue<Compound>[] _outputQueues = { new(), new() };
    private int _nextOutput;

    /// <summary>
    /// Gets the number of items waiting on the input.
    /// </summary>
    public int InputCount => _inputQueue.Count;

    /// <summary>
    /// Gets the total number of items waiting on both outputs.
    /// </summary>
    public int OutputCount => _outputQueues[0].Count + _outputQueues[1].Count;

    /// <summary>
    /// Gets whether the input buffer has room for another item.
    /// </summary>
    public bool HasInputRoom => _inputQueue.Count < InputCapacity;

    /// <summary>
    /// Creates a Splitter at a grid position.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public SplitterComponent((int X, int Y) position, int rotation = 0)
        : base("SPL", 1, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 3)
    {
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Gets the number of items queued on one output role (0 = output 1, 1 = output 2).
    /// </summary>
    /// <param name="outputIndex">The fixed output role index.</param>
    /// <returns>The queued item count, or 0 for an invalid index.</returns>
    public int OutputCountAt(int outputIndex) =>
        outputIndex is >= 0 and < 2 ? _outputQueues[outputIndex].Count : 0;

    /// <summary>
    /// Enqueues matter on the input and distributes it to the outputs.
    /// </summary>
    /// <param name="matter">The atom or compound to route.</param>
    /// <param name="canDeliver">Optional check of whether an output role's target can accept the item.</param>
    public void EnqueueInput(Compound matter, Func<int, Compound, bool>? canDeliver = null)
    {
        ArgumentNullException.ThrowIfNull(matter);
        _inputQueue.Enqueue(matter);
        Distribute(canDeliver);
    }

    /// <summary>
    /// Returns the oldest queued item on one output role without removing it.
    /// </summary>
    /// <param name="outputIndex">The fixed output role index.</param>
    /// <param name="matter">The oldest queued matter, or null when empty.</param>
    /// <returns>true when an item is queued.</returns>
    public bool TryPeekOutput(int outputIndex, out Compound? matter)
    {
        if (outputIndex is < 0 or > 1 || _outputQueues[outputIndex].Count == 0)
        {
            matter = null;
            return false;
        }

        matter = _outputQueues[outputIndex].Peek();
        return true;
    }

    /// <summary>
    /// Attempts to dequeue matter from one output role.
    /// </summary>
    /// <param name="outputIndex">The fixed output role index.</param>
    /// <param name="matter">The dequeued matter, or null when empty.</param>
    /// <returns>true when matter was dequeued.</returns>
    public bool TryTakeOutput(int outputIndex, out Compound? matter)
    {
        if (!TryTakeOutputCore(outputIndex, out matter)) return false;
        Distribute();
        return true;
    }

    /// <summary>
    /// Attempts to dequeue matter destined for its target. Distribution is left to
    /// the caller after delivery so target availability is evaluated afterwards.
    /// </summary>
    /// <param name="outputIndex">The fixed output role index.</param>
    /// <param name="matter">The dequeued matter, or null when empty.</param>
    /// <returns>true when matter was dequeued.</returns>
    public bool TryTakeOutputForDelivery(int outputIndex, out Compound? matter) =>
        TryTakeOutputCore(outputIndex, out matter);

    /// <summary>
    /// Attempts to dequeue matter from the first output role.
    /// </summary>
    /// <param name="matter">The dequeued matter, or null when empty.</param>
    /// <returns>true when matter was dequeued.</returns>
    public bool TryTakeFirstOutput(out Compound? matter) => TryTakeOutput(0, out matter);

    /// <summary>
    /// Attempts to dequeue matter from the second output role.
    /// </summary>
    /// <param name="matter">The dequeued matter, or null when empty.</param>
    /// <returns>true when matter was dequeued.</returns>
    public bool TryTakeSecondOutput(out Compound? matter) => TryTakeOutput(1, out matter);

    private bool TryTakeOutputCore(int outputIndex, out Compound? matter)
    {
        if (outputIndex is < 0 or > 1 || _outputQueues[outputIndex].Count == 0)
        {
            matter = null;
            return false;
        }

        matter = _outputQueues[outputIndex].Dequeue();
        return true;
    }

    /// <summary>
    /// Advances distribution by the supplied elapsed time.
    /// </summary>
    /// <param name="elapsedSeconds">Elapsed time in seconds.</param>
    /// <param name="canDeliver">Optional check of whether an output role's target can accept the item.</param>
    public void Update(double elapsedSeconds, Func<int, Compound, bool>? canDeliver = null)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0) return;
        Distribute(canDeliver);
    }

    private void Distribute(Func<int, Compound, bool>? canDeliver = null)
    {
        while (_inputQueue.Count > 0)
        {
            var item = _inputQueue.Peek();
            var preferred = _nextOutput;
            var fallback = 1 - preferred;
            var index = IsOutputAvailable(preferred, item, canDeliver)
                ? preferred
                : IsOutputAvailable(fallback, item, canDeliver) ? fallback : -1;
            if (index < 0) break;

            var distributed = _inputQueue.Dequeue();
            _outputQueues[index].Enqueue(distributed);
            MarkProcessed(distributed);
            _nextOutput = 1 - index;
        }

        State = _inputQueue.Count > 0 || OutputCount > 0
            ? ComponentState.WaitingOutput
            : ComponentState.Idle;
    }

    private bool IsOutputAvailable(int outputIndex, Compound item,
        Func<int, Compound, bool>? canDeliver) =>
        _outputQueues[outputIndex].Count < OutputCapacity
        && (canDeliver is null || canDeliver(outputIndex, item));

    public override string ToString() =>
        $"SplitterComponent(Position=({Position.X},{Position.Y}), Input={InputCount}, Outputs={OutputCountAt(0)}/{OutputCountAt(1)})";
}

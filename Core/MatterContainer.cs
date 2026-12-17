// File: MatterContainer.cs
// Purpose: Stores produced atoms and compounds with finite capacity.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// A storage component that accepts atoms and compounds without transforming them.
/// </summary>
public class MatterContainer : Component
{
    private readonly object _syncRoot = new();
    private readonly List<Compound> _items = new();

    /// <summary>
    /// Gets the maximum number of atoms or compounds that can be stored.
    /// </summary>
    public int Capacity { get; }

    /// <summary>
    /// Gets a snapshot of the stored matter, oldest first.
    /// </summary>
    public IReadOnlyList<Compound> Items
    {
        get
        {
            lock (_syncRoot) return _items.ToArray();
        }
    }

    /// <summary>
    /// Gets the number of stored atoms or compounds.
    /// </summary>
    public int Count
    {
        get
        {
            lock (_syncRoot) return _items.Count;
        }
    }

    /// <summary>
    /// Gets the total number of individual atoms across all stored compounds.
    /// </summary>
    public int StoredAtomCount
    {
        get
        {
            lock (_syncRoot) return _items.Sum(item => item.Atoms.Count);
        }
    }

    /// <summary>
    /// Whether no additional matter can be stored.
    /// </summary>
    public bool IsFull
    {
        get
        {
            lock (_syncRoot) return _items.Count >= Capacity;
        }
    }

    /// <summary>
    /// Creates a matter container.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation.</param>
    /// <param name="capacity">The maximum stored item count.</param>
    public MatterContainer((int X, int Y) position, int rotation = 0, int capacity = 50)
        : base("CON", 1, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 2)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
        Capacity = capacity;
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Adds matter if storage space is available.
    /// </summary>
    /// <param name="matter">The atom or compound to store.</param>
    /// <returns>true when stored; false when full.</returns>
    public bool TryAdd(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        lock (_syncRoot)
        {
            if (_items.Count >= Capacity)
            {
                State = ComponentState.WaitingOutput;
                return false;
            }

            _items.Add(matter);
            State = ComponentState.Idle;
            return true;
        }
    }
}

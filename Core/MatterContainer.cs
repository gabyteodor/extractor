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
    public int Capacity { get; private set; }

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
    /// Groups identical stored matter so duplicates are shown once with a count.
    /// Two items are identical when they are the same compound (same atoms, same electron
    /// configuration, same orientation). For single atoms this means the same nucleus number
    /// and electron configuration. Groups are returned oldest first.
    /// </summary>
    public IReadOnlyList<(Compound Representative, int Count)> GroupedItems
    {
        get
        {
            lock (_syncRoot)
            {
                var groups = new List<(Compound Representative, int Count)>();
                var assigned = new bool[_items.Count];
                for (int i = 0; i < _items.Count; i++)
                {
                    if (assigned[i]) continue;
                    assigned[i] = true;
                    var representative = _items[i];
                    var count = 1;
                    for (int j = i + 1; j < _items.Count; j++)
                    {
                        if (!assigned[j] && representative.SameAs(_items[j]))
                        {
                            assigned[j] = true;
                            count++;
                        }
                    }
                    groups.Add((representative, count));
                }
                return groups;
            }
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

    /// <summary>
    /// Returns the oldest stored atom or compound without removing it.
    /// </summary>
    /// <param name="matter">The oldest matter, or null when the container is empty.</param>
    /// <returns>true when an item is stored.</returns>
    public bool TryPeek(out Compound? matter)
    {
        lock (_syncRoot)
        {
            if (_items.Count == 0)
            {
                matter = null;
                return false;
            }

            matter = _items[0];
            return true;
        }
    }

    /// <summary>
    /// Removes and returns the oldest stored atom or compound.
    /// </summary>
    /// <param name="matter">The removed matter, or null when the container is empty.</param>
    /// <returns>true when an item was removed.</returns>
    public bool TryTake(out Compound? matter)
    {
        lock (_syncRoot)
        {
            if (_items.Count == 0)
            {
                matter = null;
                return false;
            }

            matter = _items[0];
            _items.RemoveAt(0);
            if (State == ComponentState.WaitingOutput) State = ComponentState.Idle;
            return true;
        }
    }

    /// <summary>
    /// Puts matter back at the front of the FIFO, used to undo a rejected withdrawal.
    /// </summary>
    /// <param name="matter">The matter to restore as the oldest item.</param>
    /// <returns>true when restored; false when the container is full.</returns>
    internal bool TryAddFront(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        lock (_syncRoot)
        {
            if (_items.Count >= Capacity)
            {
                State = ComponentState.WaitingOutput;
                return false;
            }

            _items.Insert(0, matter);
            State = ComponentState.Idle;
            return true;
        }
    }

    /// <summary>
    /// Empties the container in one action, keeping the container and its capacity.
    /// </summary>
    /// <returns>The number of purged atoms or compounds.</returns>
    public int Clear()
    {
        lock (_syncRoot)
        {
            var purged = _items.Count;
            _items.Clear();
            if (State == ComponentState.WaitingOutput) State = ComponentState.Idle;
            return purged;
        }
    }

    /// <summary>
    /// Sets the maximum number of stored items, never below the current count.
    /// </summary>
    /// <param name="capacity">The new capacity.</param>
    public void SetCapacity(int capacity)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
        lock (_syncRoot)
        {
            Capacity = Math.Max(capacity, _items.Count);
        }
    }
}

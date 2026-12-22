// File: ComponentGrid.cs
// Purpose: Thread-safe occupancy map of placed components on the infinite square grid.
// Spec: Section 4.1 / Section 16 - grid cells
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Holds placed components keyed by grid cell; at most one component per cell.
/// </summary>
public class ComponentGrid
{
    private readonly object _syncRoot = new();
    private readonly Dictionary<(int X, int Y), Component> _cells = new();

    /// <summary>
    /// The number of placed components.
    /// </summary>
    public int Count
    {
        get
        {
            lock (_syncRoot) return _cells.Count;
        }
    }

    /// <summary>
    /// A snapshot of all placed components.
    /// </summary>
    public IReadOnlyCollection<Component> Components
    {
        get
        {
            lock (_syncRoot) return _cells.Values.ToArray();
        }
    }

    /// <summary>
    /// Checks whether a grid cell already holds a component.
    /// </summary>
    public bool IsOccupied(int x, int y)
    {
        lock (_syncRoot) return _cells.ContainsKey((x, y));
    }

    /// <summary>
    /// Gets the component placed at a cell, or null when empty.
    /// </summary>
    public Component? GetAt(int x, int y)
    {
        lock (_syncRoot) return _cells.TryGetValue((x, y), out var component) ? component : null;
    }

    /// <summary>
    /// Places a component at its position if the cell is free.
    /// </summary>
    public bool TryPlace(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);
        lock (_syncRoot)
        {
            if (_cells.ContainsKey(component.Position)) return false;
            _cells[component.Position] = component;
            return true;
        }
    }

    /// <summary>
    /// Removes every placed component.
    /// </summary>
    public void Clear()
    {
        lock (_syncRoot) _cells.Clear();
    }

    /// <summary>
    /// Removes the component at a cell.
    /// </summary>
    public bool RemoveAt(int x, int y)
    {
        lock (_syncRoot) return _cells.Remove((x, y));
    }

    /// <summary>
    /// Moves a component while preserving its runtime state and identity.
    /// </summary>
    public bool TryMove((int X, int Y) from, (int X, int Y) to)
    {
        lock (_syncRoot)
        {
            if (from == to) return true;
            if (!_cells.TryGetValue(from, out var component) || _cells.ContainsKey(to)) return false;
            _cells.Remove(from);
            component.Position = to;
            _cells[to] = component;
            return true;
        }
    }
}

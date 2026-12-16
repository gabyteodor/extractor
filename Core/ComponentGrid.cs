// File: ComponentGrid.cs
// Purpose: Occupancy map of placed components on the infinite square grid.
// Spec: Section 4.1 / Section 16 - grid cells
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Holds placed components keyed by grid cell; at most one component per cell.
/// </summary>
public class ComponentGrid
{
    private readonly Dictionary<(int X, int Y), Component> _cells = new();

    /// <summary>
    /// The number of placed components.
    /// </summary>
    public int Count => _cells.Count;

    /// <summary>
    /// All placed components.
    /// </summary>
    public IReadOnlyCollection<Component> Components => _cells.Values;

    /// <summary>
    /// Checks whether a grid cell already holds a component.
    /// </summary>
    /// <param name="x">The cell column.</param>
    /// <param name="y">The cell row.</param>
    /// <returns>true when the cell is occupied.</returns>
    public bool IsOccupied(int x, int y)
    {
        return _cells.ContainsKey((x, y));
    }

    /// <summary>
    /// Gets the component placed at a cell, or null when empty.
    /// </summary>
    /// <param name="x">The cell column.</param>
    /// <param name="y">The cell row.</param>
    /// <returns>The component at the cell, or null.</returns>
    public Component? GetAt(int x, int y)
    {
        return _cells.TryGetValue((x, y), out var component) ? component : null;
    }

    /// <summary>
    /// Places a component at its position if the cell is free.
    /// </summary>
    /// <param name="component">The component to place.</param>
    /// <returns>true when placed; false when the cell is occupied.</returns>
    public bool TryPlace(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);

        if (IsOccupied(component.Position.X, component.Position.Y)) return false;

        _cells[component.Position] = component;
        return true;
    }

    /// <summary>
    /// Removes the component at a cell.
    /// </summary>
    /// <param name="x">The cell column.</param>
    /// <param name="y">The cell row.</param>
    /// <returns>true when a component was removed; false when the cell was empty.</returns>
    public bool RemoveAt(int x, int y)
    {
        return _cells.Remove((x, y));
    }

    /// <summary>
    /// Moves the component at a cell to another cell, preserving its identity.
    /// </summary>
    /// <param name="from">The source cell.</param>
    /// <param name="to">The destination cell.</param>
    /// <returns>true when moved (or source equals destination); false when the source is empty or the destination occupied.</returns>
    public bool TryMove((int X, int Y) from, (int X, int Y) to)
    {
        if (from == to) return true;

        var component = GetAt(from.X, from.Y);
        if (component is null || IsOccupied(to.X, to.Y)) return false;

        _cells.Remove(from);
        component.Position = to;
        _cells[to] = component;
        return true;
    }
}

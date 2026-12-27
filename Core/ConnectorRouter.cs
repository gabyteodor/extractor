// File: ConnectorRouter.cs
// Purpose: Routes connectors through empty cells between component ports.
// Spec: Section 5 - Connections & Transformation
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Finds connector paths: shortest 4-neighbour routes through empty cells that
/// are not already used by another connector. Every routed cell is therefore
/// crossed straight or bent 90 degrees at its center.
/// </summary>
public static class ConnectorRouter
{
    private static readonly (int X, int Y)[] Vectors = { (0, -1), (1, 0), (0, 1), (-1, 0) };

    /// <summary>
    /// The side opposite to a given side.
    /// </summary>
    /// <param name="side">The side to invert.</param>
    /// <returns>The opposite side.</returns>
    public static PortSide Opposite(PortSide side)
    {
        return (PortSide)(((int)side + 2) % 4);
    }

    /// <summary>
    /// Attempts to route a connector between two ports within a finite region
    /// derived from the endpoints and obstacles. Unreachable enclosed ports return false.
    /// </summary>
    /// <param name="grid">The occupancy grid.</param>
    /// <param name="existing">Connectors whose cells are reserved.</param>
    /// <param name="from">The source component cell.</param>
    /// <param name="fromSide">The source port side.</param>
    /// <param name="to">The target component cell.</param>
    /// <param name="toSide">The target port side.</param>
    /// <param name="cells">The routed empty cells, in order.</param>
    /// <returns>true when a route exists.</returns>
    public static bool TryRoute(ComponentGrid grid, IEnumerable<Connector> existing,
        (int X, int Y) from, PortSide fromSide, (int X, int Y) to, PortSide toSide,
        out IReadOnlyList<(int X, int Y)> cells)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(existing);

        cells = Array.Empty<(int X, int Y)>();
        if (from == to) return false;

        var start = (X: from.X + Vectors[(int)fromSide].X, Y: from.Y + Vectors[(int)fromSide].Y);
        var goal = (X: to.X + Vectors[(int)toSide].X, Y: to.Y + Vectors[(int)toSide].Y);

        // Directly adjacent components: the two port midpoints coincide.
        if (start == to)
        {
            return toSide == Opposite(fromSide);
        }

        var reserved = new HashSet<(int X, int Y)>(existing.SelectMany(c => c.Cells));
        bool Free((int X, int Y) cell) => !grid.IsOccupied(cell.X, cell.Y) && !reserved.Contains(cell);

        if (!Free(start) || !Free(goal)) return false;
        if (start == goal)
        {
            cells = new[] { start };
            return true;
        }

        // Every obstacle lies inside this rectangle. Its one-cell outer perimeter is
        // free, so any route that exists can be found without searching beyond it.
        var minX = Math.Min(start.X, goal.X);
        var minY = Math.Min(start.Y, goal.Y);
        var maxX = Math.Max(start.X, goal.X);
        var maxY = Math.Max(start.Y, goal.Y);
        void Include((int X, int Y) cell)
        {
            minX = Math.Min(minX, cell.X);
            minY = Math.Min(minY, cell.Y);
            maxX = Math.Max(maxX, cell.X);
            maxY = Math.Max(maxY, cell.Y);
        }

        foreach (var component in grid.Components) Include(component.Position);
        foreach (var cell in reserved) Include(cell);
        minX--;
        minY--;
        maxX++;
        maxY++;

        bool InBounds((int X, int Y) cell) =>
            cell.X >= minX && cell.X <= maxX && cell.Y >= minY && cell.Y <= maxY;

        // Breadth-first search over the finite free-cell region. An enclosed
        // start or goal now exhausts the frontier instead of expanding forever.
        var parent = new Dictionary<(int X, int Y), (int X, int Y)> { [start] = start };
        var queue = new Queue<(int X, int Y)>();
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current == goal) break;

            foreach (var vector in Vectors)
            {
                var next = (current.X + vector.X, current.Y + vector.Y);
                if (!InBounds(next) || !Free(next) || parent.ContainsKey(next)) continue;
                parent[next] = current;
                queue.Enqueue(next);
            }
        }

        if (!parent.ContainsKey(goal)) return false;

        var path = new List<(int X, int Y)>();
        for (var node = goal; node != start; node = parent[node])
        {
            path.Add(node);
        }
        path.Add(start);
        path.Reverse();

        cells = path;
        return true;
    }
}

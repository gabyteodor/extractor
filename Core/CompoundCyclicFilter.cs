// File: CompoundCyclicFilter.cs
// Purpose: CCF (Cyclic Filter) detects cycles in a compound's bond graph.
// Spec: Section 4.9 - Compound Filters
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Compound Cyclic Filter (CCF). Routes a compound to success when its bond graph
/// contains a cycle/loop, otherwise to fail.
/// </summary>
public class CompoundCyclicFilter : CompoundFilterComponent
{
    /// <summary>
    /// Creates a Compound Cyclic Filter at a grid position.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public CompoundCyclicFilter((int X, int Y) position, int rotation = 0)
        : base("CCF", position, rotation)
    {
    }

    /// <summary>
    /// Evaluates whether the compound's bond graph contains a cycle.
    /// </summary>
    /// <param name="compound">The compound to evaluate.</param>
    /// <returns>true when at least one cycle exists.</returns>
    public override bool Evaluate(Compound compound) => HasCycle(compound);

    /// <summary>
    /// Determines whether a compound's bond graph contains a cycle.
    /// </summary>
    /// <param name="compound">The compound to inspect.</param>
    /// <returns>true when at least one cycle exists.</returns>
    public static bool HasCycle(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);

        var parent = new Dictionary<(int X, int Y), (int X, int Y)>();
        foreach (var atom in compound.Atoms) parent[(atom.X, atom.Y)] = (atom.X, atom.Y);

        (int X, int Y) Find((int X, int Y) node)
        {
            while (parent[node] != node)
            {
                parent[node] = parent[parent[node]];
                node = parent[node];
            }
            return node;
        }

        foreach (var bond in compound.Bonds)
        {
            if (!parent.ContainsKey(bond.From)) parent[bond.From] = bond.From;
            if (!parent.ContainsKey(bond.To)) parent[bond.To] = bond.To;

            var rootFrom = Find(bond.From);
            var rootTo = Find(bond.To);
            if (rootFrom == rootTo) return true;

            parent[rootFrom] = rootTo;
        }

        return false;
    }

    public override string ToString() =>
        $"CompoundCyclicFilter(Position=({Position.X},{Position.Y}))";
}

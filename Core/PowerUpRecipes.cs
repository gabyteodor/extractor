// File: PowerUpRecipes.cs
// Purpose: Evaluates which power-ups a container sale grants from its contents.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Source recipes for power-ups granted when an inventory container is sold.
/// Every recipe grants small-tier power-ups; Side Odds can grant one per matching
/// shared side.
/// </summary>
public static class PowerUpRecipes
{
    /// <summary>Minimum structurally distinct odd-atom compounds for Overcharge/Overclock.</summary>
    public const int MinimumDistinctCompounds = 40;

    /// <summary>Minimum compounds with a zero-electron side for Stabilizer Field.</summary>
    public const int MinimumZeroSideCompounds = 25;

    /// <summary>Minimum distinct nuclei in a full container for Surveyor's Charter.</summary>
    public const int MinimumDistinctNuclei = 5;

    /// <summary>
    /// Generates the power-up rewards for selling the contents of a container.
    /// </summary>
    public static IReadOnlyList<PowerUpItem> Evaluate(MatterContainer container, Random? rng = null)
    {
        ArgumentNullException.ThrowIfNull(container);
        return Evaluate(container.Items, container.IsFull, rng);
    }

    /// <summary>
    /// Generates the power-up rewards for a snapshot of stored matter.
    /// </summary>
    public static IReadOnlyList<PowerUpItem> Evaluate(
        IReadOnlyList<Compound> items, bool isFull, Random? rng = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        var rewards = new List<PowerUpItem>();
        if (items.Count == 0) return rewards;

        var allSingleAtoms = AllSingleAtoms(items);
        var allOddAtomCompounds = items.All(IsOddAtomCompound);
        var hasEnoughDistinctCompounds = allOddAtomCompounds && CountDistinct(items) >= MinimumDistinctCompounds;

        // Stable Production: full container of identical single atoms.
        if (isFull && allSingleAtoms && items.All(item => items[0].SameAs(item)))
            rewards.Add(PowerUpFactory.Create(PowerUpType.StableProduction, PowerUpTier.Small, rng));

        // Side Odds: full container of only single atoms; one per shared non-zero side.
        if (isFull && allSingleAtoms)
        {
            var first = items[0].Atoms[0].Atom;
            for (var side = 0; side < 4; side++)
            {
                var count = SideCount(first, side);
                if (count < 1 || count > 4) continue;
                if (items.All(item => SideCount(item.Atoms[0].Atom, side) == count))
                    rewards.Add(PowerUpFactory.Create(PowerUpType.SideOdds, PowerUpTier.Small, rng));
            }
        }

        // Overcharge: full container, every item an odd-atom compound, 40+ distinct.
        if (isFull && hasEnoughDistinctCompounds)
            rewards.Add(PowerUpFactory.Create(PowerUpType.Overcharge, PowerUpTier.Small, rng));

        // Full Circle: any container (any fill) with at least one cyclic compound.
        if (items.Any(IsCyclic))
            rewards.Add(PowerUpFactory.Create(PowerUpType.FullCircle, PowerUpTier.Small, rng));

        // We are rich!: full container, every item non-inert (has an open side).
        if (isFull && items.All(item => CompoundInertFilter.CountOpenLinks(item) > 0))
            rewards.Add(PowerUpFactory.Create(PowerUpType.WeAreRich, PowerUpTier.Small, rng));

        // Useless: full container, every item inert (no open side).
        if (isFull && items.All(item => CompoundInertFilter.CountOpenLinks(item) == 0))
            rewards.Add(PowerUpFactory.Create(PowerUpType.Useless, PowerUpTier.Small, rng));

        // Overclock: full container, all odd-atom compounds, 40+ structurally distinct.
        if (isFull && hasEnoughDistinctCompounds)
            rewards.Add(PowerUpFactory.Create(PowerUpType.Overclock, PowerUpTier.Small, rng));

        // Stabilizer Field: full container, all compounds with a zero-electron side, 25+.
        if (isFull
            && items.All(item => item.Atoms.Count >= 2 && CompoundEnricher.FindZeroSides(item).Count > 0)
            && items.Count >= MinimumZeroSideCompounds)
            rewards.Add(PowerUpFactory.Create(PowerUpType.StabilizerField, PowerUpTier.Small, rng));

        // Market Boom: full container, every item a compound with a strength-4 bond.
        if (isFull && items.All(item => item.Atoms.Count >= 2 && item.Bonds.Any(bond => bond.Strength == 4)))
            rewards.Add(PowerUpFactory.Create(PowerUpType.MarketBoom, PowerUpTier.Small, rng));

        // Surveyor's Charter: full container of single atoms nucleus >= 25, 5+ nuclei.
        if (isFull
            && items.All(item => item.Atoms.Count == 1 && item.Atoms[0].Atom.NucleusNumber >= 25)
            && items.Select(item => item.Atoms[0].Atom.NucleusNumber).Distinct().Count() >= MinimumDistinctNuclei)
            rewards.Add(PowerUpFactory.Create(PowerUpType.SurveyorsCharter, PowerUpTier.Small, rng));

        // Elemental Vision: full container of single atoms nucleus >= 40 with electrons.
        if (isFull
            && items.All(item => item.Atoms.Count == 1
                && item.Atoms[0].Atom.NucleusNumber >= 40
                && item.Atoms[0].Atom.TotalElectrons >= 1))
            rewards.Add(PowerUpFactory.Create(PowerUpType.ElementalVision, PowerUpTier.Small, rng));

        return rewards;
    }

    /// <summary>Whether a compound's bond graph contains a cycle.</summary>
    public static bool IsCyclic(Compound compound)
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

    private static bool AllSingleAtoms(IReadOnlyList<Compound> items) =>
        items.All(item => item.Atoms.Count == 1);

    private static bool IsOddAtomCompound(Compound item) =>
        item.Atoms.Count >= 2 && item.Atoms.Count % 2 == 1;

    private static int CountDistinct(IReadOnlyList<Compound> items)
    {
        var distinct = new List<Compound>();
        foreach (var item in items)
        {
            if (!distinct.Any(existing => existing.SameAs(item))) distinct.Add(item);
        }
        return distinct.Count;
    }

    private static int SideCount(Atom atom, int side) => side switch
    {
        0 => atom.Top,
        1 => atom.Right,
        2 => atom.Bottom,
        3 => atom.Left,
        _ => 0
    };
}

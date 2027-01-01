// File: AchievementCatalog.cs
// Purpose: Defines achievements, their conditions, targets and claimable rewards.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Stable identifiers for every achievement.
/// </summary>
public static class AchievementIds
{
    /// <summary>Fill a container to capacity.</summary>
    public const string FillContainer = "fill_container";

    /// <summary>Create the first compound.</summary>
    public const string CreateCompound = "create_compound";

    /// <summary>Create a compound containing a cycle.</summary>
    public const string CreateCycle = "create_cycle";

    /// <summary>Create a four-atom cyclic compound (a square).</summary>
    public const string SquareCompound = "square_compound";

    /// <summary>Create a compound with at least five atoms.</summary>
    public const string LargeCompound = "large_compound";

    /// <summary>Create an inert compound with no open links.</summary>
    public const string InertCompound = "inert_compound";

    /// <summary>Record the first partial match in the Codex.</summary>
    public const string FirstCodex = "first_codex";

    /// <summary>Create and list the first schematic.</summary>
    public const string FirstSchematic = "first_schematic";

    /// <summary>Earn money from the first schematic sale.</summary>
    public const string FirstMarketSale = "first_market_sale";

    /// <summary>Activate the first power-up.</summary>
    public const string FirstPowerUp = "first_powerup";

    /// <summary>Explore ten atlas nodes.</summary>
    public const string AtlasExplorer = "atlas_explorer";

    /// <summary>Explore a Mythic atlas node.</summary>
    public const string MythicExplorer = "mythic_explorer";

    /// <summary>Reach 100,000 money.</summary>
    public const string Wealthy = "wealthy";

    /// <summary>Store 100 items in containers.</summary>
    public const string Stockpile = "stockpile";
}

/// <summary>
/// Claimable reward attached to an achievement: money plus optional component
/// catalog type ids delivered as free inventory items.
/// </summary>
public sealed class AchievementReward
{
    /// <summary>
    /// Creates an achievement reward.
    /// </summary>
    /// <param name="money">Money granted when claimed.</param>
    /// <param name="componentTypeIds">Component catalog type ids granted when claimed.</param>
    public AchievementReward(double money, params string[]? componentTypeIds)
    {
        Money = double.IsFinite(money) && money > 0 ? money : 0;
        ComponentTypeIds = Array.AsReadOnly(
            (componentTypeIds ?? Array.Empty<string>())
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim().ToUpperInvariant())
                .ToArray());
    }

    /// <summary>Money granted when claimed.</summary>
    public double Money { get; }

    /// <summary>Component catalog type ids granted when claimed.</summary>
    public IReadOnlyList<string> ComponentTypeIds { get; }

    /// <summary>Formats the reward for display.</summary>
    public string Describe()
    {
        var parts = new List<string>();
        if (Money > 0)
            parts.Add($"{Money.ToString("N0", CultureInfo.InvariantCulture)} money");
        foreach (var typeId in ComponentTypeIds)
            parts.Add($"1x {typeId}");
        return parts.Count == 0 ? "None" : string.Join(" + ", parts);
    }
}

/// <summary>
/// Static description of one achievement: identity, condition, target progress and reward.
/// </summary>
public sealed class AchievementDefinition
{
    /// <summary>
    /// Creates an achievement definition.
    /// </summary>
    /// <param name="id">Stable identifier.</param>
    /// <param name="name">Player-facing name.</param>
    /// <param name="description">Condition text.</param>
    /// <param name="target">Number of qualifying events required (1 for single-event achievements).</param>
    /// <param name="reward">Reward granted once when claimed.</param>
    public AchievementDefinition(string id, string name, string description, int target, AchievementReward reward)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("An achievement id is required.", nameof(id));
        Id = id.Trim();
        Name = string.IsNullOrWhiteSpace(name) ? Id : name.Trim();
        Description = description ?? string.Empty;
        Target = Math.Max(1, target);
        Reward = reward ?? throw new ArgumentNullException(nameof(reward));
    }

    /// <summary>Stable identifier used in saves and commands.</summary>
    public string Id { get; }

    /// <summary>Player-facing name.</summary>
    public string Name { get; }

    /// <summary>Condition description.</summary>
    public string Description { get; }

    /// <summary>Number of qualifying events required before the achievement unlocks.</summary>
    public int Target { get; }

    /// <summary>Claimable reward.</summary>
    public AchievementReward Reward { get; }
}

/// <summary>
/// Catalog of all achievements in stable display order.
/// </summary>
public static class AchievementCatalog
{
    /// <summary>All achievements in display order.</summary>
    public static IReadOnlyList<AchievementDefinition> All { get; } = new List<AchievementDefinition>
    {
        new(AchievementIds.FillContainer, "Packed Container",
            "Fill a container to its capacity.",
            1, new AchievementReward(10_000, "EE", "CS")),
        new(AchievementIds.CreateCompound, "First Compound",
            "Create a compound with two or more atoms.",
            1, new AchievementReward(10_000, "CF")),
        new(AchievementIds.CreateCycle, "Full Circle",
            "Create a compound whose bond graph contains a cycle.",
            1, new AchievementReward(25_000, "CCF")),
        new(AchievementIds.SquareCompound, "Perfect Square",
            "Create a four-atom cyclic compound.",
            1, new AchievementReward(20_000)),
        new(AchievementIds.LargeCompound, "Giant Molecule",
            "Create a compound with at least five atoms.",
            1, new AchievementReward(25_000, "CF")),
        new(AchievementIds.InertCompound, "Inert Matter",
            "Create a compound with no open links.",
            1, new AchievementReward(15_000, "IF")),
        new(AchievementIds.FirstCodex, "Codex Entry",
            "Record a partial match in the Codex.",
            1, new AchievementReward(15_000)),
        new(AchievementIds.FirstSchematic, "Schematix Author",
            "Create and list a schematic on the market.",
            1, new AchievementReward(20_000, "CON")),
        new(AchievementIds.FirstMarketSale, "Market Seller",
            "Earn money from a schematic sale.",
            1, new AchievementReward(25_000)),
        new(AchievementIds.FirstPowerUp, "Power Play",
            "Activate a power-up.",
            1, new AchievementReward(10_000)),
        new(AchievementIds.AtlasExplorer, "Atlas Explorer",
            "Explore 10 atlas nodes.",
            10, new AchievementReward(25_000)),
        new(AchievementIds.MythicExplorer, "Mythic Discovery",
            "Explore a Mythic atlas node.",
            1, new AchievementReward(50_000)),
        new(AchievementIds.Wealthy, "Wealthy",
            "Reach 100,000 money.",
            100_000, new AchievementReward(25_000)),
        new(AchievementIds.Stockpile, "Stockpile",
            "Store 100 items in containers.",
            100, new AchievementReward(25_000, "CON"))
    };

    /// <summary>Finds an achievement definition by stable id, or null when unknown.</summary>
    /// <param name="id">Achievement identifier.</param>
    public static AchievementDefinition? Find(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        return All.FirstOrDefault(achievement =>
            string.Equals(achievement.Id, id.Trim(), StringComparison.Ordinal));
    }
}

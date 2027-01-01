// File: PowerUpCatalog.cs
// Purpose: Defines power-ups, their tiers, payloads and deterministic catalog order.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// The thirteen power-up kinds granted by the atlas and by selling qualifying containers.
/// </summary>
public enum PowerUpType
{
    StableProduction,
    SideOdds,
    MagicGnomes,
    Overcharge,
    FullCircle,
    WeAreRich,
    Useless,
    Overclock,
    StabilizerField,
    MarketBoom,
    SurveyorsCharter,
    ElementalVision,
    PatternInsight
}

/// <summary>
/// Power-ups come in a small and a big tier. Small lasts 2 minutes / has fewer
/// charges; big lasts 4 minutes / has more charges.
/// </summary>
public enum PowerUpTier
{
    Small,
    Big
}

/// <summary>Where an active targeted power-up's component currently lives.</summary>
public enum PowerUpTargetKind
{
    None,
    Grid,
    InventorySlot
}

/// <summary>
/// Identifies the component an active targeted power-up applies to. Grid targets
/// use X/Y; stored targets use the inventory slot and pause the effect timer.
/// </summary>
public readonly record struct PowerUpTarget(PowerUpTargetKind Kind, int X, int Y, int SlotIndex)
{
    /// <summary>A target component at a grid cell.</summary>
    public static PowerUpTarget OnGrid(int x, int y) => new(PowerUpTargetKind.Grid, x, y, -1);

    /// <summary>A target component in an inventory slot.</summary>
    public static PowerUpTarget InInventory(int slotIndex) =>
        new(PowerUpTargetKind.InventorySlot, 0, 0, slotIndex);
}

/// <summary>
/// Static description of one power-up type.
/// </summary>
public sealed class PowerUpDefinition
{
    /// <summary>Creates a definition.</summary>
    /// <param name="type">Strongly typed power-up kind.</param>
    /// <param name="id">Stable identifier used in saves and atlas payloads.</param>
    /// <param name="name">Player-facing name.</param>
    /// <param name="description">Player-facing effect description.</param>
    /// <param name="isTargeted">Whether activation requires picking a component.</param>
    /// <param name="targetComponentTypeId">Component type id targeted when targeted.</param>
    /// <param name="isChargeBased">Whether the effect uses charges instead of a timer.</param>
    public PowerUpDefinition(
        PowerUpType type,
        string id,
        string name,
        string description,
        bool isTargeted = false,
        string? targetComponentTypeId = null,
        bool isChargeBased = false)
    {
        Type = type;
        Id = id;
        Name = name;
        Description = description;
        IsTargeted = isTargeted;
        TargetComponentTypeId = targetComponentTypeId;
        IsChargeBased = isChargeBased;
    }

    /// <summary>The strongly typed power-up kind.</summary>
    public PowerUpType Type { get; }

    /// <summary>Stable identifier used in saves and atlas payloads.</summary>
    public string Id { get; }

    /// <summary>Player-facing name.</summary>
    public string Name { get; }

    /// <summary>Player-facing effect description.</summary>
    public string Description { get; }

    /// <summary>Whether activation requires picking a component on the grid.</summary>
    public bool IsTargeted { get; }

    /// <summary>The component type id a targeted power-up applies to.</summary>
    public string? TargetComponentTypeId { get; }

    /// <summary>Whether the effect lasts for a number of uses instead of seconds.</summary>
    public bool IsChargeBased { get; }

    /// <summary>Whether the effect expires after a duration.</summary>
    public bool IsTimed => !IsChargeBased;

    /// <summary>Small effects last 2 minutes, big effects 4 minutes.</summary>
    public double DurationSeconds(PowerUpTier tier) => tier == PowerUpTier.Big ? 240 : 120;

    /// <summary>Initial charges for charge-based power-ups.</summary>
    public int InitialCharges(PowerUpTier tier) => Type switch
    {
        PowerUpType.MagicGnomes => tier == PowerUpTier.Big ? 40 : 30,
        PowerUpType.SurveyorsCharter => tier == PowerUpTier.Big ? 3 : 1,
        _ => 0
    };

    /// <summary>Short tier label.</summary>
    public static string TierLabel(PowerUpTier tier) => tier == PowerUpTier.Big ? "Big" : "Small";
}

/// <summary>
/// Catalog of all power-ups in stable display order.
/// </summary>
public static class PowerUpCatalog
{
    /// <summary>All thirteen power-up definitions.</summary>
    public static IReadOnlyList<PowerUpDefinition> All { get; } = new List<PowerUpDefinition>
    {
        new(PowerUpType.StableProduction, "stable_production", "Stable Production",
            "An Atom Producer outputs one exact blueprint atom per cycle, ignoring its nucleus and EE cap.",
            isTargeted: true, targetComponentTypeId: "AP"),
        new(PowerUpType.SideOdds, "side_odds", "Side Odds",
            "An Atom Producer guarantees its payload side's electrons; other sides roll normally with the full EE cap.",
            isTargeted: true, targetComponentTypeId: "AP"),
        new(PowerUpType.MagicGnomes, "magic_gnomes", "Magic Gnomes",
            "Automatically moves full grid containers to free inventory slots, ignoring locks.",
            isChargeBased: true),
        new(PowerUpType.Overcharge, "overcharge", "Overcharge",
            "An Atom Producer's chance to continue to another side rises from 25% to 80%.",
            isTargeted: true, targetComponentTypeId: "AP"),
        new(PowerUpType.FullCircle, "full_circle", "Full Circle",
            "A Link Enhancer creates every possible link at once instead of one random link.",
            isTargeted: true, targetComponentTypeId: "LE"),
        new(PowerUpType.WeAreRich, "we_are_rich", "We are rich!",
            "A Compound Enricher cannot break compounds and adds 1-4 electrons to every zero-electron side.",
            isTargeted: true, targetComponentTypeId: "CE"),
        new(PowerUpType.Useless, "useless", "Useless",
            "+25% money from all sales while active."),
        new(PowerUpType.Overclock, "overclock", "Overclock",
            "All atom and compound filters process each item in 1 second."),
        new(PowerUpType.StabilizerField, "stabilizer_field", "Stabilizer Field",
            "A Compound Enricher passes compounds through unchanged instead of breaking them.",
            isTargeted: true, targetComponentTypeId: "CE"),
        new(PowerUpType.MarketBoom, "market_boom", "Market Boom",
            "+25% money from all sales while active; stacks additively with Useless."),
        new(PowerUpType.SurveyorsCharter, "surveyors_charter", "Surveyor's Charter",
            "Each successful atlas exploration costs 50% less and consumes one charge.",
            isChargeBased: true),
        new(PowerUpType.ElementalVision, "elemental_vision", "Elemental Vision",
            "Core Stabilizers may select any nucleus 1-99 while active."),
        new(PowerUpType.PatternInsight, "pattern_insight", "Pattern Insight",
            "All Pattern Match components process each compound in 5 seconds.")
    };

    private static readonly Dictionary<PowerUpType, PowerUpDefinition> ByType =
        All.ToDictionary(definition => definition.Type);

    private static readonly Dictionary<string, PowerUpDefinition> ById =
        All.ToDictionary(definition => definition.Id, StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the definition for a power-up type.</summary>
    public static PowerUpDefinition Find(PowerUpType type) =>
        ByType.TryGetValue(type, out var definition)
            ? definition
            : throw new ArgumentOutOfRangeException(nameof(type));

    /// <summary>Finds a definition by its stable save identifier.</summary>
    public static bool TryFind(string? id, out PowerUpDefinition definition)
    {
        if (!string.IsNullOrWhiteSpace(id) && ById.TryGetValue(id, out var found))
        {
            definition = found;
            return true;
        }

        definition = null!;
        return false;
    }
}

/// <summary>Payload for Side Odds: a side index (0=Top..3=Left) and electron count.</summary>
public readonly record struct SideOddsPayload(int Side, int Electrons);

/// <summary>
/// Encodes and decodes the small payloads carried by power-up items and atlas details.
/// </summary>
public static class PowerUpPayloads
{
    /// <summary>Encodes an exact blueprint atom.</summary>
    public static string EncodeStableBlueprint(Atom blueprint)
    {
        ArgumentNullException.ThrowIfNull(blueprint);
        return $"{blueprint.NucleusNumber}:{blueprint.Top},{blueprint.Right},{blueprint.Bottom},{blueprint.Left}";
    }

    /// <summary>Encodes a Side Odds payload.</summary>
    public static string EncodeSideOdds(int side, int electrons) => $"{side}:{electrons}";

    /// <summary>
    /// Encodes a concrete power-up item into an atlas prize detail. The trailing
    /// description is informational; decoding only needs id, tier and payload.
    /// </summary>
    public static string EncodeDetail(PowerUpItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return $"{item.Definition.Id}|{(int)item.Tier}|{item.Payload}|{item.DisplayName}";
    }

    /// <summary>Decodes a concrete power-up item from an atlas prize detail.</summary>
    public static bool TryDecodeDetail(string? detail, out PowerUpItem item)
    {
        item = null!;
        if (string.IsNullOrWhiteSpace(detail)) return false;

        var parts = detail.Split('|', 4);
        if (parts.Length < 2) return false;
        if (!PowerUpCatalog.TryFind(parts[0], out var definition)) return false;
        if (!int.TryParse(parts[1], out var tierValue)
            || !Enum.IsDefined(typeof(PowerUpTier), tierValue)) return false;

        var payload = parts.Length > 2 ? parts[2] : string.Empty;
        if (!IsValidPayload(definition.Type, payload)) return false;

        item = new PowerUpItem
        {
            Type = definition.Type,
            Tier = (PowerUpTier)tierValue,
            Payload = payload
        };
        return true;
    }

    /// <summary>Parses a Stable Production blueprint payload.</summary>
    public static bool TryParseStableBlueprint(string? payload, out Atom blueprint)
    {
        blueprint = null!;
        if (string.IsNullOrWhiteSpace(payload)) return false;

        var parts = payload.Split(':', 2);
        if (parts.Length != 2 || !int.TryParse(parts[0], out var nucleus)) return false;
        if (nucleus < 1 || nucleus > 99) return false;

        var sideParts = parts[1].Split(',');
        if (sideParts.Length != 4) return false;
        var sides = new int[4];
        for (var index = 0; index < 4; index++)
        {
            if (!int.TryParse(sideParts[index], out var value) || value < 0 || value > 4) return false;
            sides[index] = value;
        }

        if (sides[0] + sides[1] + sides[2] + sides[3] < 1) return false;
        blueprint = new Atom(sides[0], sides[1], sides[2], sides[3], nucleus);
        return true;
    }

    /// <summary>Parses a Side Odds payload.</summary>
    public static bool TryParseSideOdds(string? payload, out SideOddsPayload sideOdds)
    {
        sideOdds = default;
        if (string.IsNullOrWhiteSpace(payload)) return false;

        var parts = payload.Split(':', 2);
        if (parts.Length != 2
            || !int.TryParse(parts[0], out var side)
            || !int.TryParse(parts[1], out var electrons)) return false;
        if (side < 0 || side > 3 || electrons < 1 || electrons > 4) return false;

        sideOdds = new SideOddsPayload(side, electrons);
        return true;
    }

    /// <summary>Whether the payload is valid for a power-up type.</summary>
    public static bool IsValidPayload(PowerUpType type, string? payload) => type switch
    {
        PowerUpType.StableProduction => TryParseStableBlueprint(payload, out _),
        PowerUpType.SideOdds => TryParseSideOdds(payload, out _),
        _ => true
    };

    /// <summary>Human-readable payload description, or an empty string when there is none.</summary>
    public static string Describe(PowerUpType type, string? payload) => type switch
    {
        PowerUpType.StableProduction when TryParseStableBlueprint(payload, out var blueprint) =>
            $"Blueprint {blueprint.NucleusNumber}[{blueprint.Top},{blueprint.Right},{blueprint.Bottom},{blueprint.Left}]",
        PowerUpType.SideOdds when TryParseSideOdds(payload, out var sideOdds) =>
            $"{SideName(sideOdds.Side)} +{sideOdds.Electrons} electrons",
        _ => string.Empty
    };

    /// <summary>Names an atom side index (0=Top, 1=Right, 2=Bottom, 3=Left).</summary>
    public static string SideName(int side) => side switch
    {
        0 => "Top",
        1 => "Right",
        2 => "Bottom",
        3 => "Left",
        _ => "Unknown"
    };
}

/// <summary>
/// One concrete power-up held by the player, with its tier and rolled payload.
/// </summary>
public sealed class PowerUpItem
{
    /// <summary>The power-up kind.</summary>
    public PowerUpType Type { get; set; }

    /// <summary>The small or big tier.</summary>
    public PowerUpTier Tier { get; set; }

    /// <summary>The concrete payload rolled when this item was obtained.</summary>
    public string Payload { get; set; } = string.Empty;

    /// <summary>Catalog definition for this power-up.</summary>
    public PowerUpDefinition Definition => PowerUpCatalog.Find(Type);

    /// <summary>Player-facing name.</summary>
    public string Name => Definition.Name;

    /// <summary>Player-facing tier label.</summary>
    public string TierLabel => PowerUpDefinition.TierLabel(Tier);

    /// <summary>Player-facing payload description, or empty when none.</summary>
    public string PayloadDescription => PowerUpPayloads.Describe(Type, Payload);

    /// <summary>Name with tier and payload for compact display.</summary>
    public string DisplayName => string.IsNullOrEmpty(PayloadDescription)
        ? $"{Name} ({TierLabel})"
        : $"{Name} ({TierLabel}) — {PayloadDescription}";
}

/// <summary>
/// A targeted power-up waiting for the player to click a valid component.
/// Pending targeting is transient and never saved.
/// </summary>
public sealed record PendingPowerUpActivation(int OwnedIndex, PowerUpItem Item)
{
    /// <summary>The power-up definition being targeted.</summary>
    public PowerUpDefinition Definition => Item.Definition;

    /// <summary>The component type id that must be clicked.</summary>
    public string TargetComponentTypeId => Item.Definition.TargetComponentTypeId ?? string.Empty;
}

/// <summary>
/// Power-up instance generation with rolled payloads.
/// </summary>
public static class PowerUpFactory
{
    /// <summary>Creates a power-up with a freshly rolled payload.</summary>
    /// <param name="type">Power-up kind to create.</param>
    /// <param name="tier">Small or big tier.</param>
    /// <param name="rng">Optional random source used for payload rolls.</param>
    /// <returns>The generated power-up item.</returns>
    public static PowerUpItem Create(PowerUpType type, PowerUpTier tier, Random? rng = null)
    {
        var definition = PowerUpCatalog.Find(type);
        rng ??= Random.Shared;
        var payload = string.Empty;

        switch (type)
        {
            case PowerUpType.StableProduction:
                var sides = new int[4];
                do
                {
                    for (var index = 0; index < 4; index++) sides[index] = rng.Next(0, 5);
                } while (sides[0] + sides[1] + sides[2] + sides[3] == 0);

                var nucleus = rng.Next(1, 100);
                payload = PowerUpPayloads.EncodeStableBlueprint(
                    new Atom(sides[0], sides[1], sides[2], sides[3], nucleus));
                break;
            case PowerUpType.SideOdds:
                payload = PowerUpPayloads.EncodeSideOdds(rng.Next(0, 4), rng.Next(1, 5));
                break;
        }

        return new PowerUpItem
        {
            Type = definition.Type,
            Tier = tier,
            Payload = payload
        };
    }
}

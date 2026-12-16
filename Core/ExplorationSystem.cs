// File: ExplorationSystem.cs
// Purpose: Exploration system for map ruins, data samples, and discovery.
// Spec: Section 12 - Exploration (Milestone M12)
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents a discovery type found during exploration.
/// </summary>
public enum DiscoveryType
{
    /// <summary>
    /// Data sample from ruins.
    /// </summary>
    DataSample,

    /// <summary>
    /// Artifact or relic.
    /// </summary>
    Artifact,

    /// <summary>
    /// Resource deposit.
    /// </summary>
    ResourceDeposit,

    /// <summary>
    /// Ancient technology piece.
    /// </summary>
    AncientTech,

    /// <summary>
    /// Rare creature component.
    /// </summary>
    RareComponent
}

/// <summary>
/// Represents a location on the exploration map.
/// </summary>
public enum ExplorationLocation
{
    /// <summary>
    /// Ruins of ancient civilization.
    /// </summary>
    Ruins,

    /// <summary>
    /// Crater site.
    /// </summary>
    Crater,

    /// <summary>
    /// Cave system.
    /// </summary>
    Cave,

    /// <summary>
    /// Abandoned settlement.
    /// </summary>
    Settlement,

    /// <summary>
    /// Energy anomaly.
    /// </summary>
    Anomaly
}

/// <summary>
/// Represents a discovery result from exploration.
/// </summary>
public class DiscoveryResult
{
    /// <summary>
    /// The type of discovery.
    /// </summary>
    public DiscoveryType Type { get; }

    /// <summary>
    /// The value/reward of the discovery.
    /// </summary>
    public int Value { get; }

    /// <summary>
    /// Additional data or description.
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// Creates a new DiscoveryResult.
    /// </summary>
    /// <param "type">The type of discovery.</param>
    /// <param "value">The value/reward.</param>
    /// <param "description">Additional description.</param>
    public DiscoveryResult(DiscoveryType type, int value, string description)
    {
        Type = type;
        Value = value;
        Description = description;
    }
}

/// <summary>
/// Exploration system that generates random discoveries on the map.
/// Spec: Section 12 - Exploration
/// Milestone M12: Exploration
/// Part of: Elemental Synthesis - Game Specification
/// </summary>
public static class ExplorationSystem
{
    /// <summary>
    /// Possible discoveries at ruins locations.
    /// </summary>
    private static readonly List<DiscoveryResult> RuinsDiscoveries = new()
    {
        new DiscoveryResult(DiscoveryType.DataSample, 50, "Ancient data crystal containing blueprint fragments"),
        new DiscoveryResult(DiscoveryType.Artifact, 100, "Relic of unknown origin - increases component tier by 1"),
        new DiscoveryResult(DiscoveryType.ResourceDeposit, 75, "Mineral deposit - adds 5 atoms to inventory"),
        new DiscoveryResult(DiscoveryType.AncientTech, 150, "Ancient technology - unlocks a random tech tree node"),
        new DiscoveryResult(DiscoveryType.RareComponent, 200, "Rare component blueprint - choose any component type")
    };

    /// <summary>
    /// Possible discoveries at crater locations.
    /// </summary>
    private static readonly List<DiscoveryResult> CraterDiscoveries = new()
    {
        new DiscoveryResult(DiscoveryType.DataSample, 40, "Impact data sample - minor blueprint fragment"),
        new DiscoveryResult(DiscoveryType.ResourceDeposit, 60, "Crater minerals - adds 3 atoms"),
        new DiscoveryResult(DiscoveryType.DataSample, 80, "Deep impact data - significant blueprint fragment")
    };

    /// <summary>
    /// Possible discoveries at cave locations.
    /// </summary>
    private static readonly List<DiscoveryResult> CaveDiscoveries = new()
    {
        new DiscoveryResult(DiscoveryType.Artifact, 90, "Ancient cave painting - aesthetic component decoration"),
        new DiscoveryResult(DiscoveryType.RareComponent, 180, "Rare biological sample - unique component effect"),
        new DiscoveryResult(DiscoveryType.DataSample, 55, "Underground data cache - minor blueprint")
    };

    /// <summary>
    /// Possible discoveries at settlement locations.
    /// </summary>
    private static readonly List<DiscoveryResult> SettlementDiscoveries = new()
    {
        new DiscoveryResult(DiscoveryType.DataSample, 30, "Trade route data - minor blueprint"),
        new DiscoveryResult(DiscoveryType.Artifact, 120, "Settlement relic - component tier upgrade"),
        new DiscoveryResult(DiscoveryType.ResourceDeposit, 95, "Settlement stores - adds 5 atoms")
    };

    /// <summary>
    /// Possible discoveries at anomaly locations.
    /// </summary>
    private static readonly List<DiscoveryResult> AnomalyDiscoveries = new()
    {
        new DiscoveryResult(DiscoveryType.AncientTech, 200, "Energy anomaly - unlock 2 tech nodes"),
        new DiscoveryResult(DiscoveryType.RareComponent, 250, "Unstable anomaly - random effect, risk included"),
        new DiscoveryResult(DiscoveryType.DataSample, 100, "Anomalous readings - blueprint fragment")
    };

    /// <summary>
    /// Generates a discovery at the specified location.
    /// </summary>
    /// <param "location">The exploration location.</param>
    /// <returns>A DiscoveryResult if successful, null if no discoveries defined.</returns>
    public static DiscoveryResult? GetDiscovery(ExplorationLocation location)
    {
        List<DiscoveryResult> discoveries = location switch
        {
            ExplorationLocation.Ruins => RuinsDiscoveries,
            ExplorationLocation.Crater => CraterDiscoveries,
            ExplorationLocation.Cave => CaveDiscoveries,
            ExplorationLocation.Settlement => SettlementDiscoveries,
            ExplorationLocation.Anomaly => AnomalyDiscoveries,
            _ => null
        };

        if (discoveries == null || discoveries.Count == 0)
        {
            return null;
        }

        // Random selection from available discoveries
        var random = new Random();
        int index = random.Next(discoveries.Count);
        return discoveries[index];
    }

    /// <summary>
    /// Generates a random discovery across all locations.
    /// </summary>
    /// <returns>A DiscoveryResult, or null if no locations defined.</returns>
    public static DiscoveryResult? GetRandomDiscovery()
    {
        var locations = new ExplorationLocation[]
        {
            ExplorationLocation.Ruins,
            ExplorationLocation.Crater,
            ExplorationLocation.Cave,
            ExplorationLocation.Settlement,
            ExplorationLocation.Anomaly
        };

        var random = new Random();
        ExplorationLocation location = locations[random.Next(locations.Length)];
        return GetDiscovery(location);
    }

    /// <summary>
    /// Gets the probability weight for a location (for weighted random selection).
    /// </summary>
    /// <param "location">The exploration location.</param>
    /// <returns>Weight value, or 0 if not defined.</returns>
    public static int GetLocationWeight(ExplorationLocation location)
    {
        return location switch
        {
            ExplorationLocation.Ruins => 10,
            ExplorationLocation.Crater => 8,
            ExplorationLocation.Cave => 7,
            ExplorationLocation.Settlement => 6,
            ExplorationLocation.Anomaly => 5,
            _ => 0
        };
    }
}
// File: ExplorationTests.cs
// Purpose: Unit tests for the ExplorationSystem.
// Spec: Section 6.2 - Exploration, Section 12 - Milestones (M12)
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ExplorationTests
{
    [Test]
    public void ExplorationSystem_GetDiscovery_Ruins_ReturnsDiscovery()
    {
        var result = ExplorationSystem.GetDiscovery(ExplorationLocation.Ruins);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.Value, Is.GreaterThan(0));
        Assert.That(result.Description, Is.Not.Empty);
    }

    [Test]
    public void ExplorationSystem_GetDiscovery_Crater_ReturnsDiscovery()
    {
        var result = ExplorationSystem.GetDiscovery(ExplorationLocation.Crater);

        Assert.That(result, Is.Not.Null);
    }

    [Test]
    public void ExplorationSystem_GetDiscovery_Cave_ReturnsDiscovery()
    {
        var result = ExplorationSystem.GetDiscovery(ExplorationLocation.Cave);

        Assert.That(result, Is.Not.Null);
    }

    [Test]
    public void ExplorationSystem_GetDiscovery_Settlement_ReturnsDiscovery()
    {
        var result = ExplorationSystem.GetDiscovery(ExplorationLocation.Settlement);

        Assert.That(result, Is.Not.Null);
    }

    [Test]
    public void ExplorationSystem_GetDiscovery_Anomaly_ReturnsDiscovery()
    {
        var result = ExplorationSystem.GetDiscovery(ExplorationLocation.Anomaly);

        Assert.That(result, Is.Not.Null);
    }

    [Test]
    public void ExplorationSystem_GetRandomDiscovery_ReturnsDiscovery()
    {
        var result = ExplorationSystem.GetRandomDiscovery();

        Assert.That(result, Is.Not.Null);
    }

    [Test]
    public void ExplorationSystem_GetLocationWeight_ReturnsPositiveWeight()
    {
        var weight = ExplorationSystem.GetLocationWeight(ExplorationLocation.Ruins);

        Assert.That(weight, Is.GreaterThan(0));
    }

    [Test]
    public void ExplorationSystem_GetLocationWeight_RuinsHasHighestWeight()
    {
        var ruins = ExplorationSystem.GetLocationWeight(ExplorationLocation.Ruins);
        var anomaly = ExplorationSystem.GetLocationWeight(ExplorationLocation.Anomaly);

        Assert.That(ruins, Is.GreaterThan(anomaly));
    }

    [Test]
    public void DiscoveryType_Enum_HasFiveValues()
    {
        var values = System.Enum.GetValues(typeof(DiscoveryType));
        Assert.That(values.Length, Is.EqualTo(5));
    }

    [Test]
    public void ExplorationLocation_Enum_HasFiveValues()
    {
        var values = System.Enum.GetValues(typeof(ExplorationLocation));
        Assert.That(values.Length, Is.EqualTo(5));
    }
}

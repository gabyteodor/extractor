// File: GameStateServiceTests.cs
// Purpose: Unit tests for the Application layer GameStateService.
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class GameStateServiceTests
{
    [Test]
    public void GameStateService_Default_HasZeroMoneyAndAtoms()
    {
        var state = new GameStateService();

        Assert.That(state.Money, Is.EqualTo(0));
        Assert.That(state.Atoms, Is.EqualTo(0));
        Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(0));
        Assert.That(state.Grid.Count, Is.EqualTo(0));
        Assert.That(state.StoredAtomCount, Is.EqualTo(0));
    }

    [Test]
    public void TryConfigureCompoundFilter_NumberFilter_SetsCondition()
    {
        var state = new GameStateService();
        var filter = new CompoundNumberFilter((0, 0));
        state.Grid.TryPlace(filter);

        var success = state.TryConfigureCompoundFilter((0, 0), "exact", 42, out var error);

        Assert.That(success, Is.True);
        Assert.That(error, Is.Null);
        Assert.That(filter.Mode, Is.EqualTo("exact"));
        Assert.That(filter.Value, Is.EqualTo(42));
    }

    [Test]
    public void TryConfigureCompoundFilter_BoundFilter_AcceptsValueAboveFour()
    {
        var state = new GameStateService();
        var filter = new CompoundBoundFilter((0, 0));
        state.Grid.TryPlace(filter);

        var success = state.TryConfigureCompoundFilter((0, 0), "more", 9, out _);

        Assert.That(success, Is.True);
        Assert.That(filter.Mode, Is.EqualTo("more"));
        Assert.That(filter.Value, Is.EqualTo(9));
    }

    [Test]
    public void TryConfigureCompoundFilter_BoundFilter_ClampsValueToMaximum()
    {
        var state = new GameStateService();
        var filter = new CompoundBoundFilter((0, 0));
        state.Grid.TryPlace(filter);

        var success = state.TryConfigureCompoundFilter((0, 0), "exact", CompoundBoundFilter.MaximumValue + 1, out _);

        Assert.That(success, Is.True);
        Assert.That(filter.Value, Is.EqualTo(CompoundBoundFilter.MaximumValue));
    }

    [Test]
    public void TryConfigureCompoundFilter_ShapeFilter_ReturnsFalse()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new CompoundShapeFilter((0, 0)));

        var success = state.TryConfigureCompoundFilter((0, 0), "exact", 1, out var error);

        Assert.That(success, Is.False);
        Assert.That(error, Is.Not.Null);
    }

    [Test]
    public void TryConfigureCompoundShapeFilter_SetsModeAndSkeleton()
    {
        var state = new GameStateService();
        var filter = new CompoundShapeFilter((0, 0));
        state.Grid.TryPlace(filter);

        var links = new[]
        {
            new ShapeLink((0, 0), (1, 0), 3),
            new ShapeLink((1, 0), (1, 1))
        };
        var success = state.TryConfigureCompoundShapeFilter((0, 0), CompoundShapeFilter.ContainsMode, links, out var error);

        Assert.That(success, Is.True);
        Assert.That(error, Is.Null);
        Assert.That(filter.MatchMode, Is.EqualTo(CompoundShapeFilter.ContainsMode));
        Assert.That(filter.Links, Has.Count.EqualTo(2));
        Assert.That(filter.Links[0].Strength, Is.EqualTo(3));
        Assert.That(filter.Links[1].Strength, Is.EqualTo(ShapeLink.AnyStrength));
    }

    [Test]
    public void TryUpgradeCompoundFilterTime_WithMoney_IncreasesLevelAndAppliesToFilters()
    {
        var state = new GameStateService { Money = 100 };
        var filter = new CompoundLengthFilter((0, 0));
        state.Grid.TryPlace(filter);

        var success = state.TryUpgradeCompoundFilterTime(out var error);

        Assert.That(success, Is.True);
        Assert.That(error, Is.Null);
        Assert.That(state.Money, Is.EqualTo(50));
        Assert.That(state.TechTree.GetNode("cf_time_reduction")!.CurrentLevel, Is.EqualTo(1));
        Assert.That(filter.TimeReductionLevel, Is.EqualTo(1));
    }

    [Test]
    public void TryUpgradeCompoundFilterTime_AtMaximumLevel_ReturnsFalse()
    {
        var state = new GameStateService { Money = double.MaxValue };
        var node = state.TechTree.GetNode("cf_time_reduction")!;
        node.CurrentLevel = node.MaxLevel;

        var success = state.TryUpgradeCompoundFilterTime(out var error);

        Assert.That(success, Is.False);
        Assert.That(error, Does.Contain("maximum level"));
        Assert.That(node.CurrentLevel, Is.EqualTo(node.MaxLevel));
    }

    [Test]
    public void TryUpgradeElectronFilterTime_AtMaximumLevel_ReturnsFalse()
    {
        var state = new GameStateService { Money = double.MaxValue };
        var node = state.TechTree.GetNode("ef_time_reduction")!;
        node.CurrentLevel = node.MaxLevel;

        var success = state.TryUpgradeElectronFilterTime(out var error);

        Assert.That(success, Is.False);
        Assert.That(error, Does.Contain("maximum level"));
        Assert.That(node.CurrentLevel, Is.EqualTo(node.MaxLevel));
    }
}

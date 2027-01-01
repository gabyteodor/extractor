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
    public void Advance_PartialMatch_RecordsCompoundInCodex()
    {
        var win = Chain(4);
        var state = new GameStateService(winCondition: new WinCondition { TargetCompound = win });
        var container = new MatterContainer((0, 0));
        var partial = Subchain(win, 3);
        container.TryAdd(partial);
        state.Grid.TryPlace(container);
        state.Grid.TryPlace(new PatternMatch((1, 0)));
        state.AddConnector(new Connector(
            (0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0));

        state.Advance(PatternMatch.BaseProcessingTimeSeconds + 0.1);

        var entries = state.GetCodexEntries();
        Assert.That(entries, Has.Count.EqualTo(1));
        Assert.That(entries[0].Compound.SameAs(partial), Is.True);
        Assert.That(entries[0].FoundCount, Is.EqualTo(1));
    }

    [Test]
    public void Advance_PatternInsightActive_ScansInFiveSecondsAndRecordsCodex()
    {
        var win = Chain(4);
        var state = new GameStateService(winCondition: new WinCondition { TargetCompound = win });
        var container = new MatterContainer((0, 0));
        container.TryAdd(Subchain(win, 3));
        state.Grid.TryPlace(container);
        state.Grid.TryPlace(new PatternMatch((1, 0)));
        state.AddConnector(new Connector(
            (0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0));
        state.PowerUps.Owned.Add(new PowerUpItem
        {
            Type = PowerUpType.PatternInsight,
            Tier = PowerUpTier.Small
        });
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);

        state.Advance(5.1);

        Assert.That(state.GetCodexEntries(), Has.Count.EqualTo(1));
    }

    [Test]
    public void Advance_PartialMatchWithoutPatternInsight_NotRecordedAfterFiveSeconds()
    {
        var win = Chain(4);
        var state = new GameStateService(winCondition: new WinCondition { TargetCompound = win });
        var container = new MatterContainer((0, 0));
        container.TryAdd(Subchain(win, 3));
        state.Grid.TryPlace(container);
        state.Grid.TryPlace(new PatternMatch((1, 0)));
        state.AddConnector(new Connector(
            (0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0));

        state.Advance(5.1);

        Assert.That(state.GetCodexEntries(), Is.Empty);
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

    private static Compound Chain(int length)
    {
        var compound = new Compound("*-*");
        for (var index = 0; index < length; index++)
        {
            var right = index < length - 1 ? 1 : 0;
            var left = index > 0 ? 1 : 0;
            compound.Atoms.Add(new PositionedAtom(new Atom(0, right, 0, left, 1), index, 0));
            if (index > 0)
                compound.Bonds.Add(new CompoundBond((index - 1, 0), (index, 0), 1));
        }
        return compound;
    }

    private static Compound Subchain(Compound target, int atomCount)
    {
        var included = target.Atoms.Take(atomCount).ToList();
        var compound = new Compound(target.Notation);
        foreach (var atom in included)
        {
            compound.Atoms.Add(new PositionedAtom(
                new Atom(atom.Atom.Top, atom.Atom.Right, atom.Atom.Bottom, atom.Atom.Left,
                    atom.Atom.NucleusNumber),
                atom.X, atom.Y));
        }

        foreach (var bond in target.Bonds)
        {
            if (included.Any(a => (a.X, a.Y) == bond.From) && included.Any(a => (a.X, a.Y) == bond.To))
                compound.Bonds.Add(new CompoundBond(bond.From, bond.To, bond.Strength));
        }

        return compound;
    }
}

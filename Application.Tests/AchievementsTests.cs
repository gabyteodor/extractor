// File: AchievementsTests.cs
// Purpose: Unit/integration tests for achievement conditions, claims and persistence.
// Spec: Section 27 - Achievements
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class AchievementsTests
{
    [Test]
    public void Advance_ContainerBecomesFull_UnlocksFillContainer()
    {
        var state = new GameStateService();
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(1, 0, 0, 0, 1)));
        var target = new MatterContainer((2, 0), capacity: 1);
        state.Grid.TryPlace(source);
        state.Grid.TryPlace(target);
        state.AddConnector(new Connector(
            (0, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0));

        state.Advance(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(target.IsFull, Is.True);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.FillContainer), Is.True);
            Assert.That(state.IsAchievementClaimed(AchievementIds.FillContainer), Is.False);
        });
    }

    [Test]
    public void Advance_ContainerAlreadyFullFromSave_DoesNotUnlockFillContainer()
    {
        var source = new GameStateService { Money = 250_000 };
        var container = new MatterContainer((1, 0), capacity: 100);
        for (var index = 0; index < 100; index++)
            container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 1)));
        source.Grid.TryPlace(container);

        var save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(source.CaptureSave()))!;
        var restored = new GameStateService();
        Assert.That(restored.TryRestoreSave(save), Is.True);

        restored.Advance(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(restored.IsAchievementUnlocked(AchievementIds.FillContainer), Is.False);
            Assert.That(restored.IsAchievementUnlocked(AchievementIds.Wealthy), Is.False);
            Assert.That(restored.IsAchievementUnlocked(AchievementIds.Stockpile), Is.False);
            Assert.That(restored.IsAchievementUnlocked(AchievementIds.CreateCompound), Is.False);
        });
    }

    [Test]
    public void Advance_AtomicFuserProducesCompound_UnlocksCreateCompound()
    {
        var state = new GameStateService();
        AddAtomicFuserNetwork(
            state,
            new Atom(1, 1, 0, 0, 1),
            new Atom(0, 0, 0, 1, 1));

        state.Advance(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(state.IsAchievementUnlocked(AchievementIds.CreateCompound), Is.True);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.InertCompound), Is.False);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.CreateCycle), Is.False);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.LargeCompound), Is.False);
        });
    }

    [Test]
    public void Advance_AtomicFuserProducesInertCompound_UnlocksInertCompound()
    {
        var state = new GameStateService();
        AddAtomicFuserNetwork(
            state,
            new Atom(0, 1, 0, 0, 1),
            new Atom(0, 0, 0, 1, 1));

        state.Advance(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(state.IsAchievementUnlocked(AchievementIds.CreateCompound), Is.True);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.InertCompound), Is.True);
        });
    }

    [Test]
    public void Advance_LinkEnhancerClosesSquare_UnlocksCycleAndSquare()
    {
        var state = new GameStateService();
        AddSourcedProcessor(state, BuildSquareWithMissingLink(), new LinkEnhancer((2, 0)));

        state.Advance(LinkEnhancer.BaseProcessingTimeSeconds + 0.1);

        Assert.Multiple(() =>
        {
            Assert.That(state.IsAchievementUnlocked(AchievementIds.CreateCompound), Is.True);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.CreateCycle), Is.True);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.SquareCompound), Is.True);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.LargeCompound), Is.False);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.InertCompound), Is.False);
        });
    }

    [Test]
    public void Advance_CompoundFuserProducesFiveAtomCompound_UnlocksLargeCompound()
    {
        var state = new GameStateService();
        var sourceA = new MatterContainer((0, 0));
        sourceA.TryAdd(BuildFusionChainThreeAtoms());
        var sourceB = new MatterContainer((0, 2));
        sourceB.TryAdd(BuildFusionChainTwoAtoms());
        state.Grid.TryPlace(sourceA);
        state.Grid.TryPlace(sourceB);
        state.Grid.TryPlace(new CompoundFuser((2, 0)));
        state.AddConnector(new Connector(
            (0, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0));
        state.AddConnector(new Connector(
            (0, 2), PortSide.Right, (2, 0), PortSide.Top, Array.Empty<(int X, int Y)>(), 1));

        state.Advance(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(state.IsAchievementUnlocked(AchievementIds.CreateCompound), Is.True);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.LargeCompound), Is.True);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.CreateCycle), Is.False);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.InertCompound), Is.False);
        });
    }

    [Test]
    public void Advance_CodexPartialMatch_UnlocksFirstCodex()
    {
        var win = Chain(4);
        var state = new GameStateService(winCondition: new WinCondition { TargetCompound = win });
        var container = new MatterContainer((0, 0));
        container.TryAdd(Subchain(win, 3));
        state.Grid.TryPlace(container);
        state.Grid.TryPlace(new PatternMatch((1, 0)));
        state.AddConnector(new Connector(
            (0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0));

        state.Advance(PatternMatch.BaseProcessingTimeSeconds + 0.1);

        Assert.That(state.IsAchievementUnlocked(AchievementIds.FirstCodex), Is.True);
    }

    [Test]
    public void TryExploreAtlasNode_TenNodes_UnlocksAtlasExplorer()
    {
        var state = new GameStateService { Money = 1_000_000 };
        for (var x = 1; x <= 9; x++)
        {
            state.Atlas.GetNode(x, 0)!.Prize = new AtlasPrize { Type = AtlasPrizeType.Money };
            Assert.That(state.TryExploreAtlasNode((x, 0), out _, out _, out var error), Is.True, error);
        }

        Assert.That(state.IsAchievementUnlocked(AchievementIds.AtlasExplorer), Is.False);
        Assert.That(state.GetAchievementProgress(AchievementIds.AtlasExplorer), Is.EqualTo(9));

        state.Atlas.GetNode(10, 0)!.Prize = new AtlasPrize { Type = AtlasPrizeType.Money };
        Assert.That(state.TryExploreAtlasNode((10, 0), out _, out _, out var lastError), Is.True, lastError);

        Assert.That(state.IsAchievementUnlocked(AchievementIds.AtlasExplorer), Is.True);
    }

    [Test]
    public void TryExploreAtlasNode_MythicNode_UnlocksMythicExplorer()
    {
        var state = new GameStateService { Money = 1000 };
        var node = state.Atlas.GetNode(1, 0)!;
        node.Rarity = AtlasRarity.Mythic;
        node.Prize = new AtlasPrize { Type = AtlasPrizeType.Money };

        Assert.That(state.TryExploreAtlasNode((1, 0), out _, out _, out var error), Is.True, error);

        Assert.That(state.IsAchievementUnlocked(AchievementIds.MythicExplorer), Is.True);
    }

    [Test]
    public void TryActivatePowerUp_UnlocksFirstPowerUp()
    {
        var state = new GameStateService();
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.Useless, Tier = PowerUpTier.Small });

        Assert.That(state.TryActivatePowerUp(0, out var requiresTarget, out _), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(requiresTarget, Is.False);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.FirstPowerUp), Is.True);
        });
    }

    [Test]
    public void TrySelectPowerUpTarget_UnlocksFirstPowerUpWhenConsumed()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new AtomProducer((1, 2)));
        state.PowerUps.Owned.Add(new PowerUpItem
        {
            Type = PowerUpType.StableProduction,
            Tier = PowerUpTier.Small,
            Payload = PowerUpPayloads.EncodeStableBlueprint(new Atom(1, 0, 0, 0, 7))
        });
        Assert.That(state.TryActivatePowerUp(0, out var requiresTarget, out _), Is.True);
        Assert.That(requiresTarget, Is.True);
        Assert.That(state.IsAchievementUnlocked(AchievementIds.FirstPowerUp), Is.False);

        Assert.That(state.TrySelectPowerUpTarget(1, 2, out var error), Is.True, error);

        Assert.That(state.IsAchievementUnlocked(AchievementIds.FirstPowerUp), Is.True);
    }

    [Test]
    public async Task CreateSchematicHandler_Success_UnlocksFirstSchematic()
    {
        var state = new GameStateService();
        state.TechTree.GetNode(TechTree.SchematixId)!.IsPurchased = true;
        var market = new SchematicMarket();
        var handler = new CreateSchematicHandler(state, market);

        var response = await handler.Handle(new CreateSchematicCommand(
            "Emitter line",
            250,
            "seller-1",
            new[] { new BlueprintComponent(new ElectronEmitter((0, 0)), 0, 0) },
            Array.Empty<BlueprintConnector>()), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True, response.Error);
            Assert.That(state.IsAchievementUnlocked(AchievementIds.FirstSchematic), Is.True);
        });
    }

    [Test]
    public void CreditSchematicEarnings_UnlocksFirstMarketSale()
    {
        var state = new GameStateService();

        state.CreditSchematicEarnings(500);

        Assert.Multiple(() =>
        {
            Assert.That(state.Money, Is.EqualTo(500));
            Assert.That(state.IsAchievementUnlocked(AchievementIds.FirstMarketSale), Is.True);
        });
    }

    [Test]
    public void Advance_MoneyThreshold_UnlocksWealthy()
    {
        var state = new GameStateService { Money = 100_000 };

        state.Advance(0);

        Assert.That(state.IsAchievementUnlocked(AchievementIds.Wealthy), Is.True);
    }

    [Test]
    public void Advance_StoredItemsThreshold_UnlocksStockpile()
    {
        var state = new GameStateService();
        var container = new MatterContainer((0, 0), capacity: 100);
        for (var index = 0; index < 100; index++)
            container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 1)));
        state.Grid.TryPlace(container);

        state.Advance(0);

        Assert.That(state.IsAchievementUnlocked(AchievementIds.Stockpile), Is.True);
    }

    [Test]
    public void TryClaimAchievement_Locked_FailsWithoutChanges()
    {
        var state = new GameStateService();

        var claimed = state.TryClaimAchievement(
            AchievementIds.FillContainer,
            out var money,
            out var granted,
            out var queued,
            out var error);

        Assert.Multiple(() =>
        {
            Assert.That(claimed, Is.False);
            Assert.That(error, Does.Contain("not unlocked"));
            Assert.That(money, Is.Zero);
            Assert.That(granted, Is.Empty);
            Assert.That(queued, Is.Empty);
            Assert.That(state.Money, Is.Zero);
            Assert.That(state.Inventory.CurrentSlots, Is.Zero);
        });
    }

    [Test]
    public void TryClaimAchievement_Unlocked_CreditsMoneyAndInventoryComponentsOnce()
    {
        var state = new GameStateService();
        state.Achievements.Unlock(AchievementIds.FillContainer);

        var claimed = state.TryClaimAchievement(
            AchievementIds.FillContainer,
            out var money,
            out var granted,
            out var queued,
            out var error);

        Assert.Multiple(() =>
        {
            Assert.That(claimed, Is.True, error);
            Assert.That(money, Is.EqualTo(10_000));
            Assert.That(granted, Is.EqualTo(new[] { "EE", "CS" }));
            Assert.That(queued, Is.Empty);
            Assert.That(state.Money, Is.EqualTo(10_000));
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(2));
            Assert.That(state.Inventory.GetComponent(0), Is.InstanceOf<ElectronEmitter>());
            Assert.That(state.Inventory.GetComponent(1), Is.InstanceOf<CoreStabilizer>());
            Assert.That(state.IsAchievementClaimed(AchievementIds.FillContainer), Is.True);
        });

        var secondClaim = state.TryClaimAchievement(
            AchievementIds.FillContainer,
            out var secondMoney,
            out _,
            out _,
            out var secondError);

        Assert.Multiple(() =>
        {
            Assert.That(secondClaim, Is.False);
            Assert.That(secondError, Does.Contain("already been claimed"));
            Assert.That(secondMoney, Is.Zero);
            Assert.That(state.Money, Is.EqualTo(10_000));
        });
    }

    [Test]
    public void TryClaimAchievement_FullInventory_QueuesComponentsUntilSlotFrees()
    {
        var state = new GameStateService();
        for (var index = 0; index < 10; index++)
            state.Inventory.AddComponent(new RotatorComponent((index, 0)));
        state.Achievements.Unlock(AchievementIds.FillContainer);

        var claimed = state.TryClaimAchievement(
            AchievementIds.FillContainer,
            out var money,
            out var granted,
            out var queued,
            out var error);

        Assert.Multiple(() =>
        {
            Assert.That(claimed, Is.True, error);
            Assert.That(money, Is.EqualTo(10_000));
            Assert.That(granted, Is.Empty);
            Assert.That(queued, Is.EqualTo(new[] { "EE", "CS" }));
            Assert.That(state.PendingAtlasRewardCount, Is.EqualTo(2));
        });

        Assert.That(state.TryRestoreComponent(
            0,
            out _,
            out _,
            out _,
            out var restoreError), Is.True, restoreError);
        Assert.Multiple(() =>
        {
            Assert.That(state.PendingAtlasRewardCount, Is.EqualTo(1));
            Assert.That(state.Inventory.GetComponent(0), Is.InstanceOf<ElectronEmitter>());
        });

        Assert.That(state.TryRestoreComponent(
            1,
            out _,
            out _,
            out _,
            out var secondRestoreError), Is.True, secondRestoreError);
        Assert.Multiple(() =>
        {
            Assert.That(state.PendingAtlasRewardCount, Is.Zero);
            Assert.That(state.Inventory.GetComponent(1), Is.InstanceOf<CoreStabilizer>());
        });
    }

    [Test]
    public async Task ClaimAchievementHandler_Success_ReturnsRewardAndClaims()
    {
        var state = new GameStateService();
        state.Achievements.Unlock(AchievementIds.CreateCompound);
        var handler = new ClaimAchievementHandler(state);

        var response = await handler.Handle(
            new ClaimAchievementCommand(AchievementIds.CreateCompound), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True, response.Error);
            Assert.That(response.MoneyAwarded, Is.EqualTo(10_000));
            Assert.That(response.ComponentsGranted, Is.EqualTo(new[] { "CF" }));
            Assert.That(response.ComponentsQueued, Is.Empty);
            Assert.That(state.IsAchievementClaimed(AchievementIds.CreateCompound), Is.True);
        });
    }

    [Test]
    public void CaptureSave_RestoreSave_PreservesAchievements()
    {
        var state = new GameStateService();
        state.Achievements.Unlock(AchievementIds.CreateCycle);
        state.Achievements.MarkClaimed(AchievementIds.CreateCycle);
        state.Achievements.RecordProgress(AchievementIds.AtlasExplorer, 3);

        var save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(state.CaptureSave()))!;
        var restored = new GameStateService();

        Assert.That(restored.TryRestoreSave(save), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(restored.IsAchievementUnlocked(AchievementIds.CreateCycle), Is.True);
            Assert.That(restored.IsAchievementClaimed(AchievementIds.CreateCycle), Is.True);
            Assert.That(restored.GetAchievementProgress(AchievementIds.AtlasExplorer), Is.EqualTo(3));
        });
    }

    [Test]
    public void TryRestoreSave_LegacySaveWithoutAchievements_StartsEmpty()
    {
        var state = new GameStateService();
        state.Achievements.Unlock(AchievementIds.FillContainer);

        Assert.That(state.TryRestoreSave(new GameSaveData()), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(state.IsAchievementUnlocked(AchievementIds.FillContainer), Is.False);
            Assert.That(state.IsAchievementClaimed(AchievementIds.FillContainer), Is.False);
            Assert.That(state.Achievements.UnlockedIds, Is.Empty);
        });
    }

    private static void AddAtomicFuserNetwork(GameStateService state, Atom first, Atom second)
    {
        var source1 = new MatterContainer((0, 0));
        source1.TryAdd(new Compound(first));
        var source2 = new MatterContainer((2, 2));
        source2.TryAdd(new Compound(second));
        state.Grid.TryPlace(source1);
        state.Grid.TryPlace(source2);
        state.Grid.TryPlace(new AtomicFuser((2, 0)));
        state.AddConnector(new Connector(
            (0, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0));
        state.AddConnector(new Connector(
            (2, 2), PortSide.Bottom, (2, 0), PortSide.Top, Array.Empty<(int X, int Y)>(), 1));
    }

    private static void AddSourcedProcessor(GameStateService state, Compound input, Component processor)
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(input);
        state.Grid.TryPlace(source);
        state.Grid.TryPlace(processor);
        state.AddConnector(new Connector(
            (0, 0), PortSide.Right, processor.Position, PortSide.Left, Array.Empty<(int X, int Y)>(), 0));
    }

    private static Compound BuildSquareWithMissingLink()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 0, 1, 1), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, 1), 1, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, 1), 1, 1));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 1), 0, 1));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        compound.Bonds.Add(new CompoundBond((1, 0), (1, 1), 1));
        compound.Bonds.Add(new CompoundBond((1, 1), (0, 1), 1));
        return compound;
    }

    private static Compound BuildFusionChainThreeAtoms()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 1), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, 1), 1, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 1), 2, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        compound.Bonds.Add(new CompoundBond((1, 0), (2, 0), 1));
        return compound;
    }

    private static Compound BuildFusionChainTwoAtoms()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 1), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, 1), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        return compound;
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

// File: AtlasHandlerTests.cs
// Purpose: Unit tests for atlas exploration through the command handler and its persistence.
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Core;
using System.Threading;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class AtlasHandlerTests
{
    [Test]
    public async Task ExploreAtlasNodeHandler_NeighborOfOrigin_ExploresAndChargesCost()
    {
        var gameState = new GameStateService { Money = 1000 };
        var handler = new ExploreAtlasNodeHandler(gameState);

        var response = await handler.Handle(new ExploreAtlasNodeCommand(1, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.Cost, Is.EqualTo(100));
        Assert.That(gameState.Atlas.IsExplored(1, 0), Is.True);

        var prize = gameState.Atlas.GetNode(1, 0)!.Prize!;
        var expectedMoney = 1000 - 100 + (prize.Type == AtlasPrizeType.Money ? prize.Money : 0);
        Assert.That(response.RemainingMoney, Is.EqualTo(expectedMoney));
        Assert.That(response.Prize, Is.EqualTo(prize.Describe()));
    }

    [Test]
    public async Task ExploreAtlasNodeHandler_NotEnoughMoney_FailsWithoutExploring()
    {
        var gameState = new GameStateService { Money = 50 };
        var handler = new ExploreAtlasNodeHandler(gameState);

        var response = await handler.Handle(new ExploreAtlasNodeCommand(1, 0), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Does.Contain("Not enough money"));
        Assert.That(gameState.Atlas.IsExplored(1, 0), Is.False);
        Assert.That(gameState.Money, Is.EqualTo(50));
    }

    [Test]
    public async Task ExploreAtlasNodeHandler_UnrevealedNode_Fails()
    {
        var gameState = new GameStateService { Money = 10000 };
        var handler = new ExploreAtlasNodeHandler(gameState);

        var response = await handler.Handle(new ExploreAtlasNodeCommand(20, 0), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Does.Contain("not been revealed"));
    }

    [Test]
    public async Task ExploreAtlasNodeHandler_AlreadyExplored_Fails()
    {
        var gameState = new GameStateService { Money = 10000 };
        var handler = new ExploreAtlasNodeHandler(gameState);

        var response = await handler.Handle(new ExploreAtlasNodeCommand(0, 0), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Does.Contain("already been explored"));
    }

    [Test]
    public async Task ExploreAtlasNodeHandler_PlaceholderPrize_GrantsNoExtraMoney()
    {
        var gameState = new GameStateService { Money = 1000 };
        gameState.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize { Type = AtlasPrizeType.PowerUp };
        var handler = new ExploreAtlasNodeHandler(gameState);

        var response = await handler.Handle(new ExploreAtlasNodeCommand(1, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(gameState.Money, Is.EqualTo(900));
        Assert.That(response.Prize, Does.Contain("Power-up"));
    }

    [Test]
    public async Task ExploreAtlasNodeHandler_MoneyPrize_AddsPrizeMoney()
    {
        var gameState = new GameStateService { Money = 1000 };
        gameState.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize { Type = AtlasPrizeType.Money, Money = 250 };
        var handler = new ExploreAtlasNodeHandler(gameState);

        var response = await handler.Handle(new ExploreAtlasNodeCommand(1, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(gameState.Money, Is.EqualTo(1150)); // 1000 - 100 + 250
    }

    [Test]
    public void TryExploreAtlasNode_ComponentPrize_AddsComponentToInventory()
    {
        var state = new GameStateService { Money = 1000 };
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Component,
            Detail = "ROT"
        };

        var explored = state.TryExploreAtlasNode((1, 0), out var cost, out var prize, out var error);

        Assert.That(explored, Is.True, error);
        Assert.Multiple(() =>
        {
            Assert.That(cost, Is.EqualTo(100));
            Assert.That(state.Money, Is.EqualTo(900));
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(1));
            Assert.That(state.Inventory.GetComponent(0), Is.InstanceOf<RotatorComponent>());
            Assert.That(state.Inventory.GetComponent(0)!.TypeId, Is.EqualTo("ROT"));
            Assert.That(state.Inventory.GetComponent(0)!.PurchasePrice, Is.Zero);
            Assert.That(prize!.Describe(), Is.EqualTo("Component: Rotator"));
            Assert.That(state.PendingAtlasRewardCount, Is.Zero);
        });
    }

    [Test]
    public void TryExploreAtlasNode_ComponentPrize_Container_UsesTechCapacityAndDisablesAlarms()
    {
        var state = new GameStateService { Money = 1000 };
        state.TechTree.GetNode("container_capacity")!.CurrentLevel = 1;
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Component,
            Detail = "CON"
        };

        var explored = state.TryExploreAtlasNode((1, 0), out _, out _, out var error);

        var container = state.Inventory.GetComponent(0) as MatterContainer;
        Assert.That(explored, Is.True, error);
        Assert.That(container, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(container!.Capacity, Is.EqualTo(60));
            Assert.That(container.AlarmsEnabled, Is.False);
        });
    }

    [Test]
    public void TryExploreAtlasNode_CompoundPrize_AddsContainerWithCompoundAndTechCapacity()
    {
        var state = new GameStateService { Money = 1000 };
        state.TechTree.GetNode("container_capacity")!.CurrentLevel = 2;
        var compound = Atlas.CreateRandomCompound(AtlasRarity.Mythic, new Random(5));
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Compound,
            Detail = CompoundFormalNotation.ToNotation(compound)
        };

        var explored = state.TryExploreAtlasNode((1, 0), out _, out var prize, out var error);

        var container = state.Inventory.GetComponent(0) as MatterContainer;
        Assert.That(explored, Is.True, error);
        Assert.That(container, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(container!.Capacity, Is.EqualTo(70));
            Assert.That(container.AlarmsEnabled, Is.False);
            Assert.That(container.Count, Is.EqualTo(1));
            Assert.That(container.Items[0].SameAs(compound), Is.True);
            Assert.That(state.Money, Is.EqualTo(900));
            Assert.That(prize!.Describe(), Does.StartWith("Compound:"));
        });
    }

    [Test]
    public void TryExploreAtlasNode_UpgradePrize_GrantsFreeTechLevelAndAppliesEffects()
    {
        var state = new GameStateService { Money = 1000 };
        var placedContainer = new MatterContainer((0, 0));
        state.Grid.TryPlace(placedContainer);
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Upgrade,
            Detail = "container_capacity"
        };

        var explored = state.TryExploreAtlasNode((1, 0), out _, out var prize, out var error);

        var node = state.TechTree.GetNode("container_capacity")!;
        Assert.That(explored, Is.True, error);
        Assert.Multiple(() =>
        {
            Assert.That(state.Money, Is.EqualTo(900));
            Assert.That(node.CurrentLevel, Is.EqualTo(1));
            Assert.That(node.IsPurchased, Is.True);
            Assert.That(node.IsUnlocked, Is.True);
            Assert.That(placedContainer.Capacity, Is.EqualTo(60));
            Assert.That(prize!.Describe(), Is.EqualTo("Tech upgrade: Container Capacity"));
        });
    }

    [Test]
    public void TryExploreAtlasNode_UpgradePrize_TargetMaxed_GrantsAnotherEligibleNode()
    {
        var state = new GameStateService { Money = 1000 };
        var node = state.TechTree.GetNode("ef_time_reduction")!;
        node.CurrentLevel = node.MaxLevel;
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Upgrade,
            Detail = "ef_time_reduction"
        };

        var explored = state.TryExploreAtlasNode((1, 0), out _, out var prize, out var error);

        Assert.That(explored, Is.True, error);
        Assert.That(node.CurrentLevel, Is.EqualTo(node.MaxLevel));
        Assert.That(prize!.Detail, Is.Not.EqualTo("ef_time_reduction"));
        Assert.That(state.TechTree.GetNode(prize.Detail)!.CurrentLevel, Is.EqualTo(1));
        Assert.That(prize.Describe(), Does.StartWith("Tech upgrade:"));
    }

    [Test]
    public void TryExploreAtlasNode_SpecialPrize_RemainsPlaceholderAndChangesNothing()
    {
        var state = new GameStateService { Money = 1000 };
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize { Type = AtlasPrizeType.Special };

        var explored = state.TryExploreAtlasNode((1, 0), out _, out var prize, out var error);

        Assert.That(explored, Is.True, error);
        Assert.Multiple(() =>
        {
            Assert.That(state.Money, Is.EqualTo(900));
            Assert.That(state.Inventory.CurrentSlots, Is.Zero);
            Assert.That(state.PowerUps.Owned, Is.Empty);
            Assert.That(state.PendingAtlasRewardCount, Is.Zero);
            Assert.That(prize!.Describe(), Does.Contain("coming soon"));
        });
    }

    [Test]
    public void TryExploreAtlasNode_FullInventory_QueuesComponentUntilSlotFrees()
    {
        var state = new GameStateService { Money = 1000 };
        FillInventory(state);
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Component,
            Detail = "EE"
        };

        var explored = state.TryExploreAtlasNode((1, 0), out _, out _, out var error);

        Assert.That(explored, Is.True, error);
        Assert.That(state.PendingAtlasRewardCount, Is.EqualTo(1));
        Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(10));
        Assert.That(state.CaptureSave().PendingAtlasRewards, Has.Count.EqualTo(1));

        Assert.That(state.TrySellInventoryComponent(0, out _, out var sellError), Is.True, sellError);

        Assert.Multiple(() =>
        {
            Assert.That(state.PendingAtlasRewardCount, Is.Zero);
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(10));
            Assert.That(state.Inventory.GetComponent(0)!.TypeId, Is.EqualTo("EE"));
        });
    }

    [Test]
    public void TryExploreAtlasNode_FullInventory_QueuesRewardsInOrderAndDeliversOnePerSlot()
    {
        var state = new GameStateService { Money = 1000 };
        FillInventory(state);
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Component,
            Detail = "EE"
        };
        state.Atlas.GetNode(0, 1)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Component,
            Detail = "CS"
        };

        state.TryExploreAtlasNode((1, 0), out _, out _, out _);
        state.TryExploreAtlasNode((0, 1), out _, out _, out _);

        Assert.That(state.PendingAtlasRewardCount, Is.EqualTo(2));
        state.TrySellInventoryComponent(0, out _, out _);
        Assert.That(state.PendingAtlasRewardCount, Is.EqualTo(1));
        Assert.That(state.Inventory.GetComponent(0)!.TypeId, Is.EqualTo("EE"));
        state.TrySellInventoryComponent(1, out _, out _);
        Assert.Multiple(() =>
        {
            Assert.That(state.PendingAtlasRewardCount, Is.Zero);
            Assert.That(state.Inventory.GetComponent(1)!.TypeId, Is.EqualTo("CS"));
        });
    }

    [Test]
    public void TryExploreAtlasNode_FullInventory_QueuesCompoundAndDeliversWithCurrentCapacity()
    {
        var state = new GameStateService { Money = 1000 };
        state.TechTree.GetNode("container_capacity")!.CurrentLevel = 1;
        FillInventory(state);
        var compound = Atlas.CreateRandomCompound(AtlasRarity.Epic, new Random(4));
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Compound,
            Detail = CompoundFormalNotation.ToNotation(compound)
        };

        Assert.That(state.TryExploreAtlasNode((1, 0), out _, out _, out var error), Is.True, error);
        Assert.That(state.PendingAtlasRewardCount, Is.EqualTo(1));

        state.TechTree.GetNode("container_capacity")!.CurrentLevel = 2;
        Assert.That(state.TrySellInventoryComponent(0, out _, out var sellError), Is.True, sellError);

        var container = state.Inventory.GetComponent(0) as MatterContainer;
        Assert.That(container, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(state.PendingAtlasRewardCount, Is.Zero);
            Assert.That(container!.Capacity, Is.EqualTo(70));
            Assert.That(container.Items[0].SameAs(compound), Is.True);
        });
    }

    [Test]
    public void PendingAtlasRewards_SaveRestore_PreservesQueueUntilSlotFrees()
    {
        var state = new GameStateService { Money = 1000 };
        FillInventory(state);
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Component,
            Detail = "EE"
        };
        Assert.That(state.TryExploreAtlasNode((1, 0), out _, out _, out var error), Is.True, error);

        var save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(state.CaptureSave()));
        var restored = new GameStateService();

        Assert.That(restored.TryRestoreSave(save), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(restored.PendingAtlasRewardCount, Is.EqualTo(1));
            Assert.That(restored.Inventory.CurrentSlots, Is.EqualTo(10));
        });

        Assert.That(restored.TrySellInventoryComponent(0, out _, out var sellError), Is.True, sellError);
        Assert.Multiple(() =>
        {
            Assert.That(restored.PendingAtlasRewardCount, Is.Zero);
            Assert.That(restored.Inventory.GetComponent(0)!.TypeId, Is.EqualTo("EE"));
        });
    }

    [Test]
    public void ApplyPurchasedTechEffects_InventoryExpansion_DeliversQueuedReward()
    {
        var state = new GameStateService { Money = 1000 };
        FillInventory(state);
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Component,
            Detail = "ROT"
        };
        Assert.That(state.TryExploreAtlasNode((1, 0), out _, out _, out var error), Is.True, error);
        Assert.That(state.PendingAtlasRewardCount, Is.EqualTo(1));

        var inventoryNode = state.TechTree.GetNode("inventory11")!;
        inventoryNode.IsUnlocked = true;
        inventoryNode.IsPurchased = true;
        state.ApplyPurchasedTechEffects();

        Assert.Multiple(() =>
        {
            Assert.That(state.Inventory.Slots.Length, Is.EqualTo(11));
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(11));
            Assert.That(state.PendingAtlasRewardCount, Is.Zero);
            Assert.That(state.Inventory.GetComponent(10)!.TypeId, Is.EqualTo("ROT"));
        });
    }

    [Test]
    public void CaptureSave_RestoreSave_PreservesAtlasProgress()
    {
        var state = new GameStateService { Money = 5000 };
        state.TryExploreAtlasNode((1, 0), out _, out _, out _);
        var exploredNode = state.Atlas.GetNode(1, 0)!;

        var save = state.CaptureSave();
        save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(save));
        var restored = new GameStateService();

        var result = restored.TryRestoreSave(save);

        Assert.That(result, Is.True);
        Assert.That(restored.Atlas.IsExplored(1, 0), Is.True);
        Assert.That(restored.Atlas.RevealedCount, Is.EqualTo(state.Atlas.RevealedCount));
        Assert.That(restored.Money, Is.EqualTo(state.Money));

        var restoredNode = restored.Atlas.GetNode(1, 0)!;
        Assert.That(restoredNode.Rarity, Is.EqualTo(exploredNode.Rarity));
        Assert.That(restoredNode.Prize!.Type, Is.EqualTo(exploredNode.Prize!.Type));
        Assert.That(restoredNode.Prize.Money, Is.EqualTo(exploredNode.Prize.Money));
    }

    [Test]
    public void RestoreSave_SaveWithoutAtlas_StartsFreshAtlas()
    {
        var state = new GameStateService { Money = 500 };
        state.TryExploreAtlasNode((1, 0), out _, out _, out _);

        var result = state.TryRestoreSave(GameSaveSerializer.Deserialize("{\"version\":1}"));

        Assert.That(result, Is.True);
        Assert.That(state.Atlas.IsExplored(0, 0), Is.True);
        Assert.That(state.Atlas.IsExplored(1, 0), Is.False);
        Assert.That(state.Atlas.RevealedCount, Is.EqualTo(41));
    }

    private static void FillInventory(GameStateService state)
    {
        for (var index = 0; index < state.Inventory.Slots.Length; index++)
        {
            Assert.That(
                state.Inventory.AddComponent(new RotatorComponent((index, 0))),
                Is.True,
                $"slot {index} should accept a component");
        }
    }
}

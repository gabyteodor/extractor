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
}

// File: ResearchTechHandlerTests.cs
// Purpose: Unit tests for the ResearchTechHandler.
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Core;
using System.Threading;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class ResearchTechHandlerTests
{
    [Test]
    public async Task ResearchTechHandler_SufficientResources_PurchasesNode()
    {
        var gameState = new GameStateService
        {
            Money = 1000,
            Atoms = 100
        };
        var handler = new ResearchTechHandler(gameState);

        var response = await handler.Handle(new ResearchTechCommand("ee_unlock"), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.NodeId, Is.EqualTo("ee_unlock"));
        Assert.That(response.RemainingMoney, Is.EqualTo(950)); // 1000 - 50
    }

    [Test]
    public async Task ResearchTechHandler_EfficientHandling_PurchasesWithZeroResources()
    {
        var gameState = new GameStateService();
        var handler = new ResearchTechHandler(gameState);

        var response = await handler.Handle(
            new ResearchTechCommand(ElementalSynthesis.Core.TechTree.EfficientHandlingId),
            CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.RemainingMoney, Is.EqualTo(0));
        Assert.That(response.RemainingAtoms, Is.EqualTo(0));
        Assert.That(gameState.TechTree.GetNode(ElementalSynthesis.Core.TechTree.EfficientHandlingId)!.IsPurchased, Is.True);
    }

    [Test]
    public async Task ResearchTechHandler_InsufficientMoney_ReturnsFailure()
    {
        var gameState = new GameStateService
        {
            Money = 10,
            Atoms = 100
        };
        var handler = new ResearchTechHandler(gameState);

        var response = await handler.Handle(new ResearchTechCommand("ee_unlock"), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Does.StartWith("Not enough money"));
    }

    [Test]
    public async Task ResearchTechHandler_UnknownNode_ReturnsFailure()
    {
        var gameState = new GameStateService
        {
            Money = 1000,
            Atoms = 100
        };
        var handler = new ResearchTechHandler(gameState);

        var response = await handler.Handle(new ResearchTechCommand("unknown_node"), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("Tech node not found: unknown_node"));
    }

    [Test]
    public async Task ResearchTechHandler_UnmetPrerequisite_ReturnsFailure()
    {
        var gameState = new GameStateService
        {
            Money = 1000,
            Atoms = 1000
        };
        var handler = new ResearchTechHandler(gameState);

        // ap_unlock requires ee_unlock and cs_unlock
        var response = await handler.Handle(new ResearchTechCommand("ap_unlock"), CancellationToken.None);

        Assert.That(response.Success, Is.False);
    }

    [Test]
    public async Task ResearchTechHandler_RepeatableNextLevelTooExpensive_ReportsActualCost()
    {
        var gameState = new GameStateService { Money = 70 };
        var handler = new ResearchTechHandler(gameState);

        var first = await handler.Handle(new ResearchTechCommand("ef_time_reduction"), CancellationToken.None);
        var second = await handler.Handle(new ResearchTechCommand("ef_time_reduction"), CancellationToken.None);

        Assert.That(first.Success, Is.True);
        Assert.That(second.Success, Is.False);
        // Level 2 costs 100, which is more than the 20 left; it must not say "unknown reason".
        Assert.That(second.Error, Is.EqualTo("Not enough money: 100 required"));
        Assert.That(gameState.TechTree.GetNode("ef_time_reduction")!.CurrentLevel, Is.EqualTo(1));
    }

    [Test]
    public async Task PlayergodHandler_MaxesTechTreeAndAppliesEffects()
    {
        var gameState = new GameStateService();
        var handler = new PlayergodHandler(gameState);

        var response = await handler.Handle(new PlayergodCommand(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(response.ChangedNodes, Is.GreaterThan(0));
            Assert.That(gameState.TechTree.GetAllNodes(), Is.All.Matches<TechNode>(node => node.IsPurchased));
            Assert.That(gameState.NucleusEnhancerLevel, Is.EqualTo(99));
            Assert.That(gameState.Inventory.Slots, Has.Length.EqualTo(12));
        });
    }
}

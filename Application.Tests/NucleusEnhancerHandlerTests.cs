// File: NucleusEnhancerHandlerTests.cs
// Purpose: Tests for Nucleus Enhancer upgrades and Core Stabilizer configuration.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class NucleusEnhancerHandlerTests
{
    [Test]
    public async Task UpgradeNucleusEnhancerHandler_FirstUpgrade_IncrementsLevelAndDeductsMoney()
    {
        var gameState = new GameStateService { Money = 100 };
        var handler = new UpgradeNucleusEnhancerHandler(gameState);

        var response = await handler.Handle(new UpgradeNucleusEnhancerCommand(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(response.NewLevel, Is.EqualTo(2));
            Assert.That(response.RemainingMoney, Is.EqualTo(50));
            Assert.That(gameState.NucleusEnhancerLevel, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task UpgradeNucleusEnhancerHandler_SecondUpgrade_CostsScaledByLevel()
    {
        var gameState = new GameStateService { Money = 200 };
        var handler = new UpgradeNucleusEnhancerHandler(gameState);

        await handler.Handle(new UpgradeNucleusEnhancerCommand(), CancellationToken.None); // 1→2, cost 50
        var response = await handler.Handle(new UpgradeNucleusEnhancerCommand(), CancellationToken.None); // 2→3, cost 100

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(response.NewLevel, Is.EqualTo(3));
            Assert.That(response.RemainingMoney, Is.EqualTo(50));
            Assert.That(gameState.NucleusEnhancerLevel, Is.EqualTo(3));
        });
    }

    [Test]
    public async Task UpgradeNucleusEnhancerHandler_InsufficientMoney_Fails()
    {
        var gameState = new GameStateService { Money = 10 };
        var handler = new UpgradeNucleusEnhancerHandler(gameState);

        var response = await handler.Handle(new UpgradeNucleusEnhancerCommand(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.NewLevel, Is.EqualTo(0));
            Assert.That(gameState.NucleusEnhancerLevel, Is.EqualTo(1));
            Assert.That(response.Error, Is.Not.Null);
        });
    }

    [Test]
    public async Task ConfigureCoreStabilizerHandler_ValidNucleusNumber_SetsElementType()
    {
        var gameState = new GameStateService { Money = 100 };
        gameState.Grid.TryPlace(new CoreStabilizer((0, 0)));
        var handler = new ConfigureCoreStabilizerHandler(gameState);

        // Nucleus Enhancer starts at level 1, so nucleus #1 is valid.
        var response = await handler.Handle(
            new ConfigureCoreStabilizerCommand(0, 0, 1),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(response.NucleusNumber, Is.EqualTo(1));
            var cs = gameState.Grid.GetAt(0, 0) as CoreStabilizer;
            Assert.That(cs, Is.Not.Null);
            Assert.That(cs!.ElementType, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task ConfigureCoreStabilizerHandler_ExceedsEnhancerLevel_Fails()
    {
        var gameState = new GameStateService { Money = 100 };
        gameState.Grid.TryPlace(new CoreStabilizer((0, 0)));
        var handler = new ConfigureCoreStabilizerHandler(gameState);

        // Nucleus Enhancer level is 1, so only nucleus #1 is allowed
        var response = await handler.Handle(
            new ConfigureCoreStabilizerCommand(0, 0, 2),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.Error, Is.Not.Null);
            var cs = gameState.Grid.GetAt(0, 0) as CoreStabilizer;
            Assert.That(cs!.ElementType, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task ConfigureCoreStabilizerHandler_AfterEnhancerUpgrade_AllowsHigherNucleus()
    {
        var gameState = new GameStateService { Money = 200 };
        gameState.Grid.TryPlace(new CoreStabilizer((0, 0)));
        var upgradeHandler = new UpgradeNucleusEnhancerHandler(gameState);
        var configHandler = new ConfigureCoreStabilizerHandler(gameState);

        // Upgrade to level 2 (cost 50)
        await upgradeHandler.Handle(new UpgradeNucleusEnhancerCommand(), CancellationToken.None);

        // Now nucleus #2 should be allowed
        var response = await configHandler.Handle(
            new ConfigureCoreStabilizerCommand(0, 0, 2),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            var cs = gameState.Grid.GetAt(0, 0) as CoreStabilizer;
            Assert.That(cs!.ElementType, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task ConfigureCoreStabilizerHandler_NoStabilizerAtPosition_Fails()
    {
        var gameState = new GameStateService();
        var handler = new ConfigureCoreStabilizerHandler(gameState);

        var response = await handler.Handle(
            new ConfigureCoreStabilizerCommand(99, 99, 1),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.Error, Is.Not.Null);
        });
    }
}

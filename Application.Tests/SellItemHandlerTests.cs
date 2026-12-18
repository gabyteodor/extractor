// File: SellItemHandlerTests.cs
// Purpose: Unit tests for the SellItem handlers.
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Core;
using System.Threading;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class SellItemHandlerTests
{
    [Test]
    public async Task SellAtomHandler_CalculatesCorrectMoney()
    {
        var gameState = new GameStateService { Money = 100 };
        var handler = new SellAtomHandler(gameState);

        // Atom: nucleus 10, electrons 4+4+0+0=8, fours=2 → Money = 10 × 8 × 2 = 160
        var response = await handler.Handle(new SellAtomCommand(10, 4, 4, 0, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.MoneyEarned, Is.EqualTo(160));
        Assert.That(response.RemainingMoney, Is.EqualTo(260)); // 100 + 160
    }

    [Test]
    public async Task SellAtomHandler_NoFours_UsesMinimumMultiplier()
    {
        var gameState = new GameStateService { Money = 100 };
        var handler = new SellAtomHandler(gameState);

        // Atom: nucleus 10, electrons 1+2+3+0=6, minimum multiplier=1 → Money = 60.
        var response = await handler.Handle(new SellAtomCommand(10, 1, 2, 3, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.MoneyEarned, Is.EqualTo(60));
        Assert.That(response.RemainingMoney, Is.EqualTo(160));
    }

    [Test]
    public async Task SellCompoundHandler_AppliesBondMultiplier()
    {
        var gameState = new GameStateService { Money = 100 };
        var handler = new SellCompoundHandler(gameState);

        var atomA = new Atom(4, 0, 0, 0, 5);  // Money = 5 × 4 × 1 = 20
        var atomB = new Atom(4, 0, 0, 0, 10); // Money = 10 × 4 × 1 = 40

        // Weak bond: (20 + 40) × 1 = 60
        var response = await handler.Handle(
            new SellCompoundCommand(atomA, atomB, (int)BondMultiplier.Weak),
            CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.MoneyEarned, Is.EqualTo(60));
        Assert.That(response.RemainingMoney, Is.EqualTo(160));
    }

    [Test]
    public async Task SellCompoundHandler_PowerfulBond_QuadruplesValue()
    {
        var gameState = new GameStateService { Money = 0 };
        var handler = new SellCompoundHandler(gameState);

        var atomA = new Atom(4, 0, 0, 0, 5);  // Money = 20
        var atomB = new Atom(4, 0, 0, 0, 10); // Money = 40

        // Powerful bond: (20 + 40) × 4 = 240
        var response = await handler.Handle(
            new SellCompoundCommand(atomA, atomB, (int)BondMultiplier.Powerful),
            CancellationToken.None);

        Assert.That(response.MoneyEarned, Is.EqualTo(240));
    }
}

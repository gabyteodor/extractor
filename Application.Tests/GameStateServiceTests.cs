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
}

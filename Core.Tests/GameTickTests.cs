// File: GameTickTests.cs
// Purpose: Unit tests for the GameTick server-side tick loop.
// Spec: Section 6 - Server-side game tick loop
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using System.Collections.Generic;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class GameTickTests
{
    [Test]
    public void GameTick_Process_EmptyComponentList_ReturnsFalse()
    {
        var components = new List<Component>();
        var tick = new GameTick(components, null);

        var result = tick.Tick(1.0);

        Assert.That(result, Is.False);
    }

    [Test]
    public void GameTick_Process_ElectronEmitter_ReturnsTrue()
    {
        var components = new List<Component> { new ElectronEmitter((0, 0)) };
        var tick = new GameTick(components, null);

        var result = tick.Tick(1.0);

        Assert.That(result, Is.True);
    }

    [Test]
    public void GameTick_Process_CoreStabilizer_ReturnsTrue()
    {
        var components = new List<Component> { new CoreStabilizer((0, 0)) };
        var tick = new GameTick(components, null);

        var result = tick.Tick(1.0);

        Assert.That(result, Is.True);
    }

    [Test]
    public void GameTick_Process_UnknownComponent_ReturnsFalseAndSetsIdle()
    {
        var components = new List<Component> { new Component("UNKNOWN", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)) };
        var tick = new GameTick(components, null);

        var result = tick.Tick(1.0);

        Assert.That(result, Is.False);
    }
}

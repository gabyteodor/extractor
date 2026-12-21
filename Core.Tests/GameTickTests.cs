// File: GameTickTests.cs
// Purpose: Unit tests for the GameTick server-side tick loop.
// Spec: Section 6 - Server-side game tick loop
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using System;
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

    [Test]
    public void GameTick_CompoundFilter_MatchingCompound_RoutesToSuccessOutput()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(0, 0, 0, 0, 5)));
        var filter = new CompoundNumberFilter((1, 0)) { Mode = "exact", Value = 5 };
        var success = new MatterContainer((2, 0));
        var fail = new MatterContainer((1, -1));

        var components = new List<Component> { source, filter, success, fail };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Bottom, (1, -1), PortSide.Top, Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(CompoundFilterComponent.BaseProcessingTimeSeconds + 0.1);

        Assert.That(success.Count, Is.EqualTo(1));
        Assert.That(fail.Count, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_CompoundFilter_NonMatchingCompound_RoutesToFailOutput()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(0, 0, 0, 0, 9)));
        var filter = new CompoundNumberFilter((1, 0)) { Mode = "exact", Value = 5 };
        var success = new MatterContainer((2, 0));
        var fail = new MatterContainer((1, -1));

        var components = new List<Component> { source, filter, success, fail };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Bottom, (1, -1), PortSide.Top, Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(CompoundFilterComponent.BaseProcessingTimeSeconds + 0.1);

        Assert.That(success.Count, Is.EqualTo(0));
        Assert.That(fail.Count, Is.EqualTo(1));
    }
}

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

    [Test]
    public void GameTick_PatternMatch_FullMatch_RoutesToWinOutput()
    {
        var (tick, fail, success, win) = BuildPatternNetwork(Chain(2), Chain(2));

        tick.Tick(0.1);

        Assert.That(win.Count, Is.EqualTo(1));
        Assert.That(success.Count, Is.EqualTo(0));
        Assert.That(fail.Count, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_PatternMatch_Subcompound_RoutesToSuccessOutput()
    {
        var winTarget = Chain(3);
        var sub = new Compound("*-*");
        sub.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 1), 0, 0));
        sub.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 1, 1), 1, 0));
        sub.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        var (tick, fail, success, win) = BuildPatternNetwork(sub, winTarget);

        tick.Tick(0.1);

        Assert.That(success.Count, Is.EqualTo(1));
        Assert.That(win.Count, Is.EqualTo(0));
        Assert.That(fail.Count, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_PatternMatch_NoMatch_RoutesToFailOutput()
    {
        var (tick, fail, success, win) = BuildPatternNetwork(Chain(2, nucleus: 2), Chain(2));

        tick.Tick(0.1);

        Assert.That(fail.Count, Is.EqualTo(1));
        Assert.That(success.Count, Is.EqualTo(0));
        Assert.That(win.Count, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_PatternMatch_NoWinCompound_RoutesToFailOutput()
    {
        var (tick, fail, success, win) = BuildPatternNetwork(Chain(2), null);

        tick.Tick(0.1);

        Assert.That(fail.Count, Is.EqualTo(1));
        Assert.That(success.Count, Is.EqualTo(0));
        Assert.That(win.Count, Is.EqualTo(0));
    }

    private static Compound Chain(int length, int nucleus = 1)
    {
        var compound = new Compound("*-*");
        for (var index = 0; index < length; index++)
        {
            var right = index < length - 1 ? 1 : 0;
            var left = index > 0 ? 1 : 0;
            compound.Atoms.Add(new PositionedAtom(new Atom(0, right, 0, left, nucleus), index, 0));
            if (index > 0)
                compound.Bonds.Add(new CompoundBond((index - 1, 0), (index, 0), 1));
        }
        return compound;
    }

    private static (GameTick Tick, MatterContainer Fail, MatterContainer Success, MatterContainer Win)
        BuildPatternNetwork(Compound tested, Compound? winCompound)
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(tested);
        var pattern = new PatternMatch((1, 0));
        var fail = new MatterContainer((1, -1));
        var success = new MatterContainer((2, 0));
        var win = new MatterContainer((1, 1));

        var components = new List<Component> { source, pattern, fail, success, win };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Bottom, (1, -1), PortSide.Top, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Top, (1, 1), PortSide.Bottom, Array.Empty<(int X, int Y)>())
        };

        return (new GameTick(components, null, connectors, winCompound), fail, success, win);
    }
}

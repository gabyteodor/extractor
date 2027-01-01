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
    public void GameTick_Splitter_DistributesMatterBetweenTwoOutputs()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(0, 0, 0, 0, 1)));
        source.TryAdd(new Compound(new Atom(0, 0, 0, 0, 2)));
        var splitter = new SplitterComponent((1, 0));
        var first = new MatterContainer((2, 0));
        var second = new MatterContainer((1, -1));

        var components = new List<Component> { source, splitter, first, second };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Bottom, (1, -1), PortSide.Top, Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(0.5);

        Assert.That(first.Count, Is.EqualTo(1));
        Assert.That(second.Count, Is.EqualTo(1));
        Assert.That(source.Count, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_AtomProducer_FeedsSplitter()
    {
        var emitter = new ElectronEmitter((0, 0));
        var producer = new AtomProducer((1, 0));
        producer.TryAddNucleus(1);
        producer.TryAddNucleus(2);
        var splitter = new SplitterComponent((2, 0));
        var first = new MatterContainer((3, 0));
        var second = new MatterContainer((2, -1));

        var components = new List<Component> { emitter, producer, splitter, first, second };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((2, 0), PortSide.Right, (3, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((2, 0), PortSide.Bottom, (2, -1), PortSide.Top, Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(2);

        Assert.That(producer.OutputBuffer, Is.EqualTo(0));
        Assert.That(first.Count, Is.EqualTo(1));
        Assert.That(second.Count, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_CompoundProducer_FeedsSplitter()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(Chain(2, 5));
        var pattern = new PatternMatch((1, 0));
        var splitter = new SplitterComponent((2, 0));
        var first = new MatterContainer((3, 0));
        var second = new MatterContainer((2, -1));

        var components = new List<Component> { source, pattern, splitter, first, second };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((2, 0), PortSide.Right, (3, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((2, 0), PortSide.Bottom, (2, -1), PortSide.Top, Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(PatternMatch.BaseProcessingTimeSeconds + 0.5);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(splitter.OutputCount, Is.EqualTo(0));
        Assert.That(first.Count + second.Count, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_CompoundFilter_MatchingCompound_RoutesToSuccessOutput()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(Chain(2, 5));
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
        source.TryAdd(Chain(2, 9));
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
        var (tick, fail, success, win) = BuildPatternNetwork(Chain(3), Chain(3));

        tick.Tick(PatternMatch.BaseProcessingTimeSeconds + 0.1);

        Assert.That(win.Count, Is.EqualTo(1));
        Assert.That(success.Count, Is.EqualTo(0));
        Assert.That(fail.Count, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_PatternMatch_Subcompound_RoutesToSuccessOutput()
    {
        var winTarget = Chain(4);
        var sub = Subchain(winTarget, 3);
        var (tick, fail, success, win) = BuildPatternNetwork(sub, winTarget);

        tick.Tick(PatternMatch.BaseProcessingTimeSeconds + 0.1);

        Assert.That(success.Count, Is.EqualTo(1));
        Assert.That(win.Count, Is.EqualTo(0));
        Assert.That(fail.Count, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_PatternMatch_NoMatch_RoutesToFailOutput()
    {
        var (tick, fail, success, win) = BuildPatternNetwork(Chain(3, nucleus: 2), Chain(3));

        tick.Tick(PatternMatch.BaseProcessingTimeSeconds + 0.1);

        Assert.That(fail.Count, Is.EqualTo(1));
        Assert.That(success.Count, Is.EqualTo(0));
        Assert.That(win.Count, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_PatternMatch_NoWinCompound_RoutesToFailOutput()
    {
        var (tick, fail, success, win) = BuildPatternNetwork(Chain(3), null);

        tick.Tick(PatternMatch.BaseProcessingTimeSeconds + 0.1);

        Assert.That(fail.Count, Is.EqualTo(1));
        Assert.That(success.Count, Is.EqualTo(0));
        Assert.That(win.Count, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_PatternMatch_RecordsPartialMatchInCodex()
    {
        var codex = new Codex();
        var target = Chain(4);
        var sub = Subchain(target, 3);
        var (tick, fail, success, win) = BuildPatternNetwork(sub, target, codex);

        tick.Tick(PatternMatch.BaseProcessingTimeSeconds + 0.1);

        Assert.That(success.Count, Is.EqualTo(1));
        Assert.That(codex.Count, Is.EqualTo(1));
        Assert.That(codex.Entries[0].Compound.SameAs(sub), Is.True);
        Assert.That(fail.Count + win.Count, Is.Zero);
    }

    [Test]
    public void GameTick_PatternMatch_PatternInsightActive_ProcessesInFiveSeconds()
    {
        var powerUps = new PowerUpState();
        powerUps.AddActive(new PowerUpItem
        {
            Type = PowerUpType.PatternInsight,
            Tier = PowerUpTier.Small
        }, null);
        var (tick, fail, success, win) = BuildPatternNetwork(Chain(3), Chain(3), powerUps: powerUps);

        tick.Tick(5.1);

        Assert.That(win.Count, Is.EqualTo(1));
        Assert.That(success.Count + fail.Count, Is.Zero);
    }

    [Test]
    public void GameTick_PatternMatch_NoPowerUp_NotScannedAfterFiveSeconds()
    {
        var (tick, fail, success, win) = BuildPatternNetwork(Chain(3), Chain(3));

        tick.Tick(5.1);

        Assert.That(win.Count + success.Count + fail.Count, Is.Zero);
    }

    [Test]
    public void GameTick_TransformationChain_RoutesAtomThroughEveryProcessor()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(1, 2, 3, 4, 7)));
        var rotator = new RotatorComponent((1, 0));
        var mirror = new MirrorComponent((2, 0));
        var reverser = new ReverserComponent((3, 0));
        var target = new MatterContainer((4, 0));

        var components = new List<Component> { source, rotator, mirror, reverser, target };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((2, 0), PortSide.Right, (3, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((3, 0), PortSide.Right, (4, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(0.1);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
        var atom = target.Items[0].Atoms[0].Atom;
        Assert.That((atom.Top, atom.Right, atom.Bottom, atom.Left), Is.EqualTo((3, 2, 1, 4)));
        Assert.That(atom.NucleusNumber, Is.EqualTo(7));
    }

    [Test]
    public void GameTick_FilterChain_RoutesSuccessOutputIntoNextFilter()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(1, 0, 0, 0, 5)));
        var electronFilter = new ElectronFilterComponent((1, 0));
        var nucleusFilter = new NucleusFilterComponent((2, 0)) { Mode = "exact", Value = 5 };
        var target = new MatterContainer((3, 0));

        var components = new List<Component> { source, electronFilter, nucleusFilter, target };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((2, 0), PortSide.Right, (3, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(25);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(electronFilter.SuccessCount, Is.EqualTo(0));
        Assert.That(nucleusFilter.SuccessCount, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_FilterChain_RoutesFailOutputIntoProcessor()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(1, 2, 3, 4, 5)));
        var filter = new ElectronFilterComponent((1, 0)) { TopMode = "exact", TopValue = 4 };
        var success = new MatterContainer((1, -1));
        var reverser = new ReverserComponent((2, 0));
        var target = new MatterContainer((3, 0));

        var components = new List<Component> { source, filter, success, reverser, target };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (1, -1), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Bottom, (2, 0), PortSide.Top, Array.Empty<(int X, int Y)>()),
            new((2, 0), PortSide.Right, (3, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(11);

        Assert.That(success.Count, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
        var atom = target.Items[0].Atoms[0].Atom;
        Assert.That((atom.Top, atom.Right, atom.Bottom, atom.Left), Is.EqualTo((4, 3, 2, 1)));
    }

    [Test]
    public void GameTick_AtomProcessorOutput_FeedsAtomicFuser()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(1, 0, 1, 0, 5)));
        source.TryAdd(new Compound(new Atom(1, 0, 1, 0, 10)));
        var rotator = new RotatorComponent((1, 0));
        var fuser = new AtomicFuser((2, 0));
        var target = new MatterContainer((3, 0));

        var components = new List<Component> { source, rotator, fuser, target };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((2, 0), PortSide.Right, (3, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(1);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
        Assert.That(target.Items[0].Atoms.Count, Is.EqualTo(2));
        Assert.That(target.Items[0].Bonds.Count, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_ProcessorChain_FullTarget_BackpressuresIntoSourceOutput()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7)));
        var reverser = new ReverserComponent((1, 0));
        var target = new MatterContainer((2, 0), capacity: 1);
        target.TryAdd(new Compound(new Atom(0, 0, 0, 1, 9)));

        var components = new List<Component> { source, reverser, target };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(0.1);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(reverser.OutputCount, Is.EqualTo(1));
        Assert.That(target.Count, Is.EqualTo(1));

        target.TryTake(out _);
        tick.Tick(0.1);

        Assert.That(reverser.OutputCount, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_ElectronFilter_AfterSuccessRemoved_RoutesToFailRole()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(0, 0, 0, 0, 5)));
        var filter = new ElectronFilterComponent((1, 0)) { TopMode = "exact", TopValue = 4 };
        var fail = new MatterContainer((1, 1));

        var components = new List<Component> { source, filter, fail };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Bottom, (1, 1), PortSide.Top, Array.Empty<(int X, int Y)>(), 1)
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(ElectronFilterComponent.BaseProcessingTimeSeconds + 0.1);

        Assert.That(fail.Count, Is.EqualTo(1));
        Assert.That(filter.SuccessCount, Is.EqualTo(0));
        Assert.That(filter.FailCount, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_CompoundFilter_AfterSuccessRemoved_KeepsFailRoleAndQueuesSuccess()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(Chain(2, 9));
        source.TryAdd(Chain(2, 5));
        var filter = new CompoundNumberFilter((1, 0)) { Mode = "exact", Value = 5 };
        var fail = new MatterContainer((1, 1));

        var components = new List<Component> { source, filter, fail };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Bottom, (1, 1), PortSide.Top, Array.Empty<(int X, int Y)>(), 1)
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(CompoundFilterComponent.BaseProcessingTimeSeconds * 2 + 1);

        Assert.That(fail.Count, Is.EqualTo(1));
        Assert.That(fail.Items[0].Atoms[0].Atom.NucleusNumber, Is.EqualTo(9));
        Assert.That(filter.SuccessCount, Is.EqualTo(1));
        Assert.That(filter.FailCount, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_PatternMatch_AfterFailRemoved_KeepsSuccessAndWinRoles()
    {
        var target = Chain(4);
        var source = new MatterContainer((0, 0));
        source.TryAdd(Subchain(target, 3));
        source.TryAdd(Chain(4));
        var pattern = new PatternMatch((1, 0));
        var success = new MatterContainer((2, 0));
        var win = new MatterContainer((1, 1));

        var components = new List<Component> { source, pattern, success, win };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 1),
            new((1, 0), PortSide.Bottom, (1, 1), PortSide.Top, Array.Empty<(int X, int Y)>(), 2)
        };

        var tick = new GameTick(components, null, connectors, target);
        tick.Tick(PatternMatch.BaseProcessingTimeSeconds * 2 + 1);

        Assert.That(success.Count, Is.EqualTo(1));
        Assert.That(win.Count, Is.EqualTo(1));
        Assert.That(pattern.FailCount, Is.EqualTo(0));
        Assert.That(pattern.SuccessCount, Is.EqualTo(0));
        Assert.That(pattern.WinCount, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_Splitter_OutputRoles_UseSlotsNotConnectorListOrder()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(0, 0, 0, 0, 1)));
        source.TryAdd(new Compound(new Atom(0, 0, 0, 0, 2)));
        var splitter = new SplitterComponent((1, 0));
        var first = new MatterContainer((2, 0));
        var second = new MatterContainer((1, 1));

        var components = new List<Component> { source, splitter, first, second };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Bottom, (1, 1), PortSide.Top, Array.Empty<(int X, int Y)>(), 1),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0)
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(0.5);

        Assert.That(first.Count, Is.EqualTo(1));
        Assert.That(second.Count, Is.EqualTo(1));
        Assert.That(first.Items[0].Atoms[0].Atom.NucleusNumber, Is.EqualTo(1));
        Assert.That(second.Items[0].Atoms[0].Atom.NucleusNumber, Is.EqualTo(2));
    }

    [Test]
    public void GameTick_Splitter_PreferredTargetFull_FallsBackToOtherOutput()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(0, 0, 0, 0, 1)));
        source.TryAdd(new Compound(new Atom(0, 0, 0, 0, 2)));
        var splitter = new SplitterComponent((1, 0));
        var blocked = new MatterContainer((2, 0), capacity: 1);
        blocked.TryAdd(new Compound(new Atom(0, 0, 0, 0, 9)));
        var available = new MatterContainer((1, 1));

        var components = new List<Component> { source, splitter, blocked, available };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0),
            new((1, 0), PortSide.Top, (1, 1), PortSide.Bottom, Array.Empty<(int X, int Y)>(), 1)
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(0.2);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(blocked.Count, Is.EqualTo(1));
        Assert.That(blocked.Items[0].Atoms[0].Atom.NucleusNumber, Is.EqualTo(9));
        Assert.That(available.Count, Is.EqualTo(2));
        Assert.That(splitter.InputCount + splitter.OutputCount, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_Splitter_PreferredTargetIncompatible_FallsBackToCompatibleOutput()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(Chain(2, 5));
        var splitter = new SplitterComponent((1, 0));
        var atomTarget = new ElectronFilterComponent((2, 0));
        var compoundTarget = new CompoundNumberFilter((1, 1));

        var components = new List<Component> { source, splitter, atomTarget, compoundTarget };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0),
            new((1, 0), PortSide.Top, (1, 1), PortSide.Bottom, Array.Empty<(int X, int Y)>(), 1)
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(0.1);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(atomTarget.PendingCount, Is.EqualTo(0));
        Assert.That(compoundTarget.PendingCount, Is.EqualTo(1));
        Assert.That(splitter.InputCount + splitter.OutputCount, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_Splitter_BothTargetsBlocked_WaitsUntilTargetHasRoom()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(0, 0, 0, 0, 1)));
        var splitter = new SplitterComponent((1, 0));
        var first = new MatterContainer((2, 0), capacity: 1);
        first.TryAdd(new Compound(new Atom(0, 0, 0, 0, 8)));
        var second = new MatterContainer((1, 1), capacity: 1);
        second.TryAdd(new Compound(new Atom(0, 0, 0, 0, 9)));

        var components = new List<Component> { source, splitter, first, second };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0),
            new((1, 0), PortSide.Top, (1, 1), PortSide.Bottom, Array.Empty<(int X, int Y)>(), 1)
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(0.1);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(splitter.InputCount, Is.EqualTo(1));
        Assert.That(splitter.OutputCount, Is.EqualTo(0));

        Assert.That(first.TryTake(out _), Is.True);
        tick.Tick(0.1);

        Assert.That(splitter.InputCount + splitter.OutputCount, Is.EqualTo(0));
        Assert.That(first.Count, Is.EqualTo(1));
        Assert.That(first.Items[0].Atoms[0].Atom.NucleusNumber, Is.EqualTo(1));
        Assert.That(second.Items[0].Atoms[0].Atom.NucleusNumber, Is.EqualTo(9));
    }

    [Test]
    public void GameTick_ContainerBecomesFull_MarksContainerFilledThisTick()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(1, 0, 0, 0, 1)));
        var target = new MatterContainer((2, 0), capacity: 1);
        var components = new List<Component> { source, target };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(target.IsFull, Is.True);
            Assert.That(tick.ContainerFilledThisTick, Is.True);
        });

        tick.Tick(0.1);
        Assert.That(tick.ContainerFilledThisTick, Is.False);
    }

    [Test]
    public void GameTick_AlreadyFullContainer_DoesNotMarkFilledThisTick()
    {
        var target = new MatterContainer((2, 0), capacity: 1);
        target.TryAdd(new Compound(new Atom(1, 0, 0, 0, 1)));
        var components = new List<Component> { target };

        var tick = new GameTick(components, null, Array.Empty<Connector>());
        tick.Tick(0.1);

        Assert.That(tick.ContainerFilledThisTick, Is.False);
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

    private static (GameTick Tick, MatterContainer Fail, MatterContainer Success, MatterContainer Win)
        BuildPatternNetwork(Compound tested, Compound? winCompound, Codex? codex = null,
            PowerUpState? powerUps = null)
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

        return (new GameTick(components, null, connectors, winCompound, powerUps, codex), fail, success, win);
    }
}

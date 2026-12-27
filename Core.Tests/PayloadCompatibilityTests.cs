// File: PayloadCompatibilityTests.cs
// Purpose: Regression tests for static and runtime atom/compound payload checks.
// Spec: Sections 4.4, 5 and 5.1 - Component inputs and payload compatibility
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using System;
using System.Collections.Generic;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class PayloadCompatibilityTests
{
    [Test]
    public void ConnectionRules_GenericContainerOutput_TypedInputs_AreAccepted()
    {
        var grid = new ComponentGrid();
        grid.TryPlace(new MatterContainer((0, 0)));
        grid.TryPlace(new ElectronFilterComponent((1, 0)));
        grid.TryPlace(new CompoundNumberFilter((0, 1)));

        var atomConnected = ConnectionRules.CanConnect(grid, Array.Empty<Connector>(),
            (0, 0), PortSide.Right, (1, 0), PortSide.Left, out var atomError);
        var compoundConnected = ConnectionRules.CanConnect(grid, Array.Empty<Connector>(),
            (0, 0), PortSide.Top, (0, 1), PortSide.Bottom, out var compoundError);

        Assert.That(atomConnected, Is.True, atomError);
        Assert.That(compoundConnected, Is.True, compoundError);
    }

    [Test]
    public void ConnectionRules_CompoundEnhancer_TwoAtomSources_AreRejected()
    {
        var grid = new ComponentGrid();
        grid.TryPlace(new AtomProducer((0, 0)));
        grid.TryPlace(new AtomProducer((0, 1)));
        grid.TryPlace(new CompoundEnhancer((1, 0)));
        var existing = new[]
        {
            new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
        };

        var connected = ConnectionRules.CanConnect(grid, existing,
            (0, 1), PortSide.Right, (1, 0), PortSide.Bottom, out var error);

        Assert.That(connected, Is.False);
        Assert.That(error, Is.EqualTo("CH requires one atom input and one compound input"));
    }

    [Test]
    public void ConnectionRules_CompoundEnhancer_TwoCompoundSources_AreRejected()
    {
        var grid = new ComponentGrid();
        grid.TryPlace(new AtomicFuser((0, 0)));
        grid.TryPlace(new AtomicFuser((0, 1)));
        grid.TryPlace(new CompoundEnhancer((1, 0)));
        var existing = new[]
        {
            new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
        };

        var connected = ConnectionRules.CanConnect(grid, existing,
            (0, 1), PortSide.Right, (1, 0), PortSide.Bottom, out var error);

        Assert.That(connected, Is.False);
        Assert.That(error, Is.EqualTo("CH requires one atom input and one compound input"));
    }

    [Test]
    public void ConnectionRules_CompoundEnhancer_TwoGenericSources_AreAccepted()
    {
        var grid = new ComponentGrid();
        grid.TryPlace(new MatterContainer((0, 0)));
        grid.TryPlace(new MatterContainer((0, 1)));
        grid.TryPlace(new CompoundEnhancer((1, 0)));
        var existing = new[]
        {
            new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
        };

        var connected = ConnectionRules.CanConnect(grid, existing,
            (0, 1), PortSide.Right, (1, 0), PortSide.Bottom, out var error);

        Assert.That(connected, Is.True, error);
    }

    [Test]
    public void GameTick_ContainerOutput_AtomToCompoundOnlyInput_StaysInContainer()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(Atom(5));
        var target = new CompoundNumberFilter((1, 0));
        var tick = new GameTick(
            new Component[] { source, target },
            mediator: null,
            new[]
            {
                new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
            });

        tick.Tick(0.1);

        Assert.That(source.Count, Is.EqualTo(1));
        Assert.That(source.Items[0].Atoms[0].Atom.NucleusNumber, Is.EqualTo(5));
        Assert.That(target.PendingCount, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_ContainerOutput_CompoundToAtomOnlyInput_StaysInContainer()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(Pair());
        var target = new ElectronFilterComponent((1, 0));
        var tick = new GameTick(
            new Component[] { source, target },
            mediator: null,
            new[]
            {
                new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
            });

        tick.Tick(0.1);

        Assert.That(source.Count, Is.EqualTo(1));
        Assert.That(source.Items[0].Atoms.Count, Is.EqualTo(2));
        Assert.That(target.PendingCount, Is.EqualTo(0));
    }

    [Test]
    public void GameTick_SplitterOutput_IncompatibleMatter_StaysQueued()
    {
        var splitter = new SplitterComponent((0, 0));
        splitter.EnqueueInput(Pair());
        var target = new ElectronFilterComponent((1, 0));
        var tick = new GameTick(
            new Component[] { splitter, target },
            mediator: null,
            new[]
            {
                new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left,
                    Array.Empty<(int X, int Y)>(), 0)
            });

        tick.Tick(0.1);

        Assert.That(splitter.OutputCountAt(0), Is.EqualTo(1));
        Assert.That(target.PendingCount, Is.EqualTo(0));
    }

    private static Compound Atom(int nucleus) => new(new Atom(0, 0, 0, 0, nucleus));

    private static Compound Pair()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 5), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 6), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        return compound;
    }
}

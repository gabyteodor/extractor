// File: CompoundEnhancerTests.cs
// Purpose: Unit tests for the CH (Compound Enhancer) component.
// Spec: Section 4.4 - Enhancer Components
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using System;
using System.Collections.Generic;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class CompoundEnhancerTests
{
    [Test]
    public void CompoundEnhancer_Constructor_HasExpectedMetadata()
    {
        var enhancer = new CompoundEnhancer((0, 0));

        Assert.That(enhancer.TypeId, Is.EqualTo("CH"));
        Assert.That(enhancer.MaxConnectors, Is.EqualTo(3));
        Assert.That(enhancer.State, Is.EqualTo(ComponentState.Idle));
        Assert.That(enhancer.ProcessingTimeSeconds, Is.EqualTo(1.0).Within(0.001));
        Assert.That(enhancer.PendingCount, Is.EqualTo(0));
    }

    [Test]
    public void FindPossibleLinks_RightSide_ReturnsPlacement()
    {
        var compound = CompoundOf((new Atom(0, 2, 0, 0, 5), 0, 0));
        var atom = new Atom(0, 0, 0, 2, 7);

        var links = CompoundEnhancer.FindPossibleLinks(compound, atom);

        Assert.That(links.Count, Is.EqualTo(1));
        Assert.That(links[0].From, Is.EqualTo((0, 0)));
        Assert.That(links[0].To, Is.EqualTo((1, 0)));
        Assert.That(links[0].Strength, Is.EqualTo(2));
    }

    [Test]
    public void FindPossibleLinks_TopSide_PlacesAtomAbove()
    {
        var compound = CompoundOf((new Atom(3, 0, 0, 0, 5), 0, 0));
        var atom = new Atom(0, 0, 3, 0, 7);

        var links = CompoundEnhancer.FindPossibleLinks(compound, atom);

        Assert.That(links.Count, Is.EqualTo(1));
        Assert.That(links[0].From, Is.EqualTo((0, 0)));
        Assert.That(links[0].To, Is.EqualTo((0, 1)));
        Assert.That(links[0].Strength, Is.EqualTo(3));
    }

    [Test]
    public void FindPossibleLinks_MismatchedElectronCounts_ReturnsEmpty()
    {
        var compound = CompoundOf((new Atom(0, 2, 0, 0, 5), 0, 0));
        var atom = new Atom(0, 0, 0, 3, 7);

        Assert.That(CompoundEnhancer.FindPossibleLinks(compound, atom), Is.Empty);
    }

    [Test]
    public void FindPossibleLinks_ZeroElectronSide_ReturnsEmpty()
    {
        var compound = CompoundOf((new Atom(0, 0, 0, 0, 5), 0, 0));
        var atom = new Atom(0, 0, 0, 0, 7);

        Assert.That(CompoundEnhancer.FindPossibleLinks(compound, atom), Is.Empty);
    }

    [Test]
    public void FindPossibleLinks_BondedSide_ReturnsEmpty()
    {
        var compound = LinkableCompound();
        var atom = new Atom(0, 0, 0, 1, 7);

        Assert.That(CompoundEnhancer.FindPossibleLinks(compound, atom), Is.Empty);
    }

    [Test]
    public void FindPossibleLinks_OccupiedAdjacentCell_ReturnsEmpty()
    {
        var compound = CompoundOf(
            (new Atom(0, 2, 0, 0, 5), 0, 0),
            (new Atom(1, 1, 1, 1, 6), 1, 0));
        var atom = new Atom(0, 0, 0, 2, 7);

        Assert.That(CompoundEnhancer.FindPossibleLinks(compound, atom), Is.Empty);
    }

    [Test]
    public void FindPossibleLinks_MultipleMatches_ReturnsEveryPlacement()
    {
        var compound = CompoundOf((new Atom(2, 2, 0, 0, 5), 0, 0));
        var atom = new Atom(0, 0, 2, 2, 7);

        var links = CompoundEnhancer.FindPossibleLinks(compound, atom);

        Assert.That(links.Count, Is.EqualTo(2));
        Assert.That(links.Select(link => link.To),
            Is.EquivalentTo(new[] { (0, 1), (1, 0) }));
    }

    [Test]
    public void Enhance_SinglePossibleLink_JoinsAtomAndLeavesInputUnchanged()
    {
        var compound = CompoundOf((new Atom(0, 2, 0, 0, 5), 0, 0));
        var atom = new Atom(0, 0, 0, 2, 7);

        var result = CompoundEnhancer.Enhance(compound, atom);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.Not.SameAs(compound));
        Assert.That(compound.Atoms.Count, Is.EqualTo(1));
        Assert.That(compound.Bonds.Count, Is.EqualTo(0));
        Assert.That(result!.Atoms.Count, Is.EqualTo(2));
        Assert.That(result.Bonds.Count, Is.EqualTo(1));
        Assert.That(result.Bonds[0].Strength, Is.EqualTo(2));
        Assert.That(result.Atoms[0].Atom.NucleusNumber, Is.EqualTo(5));
        Assert.That(result.Atoms[1].Atom.NucleusNumber, Is.EqualTo(7));
        Assert.That(result.Atoms[0].Atom.Right, Is.EqualTo(2));
        Assert.That(result.Atoms[1].Atom.Left, Is.EqualTo(2));
    }

    [Test]
    public void Enhance_NoPossibleLink_ReturnsNull()
    {
        var compound = CompoundOf((new Atom(0, 2, 0, 0, 5), 0, 0));
        var atom = new Atom(0, 0, 0, 1, 7);

        Assert.That(CompoundEnhancer.Enhance(compound, atom), Is.Null);
        Assert.That(CompoundEnhancer.TryLink(compound, atom, out var result), Is.False);
        Assert.That(result, Is.Null);
    }

    [Test]
    public void TryLink_MultiplePossibleLinks_ChoosesOneValidLink()
    {
        var compound = CompoundOf((new Atom(2, 2, 0, 0, 5), 0, 0));
        var atom = new Atom(0, 0, 2, 2, 7);

        var result = CompoundEnhancer.Enhance(compound, atom);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Atoms.Count, Is.EqualTo(2));
        Assert.That(result.Bonds.Count, Is.EqualTo(1));
        Assert.That(result.Bonds[0].Strength, Is.EqualTo(2));
        Assert.That(result.Atoms.Select(positioned => (positioned.X, positioned.Y)),
            Is.EquivalentTo(new[] { (0, 0), (1, 0) })
                .Or.EquivalentTo(new[] { (0, 0), (0, -1) }));
    }

    [Test]
    public void Update_BeforeProcessingTime_ProducesNoOutput()
    {
        var enhancer = new CompoundEnhancer((0, 0));
        enhancer.EnqueueInput(LinkableCompound());
        enhancer.EnqueueInput(new Atom(0, 0, 0, 3, 7));

        enhancer.Update(CompoundEnhancer.BaseProcessingTimeSeconds - 0.01);

        Assert.That(enhancer.TryTakeOutput(out _), Is.False);
        Assert.That(enhancer.PendingAtoms, Is.EqualTo(1));
        Assert.That(enhancer.PendingCompounds, Is.EqualTo(1));
        Assert.That(enhancer.IsProcessing, Is.True);
    }

    [Test]
    public void Update_AfterProcessingTime_ProducesJoinedCompoundAndPreview()
    {
        var enhancer = new CompoundEnhancer((0, 0));
        enhancer.EnqueueInput(LinkableCompound());
        enhancer.EnqueueInput(new Atom(0, 0, 0, 3, 7));

        enhancer.Update(CompoundEnhancer.BaseProcessingTimeSeconds);

        Assert.That(enhancer.TryTakeOutput(out var output), Is.True);
        Assert.That(output!.Atoms.Count, Is.EqualTo(3));
        Assert.That(output.Bonds.Count, Is.EqualTo(2));
        Assert.That(enhancer.LastEnhanced, Is.SameAs(output));
        Assert.That(enhancer.TryTakeOutput(out _), Is.False);
        Assert.That(enhancer.PendingCount, Is.EqualTo(0));
    }

    [Test]
    public void Update_NoPossibleLink_DropsAtomAndKeepsCompoundWaiting()
    {
        var enhancer = new CompoundEnhancer((0, 0));
        enhancer.EnqueueInput(LinkableCompound());
        enhancer.EnqueueInput(new Atom(0, 0, 0, 2, 9));

        enhancer.Update(CompoundEnhancer.BaseProcessingTimeSeconds);

        Assert.That(enhancer.TryTakeOutput(out _), Is.False);
        Assert.That(enhancer.LastEnhanced, Is.Null);
        Assert.That(enhancer.WaitingCompound, Is.Not.Null);
        Assert.That(enhancer.PendingAtoms, Is.EqualTo(0));
        Assert.That(enhancer.PendingCompounds, Is.EqualTo(1));
        Assert.That(enhancer.State, Is.EqualTo(ComponentState.WaitingInput));

        enhancer.EnqueueInput(new Atom(0, 0, 0, 3, 7));
        enhancer.Update(CompoundEnhancer.BaseProcessingTimeSeconds);

        Assert.That(enhancer.TryTakeOutput(out var output), Is.True);
        Assert.That(output!.Atoms.Count, Is.EqualTo(3));
        Assert.That(enhancer.WaitingCompound, Is.Null);
        Assert.That(enhancer.LastEnhanced, Is.SameAs(output));
    }

    [Test]
    public void Update_TwoOperations_EachAttemptTakesOneSecond()
    {
        var enhancer = new CompoundEnhancer((0, 0));
        enhancer.EnqueueInput(LinkableCompound());
        enhancer.EnqueueInput(new Atom(0, 0, 0, 2, 9));
        enhancer.EnqueueInput(new Atom(0, 0, 0, 3, 7));

        enhancer.Update(CompoundEnhancer.BaseProcessingTimeSeconds * 2);

        Assert.That(enhancer.TryTakeOutput(out var output), Is.True);
        Assert.That(output!.Atoms.Count, Is.EqualTo(3));
        Assert.That(enhancer.LastEnhanced, Is.SameAs(output));
    }

    [Test]
    public void Update_AtomArrivesBeforeCompound_ProcessesAfterBothAvailable()
    {
        var enhancer = new CompoundEnhancer((0, 0));
        enhancer.EnqueueInput(new Atom(0, 0, 0, 3, 7));

        enhancer.Update(0.5);
        Assert.That(enhancer.PendingAtoms, Is.EqualTo(1));
        Assert.That(enhancer.PendingCompounds, Is.EqualTo(0));

        enhancer.EnqueueInput(LinkableCompound());
        enhancer.Update(0.5);
        Assert.That(enhancer.TryTakeOutput(out _), Is.False);

        enhancer.Update(0.5);
        Assert.That(enhancer.TryTakeOutput(out var output), Is.True);
        Assert.That(output!.Atoms.Count, Is.EqualTo(3));
    }

    [Test]
    public void TryTakeOutput_Empty_ReturnsFalse()
    {
        var enhancer = new CompoundEnhancer((0, 0));

        Assert.That(enhancer.TryTakeOutput(out var matter), Is.False);
        Assert.That(matter, Is.Null);
    }

    [Test]
    public void Update_FailedLinkAfterSuccess_KeepsLastSuccessfulPreview()
    {
        var enhancer = new CompoundEnhancer((0, 0));
        var compound = LinkableCompound();
        enhancer.EnqueueInput(compound);
        enhancer.EnqueueInput(new Atom(0, 0, 0, 3, 7));
        enhancer.Update(CompoundEnhancer.BaseProcessingTimeSeconds);
        var first = enhancer.LastEnhanced;

        enhancer.EnqueueInput(LinkableCompound());
        enhancer.EnqueueInput(new Atom(0, 0, 0, 2, 9));
        enhancer.Update(CompoundEnhancer.BaseProcessingTimeSeconds);

        Assert.That(first, Is.Not.Null);
        Assert.That(enhancer.LastEnhanced, Is.SameAs(first));
        Assert.That(enhancer.TryTakeOutput(out var output), Is.True);
        Assert.That(output, Is.SameAs(first));
        Assert.That(enhancer.TryTakeOutput(out _), Is.False);
        Assert.That(enhancer.CurrentCompound, Is.Not.Null);
        Assert.That(enhancer.CurrentCompound!.Atoms.Count, Is.EqualTo(2));
    }

    [Test]
    public void CurrentCompound_DuringProcessing_ReturnsInFlightCompound()
    {
        var enhancer = new CompoundEnhancer((0, 0));
        enhancer.EnqueueInput(LinkableCompound());
        enhancer.EnqueueInput(new Atom(0, 0, 0, 3, 7));

        enhancer.Update(0.5);

        Assert.That(enhancer.CurrentCompound, Is.Not.Null);
        Assert.That(enhancer.CurrentCompound!.Atoms.Count, Is.EqualTo(2));
        Assert.That(enhancer.WaitingCompound, Is.Null);
    }

    [Test]
    public void CurrentCompound_Queued_ReturnsNextCompound()
    {
        var enhancer = new CompoundEnhancer((0, 0));
        enhancer.EnqueueInput(LinkableCompound());

        Assert.That(enhancer.CurrentCompound, Is.Not.Null);
        Assert.That(enhancer.CurrentCompound!.Atoms.Count, Is.EqualTo(2));
    }

    [Test]
    public void ComponentFactory_Ch_CreatesCompoundEnhancer()
    {
        var entry = ComponentCatalog.Find("CH");
        Assert.That(entry, Is.Not.Null);

        var component = ComponentFactory.Create(entry!, (2, 3));

        Assert.That(component, Is.InstanceOf<CompoundEnhancer>());
        Assert.That(component.TypeId, Is.EqualTo("CH"));
        Assert.That(component.Position, Is.EqualTo((2, 3)));
    }

    [Test]
    public void ConnectionRules_CompoundEnhancerOutput_RejectsAtomOnlyInput()
    {
        var grid = new ComponentGrid();
        grid.TryPlace(new CompoundEnhancer((0, 0)));
        grid.TryPlace(new ElectronFilterComponent((1, 0)));

        var connected = ConnectionRules.CanConnect(grid, Array.Empty<Connector>(),
            (0, 0), PortSide.Right, (1, 0), PortSide.Left, out var error);

        Assert.That(connected, Is.False);
        Assert.That(error, Is.EqualTo("EF cannot accept output from CH: incompatible port types"));
    }

    [Test]
    public void ConnectionRules_ThirdInput_RejectedByInputLimit()
    {
        var grid = new ComponentGrid();
        var enhancer = new CompoundEnhancer((1, 1));
        grid.TryPlace(new MatterContainer((0, 1)));
        grid.TryPlace(new MatterContainer((1, 0)));
        grid.TryPlace(new MatterContainer((1, 2)));
        grid.TryPlace(enhancer);
        var existing = new[]
        {
            new Connector((0, 1), PortSide.Right, (1, 1), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new Connector((1, 0), PortSide.Top, (1, 1), PortSide.Bottom, Array.Empty<(int X, int Y)>())
        };

        var connected = ConnectionRules.CanConnect(grid, existing,
            (1, 2), PortSide.Bottom, (1, 1), PortSide.Top, out var error);

        Assert.That(connected, Is.False);
        Assert.That(error, Is.EqualTo("CH is at its maximum input limit (2)"));
    }

    [Test]
    public void GameTick_CompoundEnhancer_BeforeOneSecond_DoesNotProduceOutput()
    {
        var compoundSource = new MatterContainer((0, 0));
        compoundSource.TryAdd(LinkableCompound());
        var atomSource = new MatterContainer((0, 1));
        atomSource.TryAdd(new Compound(new Atom(0, 0, 0, 3, 7)));
        var enhancer = new CompoundEnhancer((1, 0));
        var target = new MatterContainer((2, 0));
        var components = new Component[] { compoundSource, atomSource, enhancer, target };
        var connectors = new[]
        {
            new Connector(compoundSource.Position, PortSide.Right, enhancer.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>()),
            new Connector(atomSource.Position, PortSide.Top, enhancer.Position, PortSide.Bottom,
                Array.Empty<(int X, int Y)>()),
            new Connector(enhancer.Position, PortSide.Right, target.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(0.9);

        Assert.That(target.Count, Is.EqualTo(0));
        Assert.That(enhancer.PendingCount, Is.EqualTo(2));
        Assert.That(enhancer.PendingAtoms, Is.EqualTo(1));
        Assert.That(enhancer.PendingCompounds, Is.EqualTo(1));
        Assert.That(enhancer.IsProcessing, Is.True);

        tick.Tick(0.2);

        Assert.That(target.Count, Is.EqualTo(1));
        Assert.That(target.Items[0].Atoms.Count, Is.EqualTo(3));
    }

    [Test]
    public void GameTick_CompoundEnhancer_AcceptsAtomDirectlyFromAtomProducer()
    {
        var emitter = new ElectronEmitter((0, 2));
        var producer = new AtomProducer((1, 2));
        producer.TryAddNucleus(5);
        var compoundSource = new MatterContainer((1, 1));
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 5), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 6), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        compoundSource.TryAdd(compound);
        var enhancer = new CompoundEnhancer((2, 2));
        var target = new MatterContainer((3, 2));
        var components = new Component[] { emitter, producer, compoundSource, enhancer, target };
        var connectors = new[]
        {
            new Connector(emitter.Position, PortSide.Bottom, producer.Position, PortSide.Top,
                Array.Empty<(int X, int Y)>()),
            new Connector(producer.Position, PortSide.Right, enhancer.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>()),
            new Connector(compoundSource.Position, PortSide.Right, enhancer.Position, PortSide.Bottom,
                Array.Empty<(int X, int Y)>()),
            new Connector(enhancer.Position, PortSide.Right, target.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(2.2);

        Assert.That(compoundSource.Count, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
        Assert.That(target.Items[0].Atoms.Count, Is.EqualTo(3));
        Assert.That(target.Items[0].Bonds.Count, Is.EqualTo(2));
        Assert.That(enhancer.LastEnhanced, Is.Not.Null);
    }

    [Test]
    public void GameSaveSerializer_RoundTrip_RestoresCompoundEnhancer()
    {
        var enhancer = new CompoundEnhancer((3, 4));

        var data = GameSaveSerializer.CaptureComponent(enhancer);
        var restored = GameSaveSerializer.RestoreComponent(data);

        Assert.That(restored, Is.InstanceOf<CompoundEnhancer>());
        Assert.That(restored.TypeId, Is.EqualTo("CH"));
    }

    [Test]
    public void ComponentCloner_CreatesFreshCompoundEnhancer()
    {
        var enhancer = new CompoundEnhancer((0, 0));

        var copy = ComponentCloner.CreateFreshCopy(enhancer, (9, 9));

        Assert.That(copy, Is.InstanceOf<CompoundEnhancer>());
        Assert.That(copy.Position, Is.EqualTo((9, 9)));
    }

    [Test]
    public void ConnectionRules_AtomAndCompoundInputs_AreAccepted()
    {
        var grid = new ComponentGrid();
        grid.TryPlace(new AtomProducer((0, 0)));
        grid.TryPlace(new MatterContainer((0, 1)));
        grid.TryPlace(new CompoundEnhancer((1, 0)));

        var atomConnected = ConnectionRules.CanConnect(grid, Array.Empty<Connector>(),
            (0, 0), PortSide.Right, (1, 0), PortSide.Left, out var atomError);
        var connectors = new[]
        {
            new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
        };
        var compoundConnected = ConnectionRules.CanConnect(grid, connectors,
            (0, 1), PortSide.Top, (1, 0), PortSide.Bottom, out var compoundError);

        Assert.That(atomConnected, Is.True, atomError);
        Assert.That(compoundConnected, Is.True, compoundError);
    }

    [Test]
    public void GameTick_CompoundEnhancer_JoinsAtomAndCompoundAndRoutesToContainer()
    {
        var compoundSource = new MatterContainer((0, 0));
        compoundSource.TryAdd(LinkableCompound());
        var atomSource = new MatterContainer((0, 1));
        atomSource.TryAdd(new Compound(new Atom(0, 0, 0, 3, 7)));
        var enhancer = new CompoundEnhancer((1, 0));
        var target = new MatterContainer((2, 0));

        var components = new Component[] { compoundSource, atomSource, enhancer, target };
        var connectors = new[]
        {
            new Connector(compoundSource.Position, PortSide.Right, enhancer.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>()),
            new Connector(atomSource.Position, PortSide.Top, enhancer.Position, PortSide.Bottom,
                Array.Empty<(int X, int Y)>()),
            new Connector(enhancer.Position, PortSide.Right, target.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, mediator: null, connectors);
        var active = tick.Tick(CompoundEnhancer.BaseProcessingTimeSeconds + 0.1);

        Assert.That(active, Is.True);
        Assert.That(tick.ComponentsProcessed, Is.EqualTo(1));
        Assert.That(compoundSource.Count, Is.EqualTo(0));
        Assert.That(atomSource.Count, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
        Assert.That(target.Items[0].Atoms.Count, Is.EqualTo(3));
        Assert.That(target.Items[0].Bonds.Count, Is.EqualTo(2));
        Assert.That(enhancer.LastEnhanced, Is.Not.Null);
    }

    [Test]
    public void EnqueueInput_AtomQueueFull_StillAcceptsAndProcessesCompound()
    {
        var enhancer = new CompoundEnhancer((0, 0));
        for (var index = 0; index < CompoundEnhancer.InputCapacity; index++)
        {
            enhancer.EnqueueInput(new Atom(0, 0, 0, 3, 7));
        }

        Assert.That(enhancer.HasAtomRoom, Is.False);
        Assert.That(enhancer.HasCompoundRoom, Is.True);
        Assert.That(enhancer.HasInputRoom, Is.True);

        enhancer.EnqueueInput(LinkableCompound());
        enhancer.Update(CompoundEnhancer.BaseProcessingTimeSeconds);

        Assert.That(enhancer.TryTakeOutput(out var output), Is.True);
        Assert.That(output!.Atoms.Count, Is.EqualTo(3));
        Assert.That(enhancer.Log.Count, Is.EqualTo(1));
    }

    [Test]
    public void EnqueueInput_CompoundQueueFull_StillAcceptsAndProcessesAtom()
    {
        var enhancer = new CompoundEnhancer((0, 0));
        for (var index = 0; index < CompoundEnhancer.InputCapacity; index++)
        {
            enhancer.EnqueueInput(LinkableCompound());
        }

        Assert.That(enhancer.HasCompoundRoom, Is.False);
        Assert.That(enhancer.HasAtomRoom, Is.True);
        Assert.That(enhancer.HasInputRoom, Is.True);

        enhancer.EnqueueInput(new Atom(0, 0, 0, 3, 7));
        enhancer.Update(CompoundEnhancer.BaseProcessingTimeSeconds);

        Assert.That(enhancer.TryTakeOutput(out var output), Is.True);
        Assert.That(output!.Atoms.Count, Is.EqualTo(3));
        Assert.That(enhancer.Log.Count, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_CompoundEnhancer_AtomQueueFull_AcceptsCompoundFromContainer()
    {
        var compoundSource = new MatterContainer((0, 0));
        compoundSource.TryAdd(LinkableCompound());
        var enhancer = new CompoundEnhancer((1, 0));
        for (var index = 0; index < CompoundEnhancer.InputCapacity; index++)
        {
            enhancer.EnqueueInput(new Atom(0, 0, 0, 3, 7));
        }
        var target = new MatterContainer((2, 0));
        var components = new Component[] { compoundSource, enhancer, target };
        var connectors = new[]
        {
            new Connector(compoundSource.Position, PortSide.Right, enhancer.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>()),
            new Connector(enhancer.Position, PortSide.Right, target.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(2.2);

        Assert.That(compoundSource.Count, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
        Assert.That(target.Items[0].Atoms.Count, Is.EqualTo(3));
        Assert.That(enhancer.Log.Count, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_CompoundEnhancer_AtomQueueFull_AcceptsCompoundFromFilter()
    {
        var filter = new CompoundInertFilter((0, 0))
        {
            TimeReductionLevel = CompoundFilterComponent.MaximumTimeReductionLevel
        };
        filter.EnqueueInput(LinkableCompound());
        var enhancer = new CompoundEnhancer((1, 0));
        for (var index = 0; index < CompoundEnhancer.InputCapacity; index++)
        {
            enhancer.EnqueueInput(new Atom(0, 0, 0, 3, 7));
        }
        var target = new MatterContainer((2, 0));
        var components = new Component[] { filter, enhancer, target };
        var connectors = new[]
        {
            new Connector(filter.Position, PortSide.Right, enhancer.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>(), 1),
            new Connector(enhancer.Position, PortSide.Right, target.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(2.2);

        Assert.That(filter.FailCount, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
        Assert.That(target.Items[0].Atoms.Count, Is.EqualTo(3));
        Assert.That(enhancer.Log.Count, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_CompoundEnhancer_CompoundQueueFull_AcceptsAtomFromProducer()
    {
        var emitter = new ElectronEmitter((0, 2));
        var producer = new AtomProducer((1, 2));
        producer.TryAddNucleus(5);
        var enhancer = new CompoundEnhancer((2, 2));
        for (var index = 0; index < CompoundEnhancer.InputCapacity; index++)
        {
            enhancer.EnqueueInput(LinkableCompound());
        }
        var target = new MatterContainer((3, 2));
        var components = new Component[] { emitter, producer, enhancer, target };
        var atomConnector = new Connector(producer.Position, PortSide.Right, enhancer.Position, PortSide.Left,
            Array.Empty<(int X, int Y)>());
        var connectors = new[]
        {
            new Connector(emitter.Position, PortSide.Bottom, producer.Position, PortSide.Top,
                Array.Empty<(int X, int Y)>()),
            atomConnector,
            new Connector(enhancer.Position, PortSide.Right, target.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(2.2);

        Assert.That(tick.TransferredByConnector.GetValueOrDefault(atomConnector), Is.GreaterThan(0));
        Assert.That(enhancer.Log.Count, Is.GreaterThanOrEqualTo(1));
    }

    private static Compound LinkableCompound()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 5), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 3, 0, 1, 6), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        return compound;
    }

    private static Compound CompoundOf(params (Atom Atom, int X, int Y)[] atoms)
    {
        var compound = new Compound("*");
        foreach (var (atom, x, y) in atoms)
        {
            compound.Atoms.Add(new PositionedAtom(atom, x, y));
        }
        return compound;
    }
}

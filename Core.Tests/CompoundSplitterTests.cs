// File: CompoundSplitterTests.cs
// Purpose: Unit tests for compound splitting and the CSP (Compound Splitter) component.
// Spec: Sections 3.5.1 and 4.12 - Compound Split / Compound Splitter (CSP)
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class CompoundSplitterTests
{
    [Test]
    public void CompoundSplitter_Constructor_HasExpectedMetadata()
    {
        var splitter = new CompoundSplitter((2, 3));

        Assert.Multiple(() =>
        {
            Assert.That(splitter.TypeId, Is.EqualTo("CSP"));
            Assert.That(splitter.Tier, Is.EqualTo(1));
            Assert.That(splitter.MaxConnectors, Is.EqualTo(3));
            Assert.That(splitter.State, Is.EqualTo(ComponentState.Idle));
        });
    }

    [Test]
    public void Catalog_CompoundSplitter_AvailableAtStartInTransformation()
    {
        var entry = ComponentCatalog.Find("CSP");

        Assert.That(entry, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(entry!.Name, Is.EqualTo("Compound Splitter"));
            Assert.That(entry.Category, Is.EqualTo(ComponentCategory.Transformation));
            Assert.That(entry.AvailableAtStart, Is.True);
            Assert.That(entry.MaxConnectors, Is.EqualTo(3));
        });
    }

    [Test]
    public void FindBridgeBonds_Chain_ReturnsEveryBond()
    {
        Assert.That(CompoundSplitter.FindBridgeBonds(Chain(3)), Has.Count.EqualTo(2));
        Assert.That(CompoundSplitter.FindBridgeBonds(Chain(4)), Has.Count.EqualTo(3));
    }

    [Test]
    public void FindBridgeBonds_Cycle_ReturnsNone()
    {
        Assert.That(CompoundSplitter.FindBridgeBonds(Square()), Is.Empty);
    }

    [Test]
    public void FindBridgeBonds_CycleWithTail_ReturnsOnlyTailBond()
    {
        var compound = Square();
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 9), 2, 0));
        compound.Bonds.Add(new CompoundBond((1, 0), (2, 0), 1));

        var bridges = CompoundSplitter.FindBridgeBonds(compound);

        Assert.That(bridges, Has.Count.EqualTo(1));
        Assert.That(bridges[0].Strength, Is.EqualTo(1));
        Assert.That(bridges[0].From, Is.EqualTo((1, 0)).Or.EqualTo((2, 0)));
    }

    [Test]
    public void SplitBond_ChainEnd_BreaksIntoCompoundAndAtom()
    {
        var compound = Chain(3);
        var bond = compound.Bonds[1];

        var result = CompoundSplitter.SplitBond(compound, bond);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.DidSplit, Is.True);
            Assert.That(result.Pieces, Has.Count.EqualTo(2));
            Assert.That(result.Piece1!.Atoms, Has.Count.EqualTo(2));
            Assert.That(result.Piece1.Bonds, Has.Count.EqualTo(1));
            Assert.That(result.Piece2!.Atoms, Has.Count.EqualTo(1));
            Assert.That(result.Piece2.Bonds, Is.Empty);
            Assert.That(result.Piece2.Atoms[0].Atom.NucleusNumber, Is.EqualTo(3));
            Assert.That((result.Piece2.Atoms[0].X, result.Piece2.Atoms[0].Y), Is.EqualTo((0, 0)));
            Assert.That(compound.Atoms, Has.Count.EqualTo(3));
            Assert.That(compound.Bonds, Has.Count.EqualTo(2));
        });
    }

    [Test]
    public void SplitBond_ChainStart_ProducesAtomFirstAndCompoundSecond()
    {
        var compound = Chain(3);

        var result = CompoundSplitter.SplitBond(compound, compound.Bonds[0]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.DidSplit, Is.True);
            Assert.That(result.Piece1!.Atoms, Has.Count.EqualTo(1));
            Assert.That(result.Piece1.Atoms[0].Atom.NucleusNumber, Is.EqualTo(1));
            Assert.That(result.Piece1.Bonds, Is.Empty);
            Assert.That(result.Piece2!.Atoms, Has.Count.EqualTo(2));
            Assert.That(result.Piece2.Bonds, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void SplitBond_TwoAtomCompound_ReturnsTwoSingleAtoms()
    {
        var compound = Chain(2);

        var result = CompoundSplitter.SplitBond(compound, compound.Bonds[0]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.DidSplit, Is.True);
            Assert.That(result.Piece1!.Atoms, Has.Count.EqualTo(1));
            Assert.That(result.Piece2!.Atoms, Has.Count.EqualTo(1));
            Assert.That(result.Piece1.Bonds, Is.Empty);
            Assert.That(result.Piece2.Bonds, Is.Empty);
            Assert.That(result.Piece1.Atoms[0].Atom.NucleusNumber, Is.EqualTo(1));
            Assert.That(result.Piece2.Atoms[0].Atom.NucleusNumber, Is.EqualTo(2));
        });
    }

    [Test]
    public void SplitBond_CycleEdge_ReturnsFailed()
    {
        var compound = Square();

        var result = CompoundSplitter.SplitBond(compound, compound.Bonds[0]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.DidSplit, Is.False);
            Assert.That(result.Pieces, Is.Empty);
        });
    }

    [Test]
    public void SplitBond_UnknownBond_ReturnsFailed()
    {
        var compound = Chain(3);
        var unknown = new CompoundBond((0, 0), (0, 1), 1);

        var result = CompoundSplitter.SplitBond(compound, unknown);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Pieces, Is.Empty);
    }

    [Test]
    public void Split_NoBridge_PassesThroughOnePiece()
    {
        var compound = Square();

        var result = CompoundSplitter.Split(compound);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.DidSplit, Is.False);
            Assert.That(result.Pieces, Has.Count.EqualTo(1));
            Assert.That(result.Pieces[0].Atoms, Has.Count.EqualTo(4));
            Assert.That(result.Pieces[0].Bonds, Has.Count.EqualTo(4));
            Assert.That(result.Pieces[0], Is.Not.SameAs(compound));
        });
    }

    [Test]
    public void SplitBond_NormalizesEachPieceIndependently()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 1), 5, 7));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 2), 6, 7));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 3), 7, 7));
        compound.Bonds.Add(new CompoundBond((5, 7), (6, 7), 1));
        compound.Bonds.Add(new CompoundBond((6, 7), (7, 7), 1));

        var result = CompoundSplitter.SplitBond(compound, compound.Bonds[1]);

        Assert.Multiple(() =>
        {
            Assert.That((result.Piece1!.Atoms[0].X, result.Piece1.Atoms[0].Y), Is.EqualTo((0, 0)));
            Assert.That((result.Piece1.Atoms[1].X, result.Piece1.Atoms[1].Y), Is.EqualTo((1, 0)));
            Assert.That((result.Piece2!.Atoms[0].X, result.Piece2.Atoms[0].Y), Is.EqualTo((0, 0)));
            Assert.That(result.Piece2.Atoms[0].Atom.NucleusNumber, Is.EqualTo(3));
        });
    }

    [Test]
    public void EnqueueInput_SplitsIntoBothOutputRoles()
    {
        var splitter = new CompoundSplitter((0, 0));

        splitter.EnqueueInput(Chain(3));

        Assert.Multiple(() =>
        {
            Assert.That(splitter.OutputCountAt(0), Is.EqualTo(1));
            Assert.That(splitter.OutputCountAt(1), Is.EqualTo(1));
            Assert.That(splitter.InputCount, Is.Zero);
            Assert.That(splitter.LastPiece1, Is.Not.Null);
            Assert.That(splitter.LastPiece2, Is.Not.Null);
            Assert.That(splitter.LastPiece1!.Atoms.Count + splitter.LastPiece2!.Atoms.Count, Is.EqualTo(3));
        });
        Assert.That(splitter.TryTakeOutput(0, out var first), Is.True);
        Assert.That(splitter.TryTakeOutput(1, out var second), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(first, Is.Not.Null);
            Assert.That(second, Is.Not.Null);
            Assert.That(splitter.OutputCountAt(0), Is.Zero);
            Assert.That(splitter.OutputCountAt(1), Is.Zero);
        });
    }

    [Test]
    public void EnqueueInput_NoBridge_PassesThroughRole1Only()
    {
        var splitter = new CompoundSplitter((0, 0));

        splitter.EnqueueInput(Square());

        Assert.Multiple(() =>
        {
            Assert.That(splitter.OutputCountAt(0), Is.EqualTo(1));
            Assert.That(splitter.OutputCountAt(1), Is.Zero);
            Assert.That(splitter.LastPiece2, Is.Null);
            Assert.That(splitter.TryTakeOutput(0, out var passThrough), Is.True);
            Assert.That(passThrough!.Atoms, Has.Count.EqualTo(4));
        });
    }

    [Test]
    public void TryTakeOutput_InvalidRole_ReturnsFalse()
    {
        var splitter = new CompoundSplitter((0, 0));

        var taken = splitter.TryTakeOutput(2, out var matter);

        Assert.That(taken, Is.False);
        Assert.That(matter, Is.Null);
    }

    [Test]
    public void GameSaveSerializer_RoundTrip_PreservesCompoundSplitter()
    {
        var splitter = new CompoundSplitter((3, 4), 90);

        var restored = GameSaveSerializer.RestoreComponent(GameSaveSerializer.CaptureComponent(splitter));

        Assert.That(restored, Is.InstanceOf<CompoundSplitter>());
        Assert.Multiple(() =>
        {
            Assert.That(restored.TypeId, Is.EqualTo("CSP"));
            Assert.That(restored.Position, Is.EqualTo((3, 4)));
            Assert.That(restored.Rotation, Is.EqualTo(90));
        });
    }

    [Test]
    public void ComponentCloner_FreshCopy_CreatesCompoundSplitter()
    {
        var splitter = new CompoundSplitter((0, 0));

        var copy = ComponentCloner.CreateFreshCopy(splitter, (9, 9));

        Assert.That(copy, Is.InstanceOf<CompoundSplitter>());
        Assert.That(copy.Position, Is.EqualTo((9, 9)));
        Assert.That(copy.TypeId, Is.EqualTo("CSP"));
    }

    [Test]
    public void ConnectionRules_CompoundSplitter_AcceptsOnlyCompoundsAndHasTwoOutputRoles()
    {
        var grid = new ComponentGrid();
        grid.TryPlace(new AtomicFuser((0, 0)));
        grid.TryPlace(new AtomProducer((0, 1)));
        grid.TryPlace(new CompoundSplitter((1, 0)));
        grid.TryPlace(new ElectronFilterComponent((2, 0)));

        var fromCompound = ConnectionRules.CanConnect(grid, Array.Empty<Connector>(),
            (0, 0), PortSide.Right, (1, 0), PortSide.Left, out var compoundError);
        var fromAtom = ConnectionRules.CanConnect(grid, Array.Empty<Connector>(),
            (0, 1), PortSide.Right, (1, 0), PortSide.Top, out _);
        var toAtom = ConnectionRules.CanConnect(grid, Array.Empty<Connector>(),
            (1, 0), PortSide.Right, (2, 0), PortSide.Left, out var atomError);
        var slots = ConnectionRules.GetOutputSlots((1, 0), "CSP", Array.Empty<Connector>());

        Assert.Multiple(() =>
        {
            Assert.That(ConnectionRules.AcceptsCompound("CSP"), Is.True);
            Assert.That(ConnectionRules.AcceptsAtom("CSP"), Is.False);
            Assert.That(ConnectionRules.AcceptsMatter("CSP", Chain(2)), Is.True);
            Assert.That(ConnectionRules.AcceptsMatter("CSP", new Compound(new Atom(1, 0, 0, 0, 5))), Is.False);
            Assert.That(fromCompound, Is.True, compoundError);
            Assert.That(fromAtom, Is.False);
            Assert.That(toAtom, Is.True, atomError);
            Assert.That(slots, Has.Length.EqualTo(2));
        });
    }

    [Test]
    public void GameTick_CompoundSplitter_RoutesPiecesToFixedOutputRoles()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(Chain(3));
        var splitter = new CompoundSplitter((1, 0));
        var first = new MatterContainer((2, 0));
        var second = new MatterContainer((1, 1));

        var components = new List<Component> { source, splitter, first, second };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            // Listed out of order to verify the fixed output role slots are honored.
            new((1, 0), PortSide.Bottom, (1, 1), PortSide.Top, Array.Empty<(int X, int Y)>(), 1),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0)
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(source.Count, Is.Zero);
            Assert.That(splitter.InputCount, Is.Zero);
            Assert.That(splitter.OutputCount, Is.Zero);
            Assert.That(first.Count, Is.EqualTo(1));
            Assert.That(second.Count, Is.EqualTo(1));
            Assert.That(first.Items[0].Atoms.Count + second.Items[0].Atoms.Count, Is.EqualTo(3));
        });
    }

    [Test]
    public void GameTick_CompoundSplitter_AtomPieceRoutesToAtomOnlyInput()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(Chain(2));
        var splitter = new CompoundSplitter((1, 0));
        var filter = new ElectronFilterComponent((2, 0));

        var components = new List<Component> { source, splitter, filter };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0)
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(0.1);

        Assert.That(source.Count, Is.Zero);
        Assert.That(filter.PendingCount, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_CompoundSplitter_BlockedPieceWaitsWhileOtherRoleRoutes()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(Chain(3));
        var splitter = new CompoundSplitter((1, 0));
        var blocked = new MatterContainer((2, 0), capacity: 1);
        blocked.TryAdd(new Compound(new Atom(0, 0, 0, 0, 99)));
        var available = new MatterContainer((1, 1));

        var components = new List<Component> { source, splitter, blocked, available };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0),
            new((1, 0), PortSide.Bottom, (1, 1), PortSide.Top, Array.Empty<(int X, int Y)>(), 1)
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(source.Count, Is.Zero);
            Assert.That(blocked.Count, Is.EqualTo(1));
            Assert.That(available.Count, Is.EqualTo(1));
            Assert.That(splitter.OutputCountAt(0), Is.EqualTo(1));
            Assert.That(splitter.OutputCountAt(1), Is.Zero);
        });
    }

    [Test]
    public void GameTick_CompoundProducer_FeedsCompoundSplitter()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(Chain(3));
        var enhancer = new LinkEnhancer((1, 0));
        var splitter = new CompoundSplitter((2, 0));
        var first = new MatterContainer((3, 0));
        var second = new MatterContainer((2, 1));

        var components = new List<Component> { source, enhancer, splitter, first, second };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((2, 0), PortSide.Right, (3, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0),
            new((2, 0), PortSide.Bottom, (2, 1), PortSide.Top, Array.Empty<(int X, int Y)>(), 1)
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(LinkEnhancer.BaseProcessingTimeSeconds + 0.1);

        Assert.Multiple(() =>
        {
            Assert.That(source.Count, Is.Zero);
            Assert.That(first.Count + second.Count, Is.EqualTo(2));
            Assert.That(first.Items.Concat(second.Items).Sum(item => item.Atoms.Count), Is.EqualTo(3));
        });
    }

    [Test]
    public void GameTick_CompoundSplitter_NoBridgePassesThroughPieceOne()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(Square());
        var splitter = new CompoundSplitter((1, 0));
        var first = new MatterContainer((2, 0));
        var second = new MatterContainer((1, 1));

        var components = new List<Component> { source, splitter, first, second };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0),
            new((1, 0), PortSide.Bottom, (1, 1), PortSide.Top, Array.Empty<(int X, int Y)>(), 1)
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(source.Count, Is.Zero);
            Assert.That(first.Count, Is.EqualTo(1));
            Assert.That(first.Items[0].Atoms, Has.Count.EqualTo(4));
            Assert.That(second.Count, Is.Zero);
        });
    }

    private static Compound Chain(int length)
    {
        var compound = new Compound("*-*");
        for (var index = 0; index < length; index++)
        {
            var atom = new Atom(0, index < length - 1 ? 1 : 0, 0, index > 0 ? 1 : 0, index + 1);
            compound.Atoms.Add(new PositionedAtom(atom, index, 0));
        }
        for (var index = 0; index < length - 1; index++)
            compound.Bonds.Add(new CompoundBond((index, 0), (index + 1, 0), 1));
        return compound;
    }

    private static Compound Square()
    {
        var compound = new Compound("*");
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 1, 1, 0, 1), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 1, 2), 1, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 1, 3), 1, -1));
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 0, 0, 4), 0, -1));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        compound.Bonds.Add(new CompoundBond((1, 0), (1, -1), 1));
        compound.Bonds.Add(new CompoundBond((1, -1), (0, -1), 1));
        compound.Bonds.Add(new CompoundBond((0, -1), (0, 0), 1));
        return compound;
    }
}

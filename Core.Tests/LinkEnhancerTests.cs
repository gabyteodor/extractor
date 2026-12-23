// File: LinkEnhancerTests.cs
// Purpose: Unit tests for the LE (Link Enhancer) component.
// Spec: Section 4.4 - Enhancer Components
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using System;
using System.Collections.Generic;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class LinkEnhancerTests
{
    [Test]
    public void LinkEnhancer_Constructor_HasExpectedMetadata()
    {
        var enhancer = new LinkEnhancer((0, 0));

        Assert.That(enhancer.TypeId, Is.EqualTo("LE"));
        Assert.That(enhancer.MaxConnectors, Is.EqualTo(2));
        Assert.That(enhancer.State, Is.EqualTo(ComponentState.Idle));
        Assert.That(enhancer.PendingCount, Is.EqualTo(0));
    }

    [Test]
    public void FindPossibleLinks_HorizontalAdjacency_ReturnsMatchingLink()
    {
        var compound = CompoundOf(
            (new Atom(0, 2, 0, 0, 5), 0, 0),
            (new Atom(0, 0, 0, 2, 5), 1, 0));

        var links = LinkEnhancer.FindPossibleLinks(compound);

        Assert.That(links.Count, Is.EqualTo(1));
        Assert.That(links[0].From, Is.EqualTo((0, 0)));
        Assert.That(links[0].To, Is.EqualTo((1, 0)));
        Assert.That(links[0].Strength, Is.EqualTo(2));
    }

    [Test]
    public void FindPossibleLinks_VerticalAdjacency_UsesTopBottomSides()
    {
        var compound = CompoundOf(
            (new Atom(3, 0, 0, 0, 5), 0, 0),
            (new Atom(0, 0, 3, 0, 5), 0, 1));

        var links = LinkEnhancer.FindPossibleLinks(compound);

        Assert.That(links.Count, Is.EqualTo(1));
        Assert.That(links[0].Strength, Is.EqualTo(3));
    }

    [Test]
    public void FindPossibleLinks_MismatchedElectronCounts_ReturnsEmpty()
    {
        var compound = CompoundOf(
            (new Atom(0, 2, 0, 0, 5), 0, 0),
            (new Atom(0, 0, 0, 3, 5), 1, 0));

        Assert.That(LinkEnhancer.FindPossibleLinks(compound), Is.Empty);
    }

    [Test]
    public void FindPossibleLinks_ZeroElectronSide_ReturnsEmpty()
    {
        var compound = CompoundOf(
            (new Atom(0, 0, 0, 0, 5), 0, 0),
            (new Atom(0, 0, 0, 0, 5), 1, 0));

        Assert.That(LinkEnhancer.FindPossibleLinks(compound), Is.Empty);
    }

    [Test]
    public void FindPossibleLinks_AlreadyBondedPair_ReturnsEmpty()
    {
        var compound = CompoundOf(
            (new Atom(0, 1, 0, 0, 5), 0, 0),
            (new Atom(0, 0, 0, 1, 5), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));

        Assert.That(LinkEnhancer.FindPossibleLinks(compound), Is.Empty);
    }

    [Test]
    public void FindPossibleLinks_NonAdjacentAtoms_ReturnsEmpty()
    {
        var compound = CompoundOf(
            (new Atom(0, 2, 0, 0, 5), 0, 0),
            (new Atom(0, 0, 0, 2, 5), 2, 0));

        Assert.That(LinkEnhancer.FindPossibleLinks(compound), Is.Empty);
    }

    [Test]
    public void FindPossibleLinks_DiagonalAtoms_ReturnsEmpty()
    {
        var compound = CompoundOf(
            (new Atom(0, 2, 0, 0, 5), 0, 0),
            (new Atom(0, 0, 0, 2, 5), 1, 1));

        Assert.That(LinkEnhancer.FindPossibleLinks(compound), Is.Empty);
    }

    [Test]
    public void Enhance_SinglePossibleLink_AddsBondAndLeavesInputUnchanged()
    {
        var compound = CompoundOf(
            (new Atom(0, 2, 0, 0, 5), 0, 0),
            (new Atom(0, 0, 0, 2, 5), 1, 0));

        var result = LinkEnhancer.Enhance(compound);

        Assert.That(result, Is.Not.SameAs(compound));
        Assert.That(compound.Bonds.Count, Is.EqualTo(0));
        Assert.That(result.Atoms.Count, Is.EqualTo(2));
        Assert.That(result.Bonds.Count, Is.EqualTo(1));
        Assert.That(result.Bonds[0].Strength, Is.EqualTo(2));
        Assert.That(result.Atoms[0].Atom.Right, Is.EqualTo(2));
        Assert.That(result.Atoms[1].Atom.Left, Is.EqualTo(2));
    }

    [Test]
    public void Enhance_NoPossibleLink_ReturnsUnchangedCopy()
    {
        var compound = CompoundOf(
            (new Atom(0, 0, 0, 0, 5), 0, 0),
            (new Atom(0, 0, 0, 0, 5), 1, 0));

        var result = LinkEnhancer.Enhance(compound);

        Assert.That(result, Is.Not.SameAs(compound));
        Assert.That(result.Atoms.Count, Is.EqualTo(compound.Atoms.Count));
        Assert.That(result.Bonds.Count, Is.EqualTo(compound.Bonds.Count));
    }

    [Test]
    public void Enhance_MultiplePossibleLinks_AddsExactlyOne()
    {
        var compound = CompoundOf(
            (new Atom(0, 1, 0, 0, 5), 0, 0),
            (new Atom(0, 1, 0, 1, 5), 1, 0),
            (new Atom(0, 0, 0, 1, 5), 2, 0));

        var result = LinkEnhancer.Enhance(compound);

        Assert.That(result.Bonds.Count, Is.EqualTo(1));
        Assert.That(CanonicalPair(result.Bonds[0]),
            Is.AnyOf(((0, 0), (1, 0)), ((1, 0), (2, 0))));
    }

    [Test]
    public void Update_BeforeProcessingTime_ProducesNoOutput()
    {
        var enhancer = new LinkEnhancer((0, 0));
        enhancer.EnqueueInput(LinkableCompound());

        enhancer.Update(LinkEnhancer.BaseProcessingTimeSeconds - 0.1);

        Assert.That(enhancer.TryTakeOutput(out _), Is.False);
        Assert.That(enhancer.PendingCount, Is.EqualTo(1));
    }

    [Test]
    public void Update_AfterProcessingTime_ProducesEnhancedCompound()
    {
        var enhancer = new LinkEnhancer((0, 0));
        enhancer.EnqueueInput(LinkableCompound());

        enhancer.Update(LinkEnhancer.BaseProcessingTimeSeconds);

        Assert.That(enhancer.TryTakeOutput(out var output), Is.True);
        Assert.That(output!.Bonds.Count, Is.EqualTo(1));
        Assert.That(enhancer.LastEnhanced, Is.SameAs(output));
        Assert.That(enhancer.TryTakeOutput(out _), Is.False);
    }

    [Test]
    public void Update_NoPossibleLink_PassesCompoundThrough()
    {
        var enhancer = new LinkEnhancer((0, 0));
        enhancer.EnqueueInput(CompoundOf(
            (new Atom(0, 0, 0, 0, 5), 0, 0),
            (new Atom(0, 0, 0, 0, 5), 1, 0)));

        enhancer.Update(LinkEnhancer.BaseProcessingTimeSeconds);

        Assert.That(enhancer.TryTakeOutput(out var output), Is.True);
        Assert.That(output!.Bonds.Count, Is.EqualTo(0));
    }

    [Test]
    public void TryTakeOutput_Empty_ReturnsFalse()
    {
        var enhancer = new LinkEnhancer((0, 0));

        Assert.That(enhancer.TryTakeOutput(out var matter), Is.False);
        Assert.That(matter, Is.Null);
    }

    [Test]
    public void TimeReductionLevel_Maximum_LeavesOneSecond()
    {
        var enhancer = new LinkEnhancer((0, 0)) { TimeReductionLevel = LinkEnhancer.MaximumTimeReductionLevel };

        Assert.That(enhancer.ProcessingTimeSeconds, Is.EqualTo(1.0).Within(0.001));
    }

    [Test]
    public void Update_WithMaximumTimeReduction_ProcessesWithinOneSecond()
    {
        var enhancer = new LinkEnhancer((0, 0)) { TimeReductionLevel = LinkEnhancer.MaximumTimeReductionLevel };
        enhancer.EnqueueInput(LinkableCompound());

        enhancer.Update(1.0);

        Assert.That(enhancer.TryTakeOutput(out _), Is.True);
    }

    [Test]
    public void GameSaveSerializer_RoundTrip_PreservesTimeReductionLevel()
    {
        var enhancer = new LinkEnhancer((3, 4)) { TimeReductionLevel = 7 };

        var data = GameSaveSerializer.CaptureComponent(enhancer);
        var restored = GameSaveSerializer.RestoreComponent(data);

        Assert.That(restored, Is.InstanceOf<LinkEnhancer>());
        Assert.That(((LinkEnhancer)restored).TimeReductionLevel, Is.EqualTo(7));
    }

    [Test]
    public void ComponentCloner_CopiesTimeReductionLevel()
    {
        var enhancer = new LinkEnhancer((0, 0)) { TimeReductionLevel = 5 };

        var copy = ComponentCloner.CreateFreshCopy(enhancer, (9, 9));

        Assert.That(copy, Is.InstanceOf<LinkEnhancer>());
        Assert.That(((LinkEnhancer)copy).TimeReductionLevel, Is.EqualTo(5));
    }

    [Test]
    public void GameTick_LinkEnhancer_EnhancesCompoundAndRoutesToContainer()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(LinkableCompound());
        var enhancer = new LinkEnhancer((1, 0));
        var target = new MatterContainer((2, 0));

        var components = new List<Component> { source, enhancer, target };
        var connectors = new List<Connector>
        {
            new((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()),
            new((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>())
        };

        var tick = new GameTick(components, null, connectors);
        tick.Tick(LinkEnhancer.BaseProcessingTimeSeconds + 0.1);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
        Assert.That(target.TryTake(out var matter), Is.True);
        Assert.That(matter!.Bonds.Count, Is.EqualTo(1));
    }

    private static ((int X, int Y) From, (int X, int Y) To) CanonicalPair(CompoundBond bond)
    {
        var from = (bond.From.X, bond.From.Y);
        var to = (bond.To.X, bond.To.Y);
        return from.X < to.X || (from.X == to.X && from.Y <= to.Y) ? (from, to) : (to, from);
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

    private static Compound LinkableCompound()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 5), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 5), 1, 0));
        return compound;
    }
}

// File: AtomicFuserTests.cs
// Purpose: Unit tests for the AtomicFuser (FZ) component.
// Spec: Section 4.5 - Atomic Fuser (FZ)
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Linq;
using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class AtomicFuserTests
{
    [Test]
    public void AtomicFuser_TypeId_IsFZ()
    {
        var fz = new AtomicFuser((0, 0));
        Assert.That(fz.TypeId, Is.EqualTo("FZ"));
    }

    [Test]
    public void AtomicFuser_Tier_IsTwenty()
    {
        var fz = new AtomicFuser((0, 0));
        Assert.That(fz.Tier, Is.EqualTo(20));
    }

    [Test]
    public void FuseAtoms_NullAtoms_ReturnsFailed()
    {
        var fz = new AtomicFuser((0, 0));
        var result = fz.FuseAtoms(null, null);

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void FuseAtoms_DifferentNucleusTypes_CanFuse()
    {
        var fz = new AtomicFuser((0, 0));
        var result = fz.FuseAtoms(
            new Atom(1, 0, 0, 0, 5),
            new Atom(0, 0, 1, 0, 10));

        Assert.That(result.Success, Is.True);
        Assert.That(result.ResultCompound, Is.Not.Null);
        Assert.That(result.ResultCompound!.Atoms.Select(a => a.Atom.NucleusNumber),
            Is.EquivalentTo(new[] { 5, 10 }));
    }

    [Test]
    public void FuseAtoms_NoMatchingOppositeSides_ReturnsFailed()
    {
        var fz = new AtomicFuser((0, 0));
        var result = fz.FuseAtoms(
            new Atom(1, 0, 0, 0, 10),
            new Atom(0, 0, 0, 0, 10));

        Assert.That(result.Success, Is.False);
        Assert.That(result.ResultCompound, Is.Null);
    }

    [Test]
    public void FuseAtoms_MismatchedElectronCounts_ReturnsFailed()
    {
        var fz = new AtomicFuser((0, 0));
        var result = fz.FuseAtoms(
            new Atom(2, 0, 0, 0, 10),
            new Atom(0, 0, 1, 0, 10));

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void FuseAtoms_FourElectronSides_CanFuse()
    {
        var fz = new AtomicFuser((0, 0));
        var result = fz.FuseAtoms(
            new Atom(4, 0, 0, 0, 10),
            new Atom(0, 0, 4, 0, 10));

        Assert.That(result.Success, Is.True);
        Assert.That(result.ResultCompound!.Bonds[0].Strength, Is.EqualTo(4));
    }

    [Test]
    public void FuseAtoms_BondStrength_EqualsMatchedElectronCount()
    {
        var fz = new AtomicFuser((0, 0));
        var result = fz.FuseAtoms(
            new Atom(0, 3, 0, 0, 10),
            new Atom(0, 0, 0, 3, 10));

        Assert.That(result.Success, Is.True);
        Assert.That(result.ResultCompound!.Bonds[0].Strength, Is.EqualTo(3));
        Assert.That(result.LinkDirection, Is.EqualTo(LinkDirection.Horizontal));
    }

    [Test]
    public void FuseAtoms_Result_HasTwoAdjacentAtomsAndOneBond()
    {
        var fz = new AtomicFuser((0, 0));
        var result = fz.FuseAtoms(
            new Atom(1, 0, 0, 0, 10),
            new Atom(0, 0, 1, 0, 10));
        var compound = result.ResultCompound!;

        Assert.That(compound.Atoms.Count, Is.EqualTo(2));
        Assert.That(compound.Bonds.Count, Is.EqualTo(1));
        var bond = compound.Bonds[0];
        var from = compound.Atoms.First(a => a.X == bond.From.X && a.Y == bond.From.Y);
        var to = compound.Atoms.First(a => a.X == bond.To.X && a.Y == bond.To.Y);
        Assert.That(Math.Abs(from.X - to.X) + Math.Abs(from.Y - to.Y), Is.EqualTo(1));
    }

    [Test]
    public void FuseAtoms_TopBottomPair_NormalizesTopAtomToOrigin()
    {
        var fz = new AtomicFuser((0, 0));
        var result = fz.FuseAtoms(
            new Atom(1, 0, 0, 0, 5),   // first: only Top
            new Atom(0, 0, 1, 0, 10)); // second: only Bottom
        var compound = result.ResultCompound!;

        Assert.That((compound.Atoms[0].X, compound.Atoms[0].Y), Is.EqualTo((0, 0)));
        Assert.That(compound.Atoms[0].Atom.NucleusNumber, Is.EqualTo(10)); // second atom is on top
        Assert.That((compound.Atoms[1].X, compound.Atoms[1].Y), Is.EqualTo((0, -1)));
    }

    [Test]
    public void EnqueueInput_TwoCompatibleAtoms_ProducesCompound()
    {
        var fz = new AtomicFuser((0, 0));
        fz.EnqueueInput(new Atom(1, 0, 0, 0, 5));
        fz.EnqueueInput(new Atom(0, 0, 1, 0, 10));

        Assert.That(fz.TryTakeOutput(out var output), Is.True);
        Assert.That(output, Is.Not.Null);
        Assert.That(fz.LastFused, Is.Not.Null);
    }

    [Test]
    public void EnqueueInput_IncompatibleAtoms_DiscardsBoth()
    {
        var fz = new AtomicFuser((0, 0));
        fz.EnqueueInput(new Atom(1, 0, 0, 0, 5));
        fz.EnqueueInput(new Atom(0, 0, 0, 0, 10));

        Assert.That(fz.TryTakeOutput(out _), Is.False);
        Assert.That(fz.InputCount, Is.EqualTo(0));
    }

    [Test]
    public void EnqueueInput_SingleAtom_Waits()
    {
        var fz = new AtomicFuser((0, 0));
        fz.EnqueueInput(new Atom(1, 0, 0, 0, 5));

        Assert.That(fz.TryTakeOutput(out _), Is.False);
        Assert.That(fz.InputCount, Is.EqualTo(1));
    }
}

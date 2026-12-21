// File: CompoundFuserTests.cs
// Purpose: Unit tests for the CompoundFuser (CF) fusion algorithm.
// Spec: Section 4.6 - Compound Fuser (CF)
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class CompoundFuserTests
{
    [Test]
    public void CompoundFuser_TypeId_IsCF()
    {
        var cf = new CompoundFuser((0, 0));
        Assert.That(cf.TypeId, Is.EqualTo("CF"));
    }

    [Test]
    public void Fuse_NullCompounds_ReturnsFailed()
    {
        var cf = new CompoundFuser((0, 0));

        var result = cf.Fuse(null, null);

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void Fuse_MatchingOppositeSides_CreatesBondedCompound()
    {
        var cf = new CompoundFuser((0, 0));
        var a = SingleAtomCompound(new Atom(1, 0, 0, 0, 5));
        var b = SingleAtomCompound(new Atom(0, 0, 1, 0, 10));

        var result = cf.Fuse(a, b);

        Assert.That(result.Success, Is.True);
        Assert.That(result.ResultCompound, Is.Not.Null);
        Assert.That(result.ResultCompound!.Atoms.Count, Is.EqualTo(2));
        Assert.That(result.ResultCompound.Bonds.Count, Is.EqualTo(1));
        Assert.That(result.BondStrength, Is.EqualTo(1));
        Assert.That(result.LinkDirection, Is.EqualTo(LinkDirection.Vertical));
        Assert.That((result.ResultCompound.Atoms[0].X, result.ResultCompound.Atoms[0].Y), Is.EqualTo((0, 0)));
        Assert.That((result.ResultCompound.Atoms[1].X, result.ResultCompound.Atoms[1].Y), Is.EqualTo((0, -1)));
    }

    [Test]
    public void Fuse_MismatchedElectronCounts_ReturnsFailed()
    {
        var cf = new CompoundFuser((0, 0));
        var a = SingleAtomCompound(new Atom(2, 0, 0, 0, 5));
        var b = SingleAtomCompound(new Atom(0, 0, 1, 0, 10));

        Assert.That(cf.Fuse(a, b).Success, Is.False);
    }

    [Test]
    public void Fuse_NoElectrons_ReturnsFailed()
    {
        var cf = new CompoundFuser((0, 0));
        var a = SingleAtomCompound(new Atom(0, 0, 0, 0, 5));
        var b = SingleAtomCompound(new Atom(0, 0, 0, 0, 10));

        Assert.That(cf.Fuse(a, b).Success, Is.False);
    }

    [Test]
    public void Fuse_OverlappingPlacement_ReturnsFailed()
    {
        var cf = new CompoundFuser((0, 0));
        var a = new Compound("*");
        a.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 5), 0, 0));
        a.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, 5), 0, 1));
        var b = SingleAtomCompound(new Atom(0, 0, 1, 0, 10));

        var result = cf.Fuse(a, b);

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void Fuse_AlreadyBondedSide_IsNotReused()
    {
        var cf = new CompoundFuser((0, 0));
        var a = new Compound("*-*");
        a.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 5), 0, 0));
        a.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 5), 1, 0));
        a.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        var b = SingleAtomCompound(new Atom(0, 0, 0, 1, 10));

        var result = cf.Fuse(a, b);

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void Fuse_KeepsExistingBondsAndAddsOne()
    {
        var cf = new CompoundFuser((0, 0));
        var a = new Compound("*-*");
        a.Atoms.Add(new PositionedAtom(new Atom(2, 0, 0, 0, 5), 0, 0));
        a.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 5), 1, 0));
        a.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        var b = SingleAtomCompound(new Atom(0, 0, 2, 0, 10));

        var result = cf.Fuse(a, b);

        Assert.That(result.Success, Is.True);
        Assert.That(result.ResultCompound!.Atoms.Count, Is.EqualTo(3));
        Assert.That(result.ResultCompound.Bonds.Count, Is.EqualTo(2));
        Assert.That(result.BondStrength, Is.EqualTo(2));
    }

    [Test]
    public void EnqueueInput_TwoCompatibleCompounds_ProducesCompound()
    {
        var cf = new CompoundFuser((0, 0));
        cf.EnqueueInput(SingleAtomCompound(new Atom(1, 0, 0, 0, 5)));
        cf.EnqueueInput(SingleAtomCompound(new Atom(0, 0, 1, 0, 10)));

        Assert.That(cf.TryTakeOutput(out var output), Is.True);
        Assert.That(output, Is.Not.Null);
        Assert.That(output!.Atoms.Count, Is.EqualTo(2));
        Assert.That(cf.LastFused, Is.Not.Null);
    }

    [Test]
    public void EnqueueInput_IncompatibleCompounds_DiscardsBoth()
    {
        var cf = new CompoundFuser((0, 0));
        cf.EnqueueInput(SingleAtomCompound(new Atom(0, 0, 0, 0, 5)));
        cf.EnqueueInput(SingleAtomCompound(new Atom(0, 0, 0, 0, 10)));

        Assert.That(cf.TryTakeOutput(out _), Is.False);
        Assert.That(cf.InputCount, Is.EqualTo(0));
    }

    [Test]
    public void CompoundNotationParser_TryParse_Horizontal_ReturnsTrue()
    {
        bool parsed = CompoundNotationParser.TryParse("*-*", out var dir);
        Assert.That(parsed, Is.True);
        Assert.That(dir, Is.EqualTo(LinkDirection.Horizontal));
    }

    [Test]
    public void CompoundNotationParser_TryParse_Vertical_ReturnsTrue()
    {
        bool parsed = CompoundNotationParser.TryParse("| |", out var dir);
        Assert.That(parsed, Is.True);
        Assert.That(dir, Is.EqualTo(LinkDirection.Vertical));
    }

    [Test]
    public void CompoundNotationParser_TryParse_Invalid_ReturnsFalse()
    {
        bool parsed = CompoundNotationParser.TryParse("invalid", out _);
        Assert.That(parsed, Is.False);
    }

    [Test]
    public void Compound_Constructor_SetsNotationAndDirection()
    {
        var compound = new Compound("*-*");

        Assert.That(compound.Notation, Is.EqualTo("*-*"));
        Assert.That(compound.Direction, Is.EqualTo(LinkDirection.Horizontal));
    }

    private static Compound SingleAtomCompound(Atom atom) => new(atom);
}

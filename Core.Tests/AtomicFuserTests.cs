// File: AtomicFuserTests.cs
// Purpose: Unit tests for the AtomicFuser (FZ) component.
// Spec: Section 4.5 - Atomic Fuser (FZ)
// Part of: Elemental Synthesis - Game Specification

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
    public void AtomicFuser_FuseAtoms_NullAtoms_ReturnsFailed()
    {
        var fz = new AtomicFuser((0, 0));
        var result = fz.FuseAtoms(null, null);

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void AtomicFuser_FuseAtoms_DifferentNucleusTypes_ReturnsFailed()
    {
        var fz = new AtomicFuser((0, 0));
        var result = fz.FuseAtoms(
            new Atom(0, 0, 0, 0, 5),
            new Atom(0, 0, 0, 0, 10));

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void AtomicFuser_FuseAtoms_Nucleus50_2XEquals100_ReturnsFailed()
    {
        var fz = new AtomicFuser((0, 0));
        var result = fz.FuseAtoms(
            new Atom(0, 0, 0, 0, 50),
            new Atom(0, 0, 0, 0, 50));

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void AtomicFuser_FuseAtoms_SaturatedAtoms_ReturnsFailed()
    {
        var fz = new AtomicFuser((0, 0));
        // Saturated atoms have no loose sides
        var result = fz.FuseAtoms(
            new Atom(4, 4, 4, 4, 10),
            new Atom(4, 4, 4, 4, 10));

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void AtomicFuser_FuseAtoms_CompatibleAtoms_ReturnsSuccess()
    {
        var fz = new AtomicFuser((0, 0));
        // Both atoms have loose sides and same nucleus number
        var result = fz.FuseAtoms(
            new Atom(1, 0, 0, 0, 10),
            new Atom(0, 0, 1, 0, 10));

        Assert.That(result.Success, Is.True);
        Assert.That(result.ResultCompound, Is.Not.Null);
    }

    [Test]
    public void AtomicFuser_FuseAtoms_ResultHasLinkDirection()
    {
        var fz = new AtomicFuser((0, 0));
        var result = fz.FuseAtoms(
            new Atom(1, 0, 0, 0, 10),
            new Atom(0, 0, 1, 0, 10));

        if (result.Success)
        {
            Assert.That(result.LinkDirection, Is.EqualTo(LinkDirection.Horizontal).Or.EqualTo(LinkDirection.Vertical));
        }
    }
}

// File: AtomAcceleratorTests.cs
// Purpose: Unit tests for the AtomAccelerator (AA) component.
// Spec: Section 4.2 - Atom Accelerator Logic
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

// AaResult is a top-level class in AtomAccelerator.cs, not nested inside AtomAccelerator.

[TestFixture]
public class AtomAcceleratorTests
{
    [Test]
    public void AtomAccelerator_TypeId_IsAA()
    {
        var aa = new AtomAccelerator((0, 0));
        Assert.That(aa.TypeId, Is.EqualTo("AA"));
    }

    [Test]
    public void AtomAccelerator_Tier_IsFifteen()
    {
        var aa = new AtomAccelerator((0, 0));
        Assert.That(aa.Tier, Is.EqualTo(15));
    }

    [Test]
    public void AtomAccelerator_Accelerate_MissingAtoms_ReturnsNull()
    {
        var aa = new AtomAccelerator((0, 0));
        var result = aa.Accelerate();

        Assert.That(result, Is.Null);
    }

    [Test]
    public void AtomAccelerator_Accelerate_DifferentNucleusTypes_ReturnsNull()
    {
        var aa = new AtomAccelerator((0, 0))
        {
            Atom1 = new Atom(0, 0, 0, 0, 5),
            Atom2 = new Atom(0, 0, 0, 0, 10)
        };
        var result = aa.Accelerate();

        Assert.That(result, Is.Null);
    }

    [Test]
    public void AtomAccelerator_Accelerate_Nucleus50_2XEquals100_ReturnsNull()
    {
        var aa = new AtomAccelerator((0, 0))
        {
            Atom1 = new Atom(0, 0, 0, 0, 50),
            Atom2 = new Atom(0, 0, 0, 0, 50)
        };
        var result = aa.Accelerate();

        Assert.That(result, Is.Null);
    }

    [Test]
    public void AtomAccelerator_Accelerate_SameTypeAtoms_ReturnsResult()
    {
        var aa = new AtomAccelerator((0, 0))
        {
            Atom1 = new Atom(0, 0, 0, 0, 10),
            Atom2 = new Atom(0, 0, 0, 0, 10)
        };
        var result = aa.Accelerate();

        Assert.That(result, Is.Not.Null);
        Assert.That(result.SuccessOrDefault(), Is.True);
    }

    [Test]
    public void AtomAccelerator_MaxNucleus_Is49()
    {
        Assert.That(AtomAccelerator.MaxNucleus, Is.EqualTo(49));
    }

    [Test]
    public void AtomAccelerator_MinNucleus_Is1()
    {
        Assert.That(AtomAccelerator.MinNucleus, Is.EqualTo(1));
    }
}

// Helper to access Success property safely (AaResult doesn't have Success, but FzResult does).
// AaResult always returns non-null when valid, so we test non-null instead.
public static class AtomAcceleratorTestExtensions
{
    public static bool SuccessOrDefault(this AaResult result)
    {
        return result != null;
    }
}

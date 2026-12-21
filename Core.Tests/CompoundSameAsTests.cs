// File: CompoundSameAsTests.cs
// Purpose: Tests compound sameness comparison (same atoms, configuration, orientation).
// Spec: Section 2 - Atoms & Electrons
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class CompoundSameAsTests
{
    [Test]
    public void Compound_SameAs_SameSingleAtomCompound_IsSame()
    {
        var c1 = new Compound(new Atom(1, 2, 3, 4, 17));
        var c2 = new Compound(new Atom(1, 2, 3, 4, 17));

        Assert.That(c1.SameAs(c2), Is.True);
    }

    [Test]
    public void Compound_SameAs_DifferentNucleusNumber_IsNotSame()
    {
        var c1 = new Compound(new Atom(1, 2, 3, 4, 17));
        var c2 = new Compound(new Atom(1, 2, 3, 4, 99));

        Assert.That(c1.SameAs(c2), Is.False);
    }

    [Test]
    public void Compound_SameAs_DifferentElectronConfiguration_IsNotSame()
    {
        var c1 = new Compound(new Atom(1, 2, 3, 4, 17));
        var c2 = new Compound(new Atom(1, 2, 3, 0, 17));

        Assert.That(c1.SameAs(c2), Is.False);
    }

    [Test]
    public void Compound_SameAs_OrientationMatters_IsNotSame()
    {
        var c1 = new Compound(new Atom(1, 2, 3, 4, 17));
        var c2 = new Compound(new Atom(4, 2, 3, 1, 17));

        Assert.That(c1.SameAs(c2), Is.False);
    }

    [Test]
    public void Compound_SameAs_MultiAtomSameArrangement_IsSame()
    {
        var c1 = new Compound("*-*");
        c1.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 7), 0, 0));
        c1.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 12), 1, 0));
        c1.Bonds.Add(new CompoundBond((0, 0), (1, 0)));

        var c2 = new Compound("*-*");
        c2.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 7), 5, 5));
        c2.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 12), 6, 5));
        c2.Bonds.Add(new CompoundBond((5, 5), (6, 5)));

        // Different absolute offset, same relative arrangement -> same
        Assert.That(c1.SameAs(c2), Is.True);
    }

    [Test]
    public void Compound_SameAs_MultiAtomDifferentArrangement_IsNotSame()
    {
        var horizontal = new Compound("*-*");
        horizontal.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 7), 0, 0));
        horizontal.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 12), 1, 0));
        horizontal.Bonds.Add(new CompoundBond((0, 0), (1, 0)));

        var vertical = new Compound("| |");
        vertical.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 7), 0, 0));
        vertical.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 12), 0, 1));
        vertical.Bonds.Add(new CompoundBond((0, 0), (0, 1)));

        Assert.That(horizontal.SameAs(vertical), Is.False);
    }

    [Test]
    public void Compound_SameAs_DifferentBondCount_IsNotSame()
    {
        var bonded = new Compound("*-*");
        bonded.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 7), 0, 0));
        bonded.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 12), 1, 0));
        bonded.Bonds.Add(new CompoundBond((0, 0), (1, 0)));

        var unbonded = new Compound("*-*");
        unbonded.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 7), 0, 0));
        unbonded.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 12), 1, 0));

        Assert.That(bonded.SameAs(unbonded), Is.False);
    }

    [Test]
    public void Compound_SameAs_BondDirectionDoesNotMatter()
    {
        var first = new Compound("| |");
        first.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 0));
        first.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 1));
        first.Bonds.Add(new CompoundBond((0, 0), (0, 1), 1));

        var second = new Compound("| |");
        second.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 0));
        second.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 1));
        second.Bonds.Add(new CompoundBond((0, 1), (0, 0), 1));

        Assert.That(first.SameAs(second), Is.True);
    }

    [Test]
    public void Compound_SameAs_DifferentBondStrength_IsNotSame()
    {
        var first = new Compound("*-*");
        first.Atoms.Add(new PositionedAtom(new Atom(1, 2, 0, 0, 7), 0, 0));
        first.Atoms.Add(new PositionedAtom(new Atom(0, 0, 3, 2, 12), 1, 0));
        first.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        var second = new Compound("*-*");
        second.Atoms.Add(new PositionedAtom(new Atom(1, 2, 0, 0, 7), 0, 0));
        second.Atoms.Add(new PositionedAtom(new Atom(0, 0, 3, 2, 12), 1, 0));
        second.Bonds.Add(new CompoundBond((0, 0), (1, 0), 2));

        Assert.That(first.SameAs(second), Is.False);
    }

    [Test]
    public void Compound_SameAs_Null_IsNotSame()
    {
        var compound = new Compound(new Atom(1, 0, 0, 0, 7));

        Assert.That(compound.SameAs(null), Is.False);
    }

    [Test]
    public void Compound_SameAs_SameInstance_IsSame()
    {
        var compound = new Compound(new Atom(1, 0, 0, 0, 7));

        Assert.That(compound.SameAs(compound), Is.True);
    }
}

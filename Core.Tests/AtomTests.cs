// File: AtomTests.cs
// Purpose: Unit tests for the Atom domain class.
// Spec: Section 2 - Atoms & Electrons
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class AtomTests
{
    [Test]
    public void Atom_Constructor_SetsElectronDistribution()
    {
        var atom = new Atom(1, 2, 3, 4, 5);

        Assert.That(atom.Top, Is.EqualTo(1));
        Assert.That(atom.Right, Is.EqualTo(2));
        Assert.That(atom.Bottom, Is.EqualTo(3));
        Assert.That(atom.Left, Is.EqualTo(4));
        Assert.That(atom.NucleusNumber, Is.EqualTo(5));
    }

    [Test]
    public void Atom_Constructor_DefaultsNucleusNumberToOne()
    {
        var atom = new Atom(0, 0, 0, 0);

        Assert.That(atom.NucleusNumber, Is.EqualTo(1));
    }

    [Test]
    public void Atom_Constructor_ClampsElectronsToMaxFour()
    {
        var atom = new Atom(5, 10, -1, 100);

        Assert.That(atom.Top, Is.EqualTo(4));
        Assert.That(atom.Right, Is.EqualTo(4));
        Assert.That(atom.Bottom, Is.EqualTo(0));
        Assert.That(atom.Left, Is.EqualTo(4));
    }

    [Test]
    public void Atom_TotalElectrons_ReturnsSumOfAllAreas()
    {
        var atom = new Atom(1, 2, 3, 4, 1);

        Assert.That(atom.TotalElectrons, Is.EqualTo(10));
    }

    [Test]
    public void Atom_LooseSides_CountsSidesWithLessThanFourElectrons()
    {
        var atom = new Atom(4, 3, 4, 2, 1);

        // Top=4 (not loose), Right=3 (loose), Bottom=4 (not loose), Left=2 (loose)
        Assert.That(atom.LooseSides, Is.EqualTo(2));
    }

    [Test]
    public void Atom_IsSaturated_TrueWhenAllAreasHaveFourElectrons()
    {
        var saturated = new Atom(4, 4, 4, 4, 1);
        var notSaturated = new Atom(3, 4, 4, 4, 1);

        Assert.That(saturated.IsSaturated, Is.True);
        Assert.That(notSaturated.IsSaturated, Is.False);
    }

    [Test]
    public void Atom_CanLink_ReturnsTrueForSideWithLessThanFourElectrons()
    {
        var atom = new Atom(4, 3, 4, 4, 1);

        Assert.That(atom.CanLink("Top"), Is.False);
        Assert.That(atom.CanLink("Right"), Is.True);
        Assert.That(atom.CanLink("Bottom"), Is.False);
        Assert.That(atom.CanLink("Left"), Is.False);
        Assert.That(atom.CanLink("Invalid"), Is.False);
    }

    [Test]
    public void Atom_AddElectron_IncrementsSpecifiedSide()
    {
        var atom = new Atom(1, 2, 3, 4, 1);
        var result = atom.AddElectron("Top");

        Assert.That(result.Top, Is.EqualTo(2));
        Assert.That(result.Right, Is.EqualTo(2));
        Assert.That(result.Bottom, Is.EqualTo(3));
        Assert.That(result.Left, Is.EqualTo(4));
        // Original should be immutable
        Assert.That(atom.Top, Is.EqualTo(1));
    }

    [Test]
    public void Atom_RemoveElectron_DecrementsSpecifiedSide()
    {
        var atom = new Atom(1, 2, 3, 4, 1);
        var result = atom.RemoveElectron("Right");

        Assert.That(result.Right, Is.EqualTo(1));
        Assert.That(atom.Right, Is.EqualTo(2)); // Original unchanged
    }

    [Test]
    public void Atom_Equals_SameElectronDistribution_IsEqual()
    {
        var a1 = new Atom(1, 2, 3, 4, 5);
        var a2 = new Atom(1, 2, 3, 4, 99);

        // Equals ignores nucleus number
        Assert.That(a1.Equals(a2), Is.True);
    }

    [Test]
    public void Atom_Equals_DifferentNucleusNumber_SameElectrons_IsEqual()
    {
        // Atom.Equals only compares electron distribution, not NucleusNumber
        var a1 = new Atom(1, 2, 3, 4, 1);
        var a2 = new Atom(1, 2, 3, 4, 99);

        Assert.That(a1.Equals(a2), Is.True);
    }

    [Test]
    public void Atom_Equals_DifferentElectronDistribution_IsNotEqual()
    {
        var a1 = new Atom(1, 2, 3, 4, 1);
        var a2 = new Atom(1, 2, 3, 0, 1); // Left differs: 4 vs 0

        Assert.That(a1.Equals(a2), Is.False);
    }

    [Test]
    public void Atom_NucleusNumber_Range1To99()
    {
        var atom = new Atom(0, 0, 0, 0, 99);
        Assert.That(atom.NucleusNumber, Is.EqualTo(99));

        var atom1 = new Atom(0, 0, 0, 0, 1);
        Assert.That(atom1.NucleusNumber, Is.EqualTo(1));
    }

    [Test]
    public void Atom_SameAs_SameNucleusAndElectronConfiguration_IsSame()
    {
        var a1 = new Atom(1, 2, 3, 4, 5);
        var a2 = new Atom(1, 2, 3, 4, 5);

        Assert.That(a1.SameAs(a2), Is.True);
    }

    [Test]
    public void Atom_SameAs_DifferentNucleusNumber_IsNotSame()
    {
        var a1 = new Atom(1, 2, 3, 4, 5);
        var a2 = new Atom(1, 2, 3, 4, 99);

        Assert.That(a1.SameAs(a2), Is.False);
    }

    [Test]
    public void Atom_SameAs_DifferentElectronConfiguration_IsNotSame()
    {
        var a1 = new Atom(1, 2, 3, 4, 5);
        var a2 = new Atom(1, 2, 3, 0, 5); // Left differs

        Assert.That(a1.SameAs(a2), Is.False);
    }

    [Test]
    public void Atom_SameAs_Null_IsNotSame()
    {
        var atom = new Atom(1, 2, 3, 4, 5);

        Assert.That(atom.SameAs(null), Is.False);
    }

    [Test]
    public void Atom_SameAs_OrientationMatters_IsNotSame()
    {
        // Same electrons but rotated: Top/Left swapped
        var a1 = new Atom(1, 2, 3, 4, 5);
        var a2 = new Atom(4, 2, 3, 1, 5);

        Assert.That(a1.SameAs(a2), Is.False);
    }
}

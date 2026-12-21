// File: CompoundNormalizeTests.cs
// Purpose: Tests top-left normalization of compound coordinates, bonds and atom order.
// Spec: Section 3.4.2 - Coordinate system
// Part of: Elemental Synthesis - Game Specification

using System.Linq;
using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class CompoundNormalizeTests
{
    [Test]
    public void Normalize_VerticalPair_PutsTopAtomAtOriginAndPushesOtherDown()
    {
        var compound = new Compound("| |");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 5), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 5), 0, 1));
        compound.Bonds.Add(new CompoundBond((0, 0), (0, 1), 1));

        compound.Normalize();

        Assert.That(compound.Atoms, Has.Count.EqualTo(2));
        Assert.That((compound.Atoms[0].X, compound.Atoms[0].Y), Is.EqualTo((0, 0)));
        Assert.That((compound.Atoms[1].X, compound.Atoms[1].Y), Is.EqualTo((0, -1)));
        Assert.That(compound.Bonds[0].From, Is.EqualTo((0, -1)));
        Assert.That(compound.Bonds[0].To, Is.EqualTo((0, 0)));
        Assert.That(compound.Bonds[0].Strength, Is.EqualTo(1));
    }

    [Test]
    public void Normalize_TopRow_SelectsLeftmostAtomOfTopRow()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 5), 1, 2));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 5), 0, 2));
        compound.Bonds.Add(new CompoundBond((1, 2), (0, 2), 1));

        compound.Normalize();

        Assert.That((compound.Atoms[0].X, compound.Atoms[0].Y), Is.EqualTo((0, 0)));
        Assert.That(compound.Atoms[0].Atom.NucleusNumber, Is.EqualTo(5));
        Assert.That((compound.Atoms[1].X, compound.Atoms[1].Y), Is.EqualTo((1, 0)));
        Assert.That(compound.Bonds[0].From, Is.EqualTo((0, 0)));
        Assert.That(compound.Bonds[0].To, Is.EqualTo((1, 0)));
    }

    [Test]
    public void Normalize_OrdersAtomsTopLeftToBottomRight()
    {
        var compound = new Compound("*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 5), 1, 1));
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 5), 0, 1));
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 5), 1, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 5), 0, 0));

        compound.Normalize();

        Assert.That(
            compound.Atoms.Select(a => (a.X, a.Y)).ToArray(),
            Is.EqualTo(new[] { (0, 0), (1, 0), (0, -1), (1, -1) }));
    }

    [Test]
    public void Normalize_EmptyCompound_DoesNothing()
    {
        var compound = new Compound("*");

        compound.Normalize();

        Assert.That(compound.Atoms, Is.Empty);
        Assert.That(compound.Bonds, Is.Empty);
    }
}

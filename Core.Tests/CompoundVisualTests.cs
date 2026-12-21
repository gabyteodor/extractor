// File: CompoundVisualTests.cs
// Purpose: Tests the atom positions and bonds needed to render compounds.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class CompoundVisualTests
{
    [Test]
    public void Compound_SingleAtomConstructor_CreatesOnePositionedAtomWithoutBonds()
    {
        var atom = new Atom(1, 2, 3, 4, 17);

        var compound = new Compound(atom);

        Assert.That(compound.Atoms, Has.Count.EqualTo(1));
        Assert.That(compound.Atoms[0].Atom, Is.SameAs(atom));
        Assert.That((compound.Atoms[0].X, compound.Atoms[0].Y), Is.EqualTo((0, 0)));
        Assert.That(compound.Bonds, Is.Empty);
    }

    [Test]
    public void AtomicFuser_FuseAtoms_CompatibleAtoms_PopulatesRenderableCompound()
    {
        var first = new Atom(1, 0, 0, 0, 10);
        var second = new Atom(0, 0, 1, 0, 10);
        var fuser = new AtomicFuser((0, 0));

        var result = fuser.FuseAtoms(first, second);

        Assert.That(result.Success, Is.True);
        Assert.That(result.ResultCompound.Atoms, Has.Count.EqualTo(2));
        Assert.That(result.ResultCompound.Bonds, Has.Count.EqualTo(1));

        // Normalization orders the top atom first: second sits above first.
        Assert.That(result.ResultCompound.Atoms[0].Atom, Is.SameAs(second));
        Assert.That((result.ResultCompound.Atoms[0].X, result.ResultCompound.Atoms[0].Y), Is.EqualTo((0, 0)));
        Assert.That(result.ResultCompound.Atoms[1].Atom, Is.SameAs(first));
        Assert.That((result.ResultCompound.Atoms[1].X, result.ResultCompound.Atoms[1].Y), Is.EqualTo((0, -1)));

        var bond = result.ResultCompound.Bonds[0];
        Assert.That(Math.Abs(bond.From.X - bond.To.X) + Math.Abs(bond.From.Y - bond.To.Y), Is.EqualTo(1));
        Assert.That(
            new[] { bond.From, bond.To },
            Is.EquivalentTo(new[] { (0, 0), (0, -1) }));
    }

    [Test]
    public void CompoundBond_OrthogonallyAdjacentPositions_CreatesBond()
    {
        var bond = new CompoundBond((-1, 2), (0, 2));

        Assert.That(bond.From, Is.EqualTo((-1, 2)));
        Assert.That(bond.To, Is.EqualTo((0, 2)));
    }

    [Test]
    public void CompoundBond_DiagonalPositions_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _ = new CompoundBond((0, 0), (1, 1)));
    }

    [Test]
    public void CompoundBond_SamePosition_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _ = new CompoundBond((0, 0), (0, 0)));
    }
}

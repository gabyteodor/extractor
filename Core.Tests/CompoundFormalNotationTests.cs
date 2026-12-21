// File: CompoundFormalNotationTests.cs
// Purpose: Tests parsing and serialization of the formal compound notation C = { atoms, links }.
// Spec: Section 3.4 - Compound Notation & Serialization
// Part of: Elemental Synthesis - Game Specification

using System;
using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class CompoundFormalNotationTests
{
    [Test]
    public void FormalNotation_Parse_HorizontalTwoAtomCompound_Succeeds()
    {
        // Atom 2 is right of atom 1: atom1 Right ↔ atom2 Left, both e=1
        // Electrons (1,1,1,1) base 5 = 156 base 10
        var notation = "{ ((0,0) 1 156, (1,0) 1 156), ((1,2)) }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Errors, Is.Empty);
        Assert.That(result.Compound, Is.Not.Null);
        Assert.That(result.Compound!.Atoms, Has.Count.EqualTo(2));
        Assert.That(result.Compound.Bonds, Has.Count.EqualTo(1));
        Assert.That(result.Compound.Bonds[0].Strength, Is.EqualTo(1));
    }

    [Test]
    public void FormalNotation_Parse_VerticalTwoAtomCompound_Succeeds()
    {
        // Y increases upward: atom 2 at (0,1) is above atom 1 at (0,0)
        // atom1 Top ↔ atom2 Bottom, both e=1 -> E=156
        var notation = "{ ((0,0) 1 156, (0,1) 1 156), ((1,2)) }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Compound, Is.Not.Null);
        Assert.That(result.Compound!.Bonds, Has.Count.EqualTo(1));
        Assert.That(result.Compound.Bonds[0].Strength, Is.EqualTo(1));
    }

    [Test]
    public void FormalNotation_Parse_SingleAtom_Fails()
    {
        var notation = "{ ((0,0) 1 156), () }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Errors, Is.Not.Empty);
        Assert.That(result.Errors, Has.Some.Contain("at least 2 atoms"));
    }

    [Test]
    public void FormalNotation_Parse_NucleusOutOfRange_Fails()
    {
        var notation = "{ ((0,0) 100 156, (1,0) 1 156), ((1,2)) }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Errors, Has.Some.Contain("100"));
    }

    [Test]
    public void FormalNotation_Parse_EncodedElectronsOutOfRange_Fails()
    {
        // 625 is out of range (max 624)
        var notation = "{ ((0,0) 1 625, (1,0) 1 156), ((1,2)) }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Errors, Has.Some.Contain("out of range"));
    }

    [Test]
    public void FormalNotation_Parse_DuplicatePosition_Fails()
    {
        var notation = "{ ((0,0) 1 156, (0,0) 1 156), ((1,2)) }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Errors, Has.Some.Contain("Duplicate position"));
    }

    [Test]
    public void FormalNotation_Parse_ZeroElectronSideCannotLink_Fails()
    {
        // Atom 1 Right has 0 electrons: (Top=1, Right=0, Bottom=1, Left=1) = 131
        // Link uses Right side of atom 1 -> cannot link
        var notation = "{ ((0,0) 1 131, (1,0) 1 156), ((1,2)) }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Errors, Has.Some.Contain("0 electrons"));
    }

    [Test]
    public void FormalNotation_Parse_MismatchedElectronCount_Fails()
    {
        // Atom 1 Right=1 (E=156), Atom 2 Left=2 (E=157) — mismatch
        var notation = "{ ((0,0) 1 156, (1,0) 1 157), ((1,2)) }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Errors, Has.Some.Contain("differ"));
    }

    [Test]
    public void FormalNotation_Parse_DuplicateLink_Fails()
    {
        var notation = "{ ((0,0) 1 156, (1,0) 1 156), ((1,2),(2,1)) }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Errors, Has.Some.Contain("duplicate link"));
    }

    [Test]
    public void FormalNotation_Parse_InsufficientLinks_Fails()
    {
        // 3 atoms but only 1 link — not connected enough
        var notation = "{ ((0,0) 1 156, (1,0) 1 156, (2,0) 1 156), ((1,2)) }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Errors, Has.Some.Contain("at least 2 link"));
    }

    [Test]
    public void FormalNotation_Parse_SquareCycle_Succeeds()
    {
        // 4 atoms in a square, 4 links (cycle allowed), all E=156
        var notation = "{ ((0,0) 1 156, (1,0) 1 156, (1,1) 1 156, (0,1) 1 156), ((1,2),(2,3),(3,4),(4,1)) }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Errors, Is.Empty);
        Assert.That(result.Compound!.Bonds, Has.Count.EqualTo(4));
    }

    [Test]
    public void FormalNotation_Serialize_RoundTrip_Horizontal()
    {
        var compound = new Compound("*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));

        var notation = CompoundFormalNotation.ToNotation(compound);

        var result = CompoundFormalNotation.TryParse(notation);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Compound!.Atoms, Has.Count.EqualTo(2));
        Assert.That(result.Compound.Bonds, Has.Count.EqualTo(1));
        Assert.That(result.Compound.Bonds[0].Strength, Is.EqualTo(1));
    }

    [Test]
    public void FormalNotation_Serialize_NormalizesCoordinates()
    {
        var compound = new Compound("*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 5, 5));
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 6, 5));
        compound.Bonds.Add(new CompoundBond((5, 5), (6, 5), 1));

        var notation = CompoundFormalNotation.ToNotation(compound);

        Assert.That(notation, Does.Contain("(0,0)"));
        Assert.That(notation, Does.Contain("(1,0)"));
        Assert.That(notation, Does.Not.Contain("(5,5)"));
    }

    [Test]
    public void FormalNotation_Serialize_PutsTopLeftAtomFirstAndRemapsLink()
    {
        var compound = new Compound("| |");
        // Bottom atom is listed first, but the top atom is the origin.
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 1));
        compound.Bonds.Add(new CompoundBond((0, 0), (0, 1), 1));

        var notation = CompoundFormalNotation.ToNotation(compound);

        Assert.That(notation, Is.EqualTo("{ ((0,0) 7 156, (0,-1) 7 156), ((1,2)) }"));
    }

    [Test]
    public void FormalNotation_Serialize_RemapsLinkIndicesAfterOrdering()
    {
        var compound = new Compound("*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 0)); // old 1, bottom
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 1)); // old 2, origin
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 1, 1)); // old 3, top-right
        compound.Bonds.Add(new CompoundBond((0, 0), (0, 1), 1)); // old (1,2)
        compound.Bonds.Add(new CompoundBond((0, 1), (1, 1), 1)); // old (2,3)

        var notation = CompoundFormalNotation.ToNotation(compound);

        // New order: old 2 -> 1, old 3 -> 2, old 1 -> 3
        Assert.That(notation, Is.EqualTo("{ ((0,0) 7 156, (1,0) 7 156, (0,-1) 7 156), ((1,3), (1,2)) }"));
    }

    [Test]
    public void FormalNotation_Parse_NormalizesTopLeftOrigin()
    {
        // Top atom at (0,1) is the origin, so the bottom atom becomes (0,-1).
        var notation = "{ ((0,0) 1 156, (0,1) 1 156), ((1,2)) }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Compound, Is.Not.Null);
        Assert.That((result.Compound!.Atoms[0].X, result.Compound.Atoms[0].Y), Is.EqualTo((0, 0)));
        Assert.That((result.Compound.Atoms[1].X, result.Compound.Atoms[1].Y), Is.EqualTo((0, -1)));
    }

    [Test]
    public void FormalNotation_Serialize_SingleAtom_Throws()
    {
        var compound = new Compound(new Atom(1, 0, 0, 0, 7));

        Assert.Throws<InvalidOperationException>(() => CompoundFormalNotation.ToNotation(compound));
    }

    [Test]
    public void FormalNotation_BondStrength_DerivedFromElectronCount()
    {
        // Both sides have 3 electrons → bond strength 3
        // (Top=1, Right=3, Bottom=1, Left=1) = 206, (Top=1, Right=1, Bottom=1, Left=3) = 158
        var notation = "{ ((0,0) 1 206, (1,0) 1 158), ((1,2)) }";

        var result = CompoundFormalNotation.TryParse(notation);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Compound!.Bonds[0].Strength, Is.EqualTo(3));
    }

    [Test]
    public void ElectronEncoding_Encode_Decode_RoundTrip()
    {
        Assert.That(ElectronEncoding.Encode(1, 3, 0, 1), Is.EqualTo(201));
        Assert.That(ElectronEncoding.Encode(0, 0, 0, 0), Is.EqualTo(0));
        Assert.That(ElectronEncoding.Encode(4, 4, 4, 4), Is.EqualTo(624));

        var digits201 = ElectronEncoding.Decode(201);
        Assert.That(digits201, Is.EqualTo(new[] { 1, 3, 0, 1 }));

        var digits0 = ElectronEncoding.Decode(0);
        Assert.That(digits0, Is.EqualTo(new[] { 0, 0, 0, 0 }));

        var digits624 = ElectronEncoding.Decode(624);
        Assert.That(digits624, Is.EqualTo(new[] { 4, 4, 4, 4 }));
    }

    [Test]
    public void ElectronEncoding_Decode_OutOfRange_ReturnsNull()
    {
        Assert.That(ElectronEncoding.Decode(625), Is.Null);
        Assert.That(ElectronEncoding.Decode(-1), Is.Null);
    }
}

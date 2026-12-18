// File: MoneyCalculatorTests.cs
// Purpose: Unit tests for money calculation formulas.
// Spec: Section 9 - Money & Economy
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class MoneyCalculatorTests
{
    [Test]
    public void CalculateMoney_Atom_WithNoFours_UsesMinimumMultiplier()
    {
        // X × sum × max(1, fours) = 10 × 6 × 1 = 60.
        var atom = new Atom(1, 2, 3, 0, 10);
        var money = AtomMoneyCalculator.CalculateMoney(atom);

        Assert.That(money, Is.EqualTo(60));
    }

    [Test]
    public void CalculateMoney_Atom_WithOneElectron_ReturnsNucleusValue()
    {
        var atom = new Atom(1, 0, 0, 0, 1);

        Assert.That(AtomMoneyCalculator.CalculateMoney(atom), Is.EqualTo(1));
    }

    [Test]
    public void CalculateMoney_Atom_ExampleFromSpec_Returns160()
    {
        // Spec example: Atom nucleus 10, electrons 4+4+0+0 = 8, fours = 2
        // Money = 10 × 8 × 2 = 160
        var atom = new Atom(4, 4, 0, 0, 10);
        var money = AtomMoneyCalculator.CalculateMoney(atom);

        Assert.That(money, Is.EqualTo(160));
    }

    [Test]
    public void CalculateMoney_Atom_OneFour_ReturnsCorrectValue()
    {
        // X=5, electrons 4+0+0+0=4, fours=1 → Money = 5 × 4 × 1 = 20
        var atom = new Atom(4, 0, 0, 0, 5);
        var money = AtomMoneyCalculator.CalculateMoney(atom);

        Assert.That(money, Is.EqualTo(20));
    }

    [Test]
    public void CalculateMoney_Atom_AllFours_ReturnsCorrectValue()
    {
        // X=3, electrons 4+4+4+4=16, fours=4 → Money = 3 × 16 × 4 = 192
        var atom = new Atom(4, 4, 4, 4, 3);
        var money = AtomMoneyCalculator.CalculateMoney(atom);

        Assert.That(money, Is.EqualTo(192));
    }

    [Test]
    public void CalculateCompoundMoney_TwoAtoms_AppliesBondMultiplier()
    {
        var atomA = new Atom(4, 0, 0, 0, 5);  // Money = 5 × 4 × 1 = 20
        var atomB = new Atom(4, 0, 0, 0, 10); // Money = 10 × 4 × 1 = 40

        // Weak bond (1): (20 + 40) × 1 = 60
        var weak = AtomMoneyCalculator.CalculateCompoundMoney(atomA, atomB, (int)BondMultiplier.Weak);
        Assert.That(weak, Is.EqualTo(60));

        // Powerful bond (4): (20 + 40) × 4 = 240
        var powerful = AtomMoneyCalculator.CalculateCompoundMoney(atomA, atomB, (int)BondMultiplier.Powerful);
        Assert.That(powerful, Is.EqualTo(240));
    }

    [Test]
    public void CalculateMoney_SingleAtomCompound_UsesAtomValue()
    {
        var matter = new Compound(new Atom(4, 0, 0, 0, 5));

        Assert.That(AtomMoneyCalculator.CalculateMoney(matter), Is.EqualTo(20));
    }

    [Test]
    public void CalculateMoney_Compound_AppliesEveryBondStrength()
    {
        var matter = new Compound("*");
        matter.Atoms.Add(new PositionedAtom(new Atom(4, 0, 0, 0, 5), 0, 0));
        matter.Atoms.Add(new PositionedAtom(new Atom(4, 0, 0, 0, 10), 1, 0));
        matter.Atoms.Add(new PositionedAtom(new Atom(4, 0, 0, 0, 2), 2, 0));
        matter.Bonds.Add(new CompoundBond((0, 0), (1, 0), 2));
        matter.Bonds.Add(new CompoundBond((1, 0), (2, 0), 3));

        // (20 + 40 + 8) × 2 × 3 = 408.
        Assert.That(AtomMoneyCalculator.CalculateMoney(matter), Is.EqualTo(408));
    }

    [Test]
    public void CalculateMoney_Container_SumsAllStoredMatter()
    {
        var container = new MatterContainer((0, 0), capacity: 2);
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 10)));

        Assert.That(AtomMoneyCalculator.CalculateMoney(container), Is.EqualTo(60));
    }

    [Test]
    public void BondMultiplier_Enum_HasCorrectValues()
    {
        Assert.That((int)BondMultiplier.Weak, Is.EqualTo(1));
        Assert.That((int)BondMultiplier.Moderate, Is.EqualTo(2));
        Assert.That((int)BondMultiplier.Strong, Is.EqualTo(3));
        Assert.That((int)BondMultiplier.Powerful, Is.EqualTo(4));
    }
}

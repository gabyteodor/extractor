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
    public void CalculateMoney_Atom_WithNoFours_ReturnsZero()
    {
        // X × sum × fours; fours = 0 so money = 0
        var atom = new Atom(1, 2, 3, 0, 10);
        var money = AtomMoneyCalculator.CalculateMoney(atom);

        Assert.That(money, Is.EqualTo(0));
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
    public void BondMultiplier_Enum_HasCorrectValues()
    {
        Assert.That((int)BondMultiplier.Weak, Is.EqualTo(1));
        Assert.That((int)BondMultiplier.Moderate, Is.EqualTo(2));
        Assert.That((int)BondMultiplier.Strong, Is.EqualTo(3));
        Assert.That((int)BondMultiplier.Powerful, Is.EqualTo(4));
    }
}

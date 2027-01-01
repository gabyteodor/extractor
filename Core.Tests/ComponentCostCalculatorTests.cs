// File: ComponentCostCalculatorTests.cs
// Purpose: Unit tests for component purchase costs and refunds.
// Spec: Section 9 - Money & Economy
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ComponentCostCalculatorTests
{
    [TestCase("CS")]
    [TestCase("AP")]
    [TestCase("EE")]
    [TestCase("CON")]
    public void CalculateCost_StandardTypes_UsesBaseAndHundredIncrement(string typeId)
    {
        Assert.That(ComponentCostCalculator.CalculateCost(typeId, 0), Is.EqualTo(1000));
        Assert.That(ComponentCostCalculator.CalculateCost(typeId, 1), Is.EqualTo(1100));
        Assert.That(ComponentCostCalculator.CalculateCost(typeId, 3), Is.EqualTo(1300));
    }

    [TestCase("AA")]
    [TestCase("AC")]
    [TestCase("EF")]
    [TestCase("NF")]
    [TestCase("EH")]
    [TestCase("LE")]
    [TestCase("CE")]
    [TestCase("CH")]
    [TestCase("FZ")]
    [TestCase("CF")]
    [TestCase("ROT")]
    [TestCase("MIR")]
    [TestCase("REV")]
    [TestCase("PM")]
    [TestCase("SPL")]
    [TestCase("CSP")]
    [TestCase("CNF")]
    [TestCase("CLF")]
    [TestCase("CCF")]
    [TestCase("CBF")]
    [TestCase("CSF")]
    [TestCase("IF")]
    public void CalculateCost_OtherTypes_UsesBaseAndFiveHundredIncrement(string typeId)
    {
        Assert.That(ComponentCostCalculator.CalculateCost(typeId, 0), Is.EqualTo(10000));
        Assert.That(ComponentCostCalculator.CalculateCost(typeId, 1), Is.EqualTo(10500));
        Assert.That(ComponentCostCalculator.CalculateCost(typeId, 4), Is.EqualTo(12000));
    }

    [Test]
    public void CalculateCost_NegativeInstanceCount_ClampsToZero()
    {
        Assert.That(ComponentCostCalculator.CalculateCost("EE", -2), Is.EqualTo(1000));
    }

    [Test]
    public void GetRefund_ReturnsRecordedPurchasePrice()
    {
        var component = new RotatorComponent((0, 0)) { PurchasePrice = 11500 };
        Assert.That(ComponentCostCalculator.GetRefund(component), Is.EqualTo(11500));
    }

    [Test]
    public void GetRefund_StarterOrInvalidPrice_ReturnsZero()
    {
        Assert.That(ComponentCostCalculator.GetRefund(new RotatorComponent((0, 0))), Is.Zero);
        Assert.That(ComponentCostCalculator.GetRefund(new RotatorComponent((0, 0)) { PurchasePrice = -5 }), Is.Zero);
        Assert.That(ComponentCostCalculator.GetRefund(new RotatorComponent((0, 0)) { PurchasePrice = double.NaN }), Is.Zero);
    }
}

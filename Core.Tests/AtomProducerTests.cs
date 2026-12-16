// File: AtomProducerTests.cs
// Purpose: Unit tests for the AtomProducer (AP) component.
// Spec: Section 4.2 - Production Components
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class AtomProducerTests
{
    [Test]
    public void AtomProducer_TypeId_IsAP()
    {
        var ap = new AtomProducer((0, 0));
        Assert.That(ap.TypeId, Is.EqualTo("AP"));
    }

    [Test]
    public void AtomProducer_Tier_IsThree()
    {
        var ap = new AtomProducer((0, 0));
        Assert.That(ap.Tier, Is.EqualTo(3));
    }

    [Test]
    public void AtomProducer_Process_WithoutInputs_ReturnsFalse()
    {
        var ap = new AtomProducer((0, 0));
        var result = ap.Process(1.0);

        Assert.That(result, Is.False);
    }

    [Test]
    public void AtomProducer_AttractElectron_ReturnsFiveOutcomes()
    {
        var ap = new AtomProducer((0, 0));
        var outcomes = ap.AttractElectron(1);

        Assert.That(outcomes.Count, Is.EqualTo(5));
    }

    [Test]
    public void AtomProducer_AttractElectron_OutcomesSumTo100Percent()
    {
        var ap = new AtomProducer((0, 0));
        var outcomes = ap.AttractElectron(1);

        double sum = outcomes.Sum(o => o.Value);
        Assert.That(sum, Is.EqualTo(100).Within(0.01));
    }

    [Test]
    public void AtomProducer_AttractElectron_WeightsAre15_45_35_4_1()
    {
        var ap = new AtomProducer((0, 0));
        var outcomes = ap.AttractElectron(1);

        var expected = new[] { 15.0, 45.0, 35.0, 4.0, 1.0 };
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.That(outcomes[i].Value, Is.EqualTo(expected[i]).Within(0.01));
        }
    }
}

// File: ProbabilityCalculatorTests.cs
// Purpose: Unit tests for the AA exponential probability distribution.
// Spec: Section 4.2 - Atom Accelerator Logic
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ProbabilityCalculatorTests
{
    [Test]
    public void CalculateDistribution_X1_ReturnsTwoOutcomesSummingTo100()
    {
        var outcomes = ProbabilityCalculator.CalculateDistribution(1);

        Assert.That(outcomes.Count, Is.EqualTo(2));
        double sum = outcomes.Sum(o => o.Probability);
        Assert.That(sum, Is.EqualTo(100).Within(0.01));
    }

    [Test]
    public void CalculateDistribution_X10_ReturnsElevenOutcomesSummingTo100()
    {
        var outcomes = ProbabilityCalculator.CalculateDistribution(10);

        Assert.That(outcomes.Count, Is.EqualTo(11));
        double sum = outcomes.Sum(o => o.Probability);
        Assert.That(sum, Is.EqualTo(100).Within(0.01));
    }

    [Test]
    public void CalculateDistribution_OutcomesAreMonotonicallyDecreasing()
    {
        var outcomes = ProbabilityCalculator.CalculateDistribution(10);

        for (int i = 1; i < outcomes.Count; i++)
        {
            Assert.That(outcomes[i - 1].Probability, Is.GreaterThanOrEqualTo(outcomes[i].Probability));
        }
    }

    [Test]
    public void CalculateDistribution_X1_P1Is62_5Percent_P2Is37_5Percent()
    {
        var outcomes = ProbabilityCalculator.CalculateDistribution(1);

        var p1 = outcomes.FirstOrDefault(o => o.NucleusNumber == 1);
        var p2 = outcomes.FirstOrDefault(o => o.NucleusNumber == 2);

        Assert.That(p1, Is.Not.Null);
        Assert.That(p2, Is.Not.Null);
        Assert.That(p1.Probability, Is.EqualTo(62.5).Within(0.01));
        Assert.That(p2.Probability, Is.EqualTo(37.5).Within(0.01));
    }

    [Test]
    public void CalculateDistribution_AllOutcomesWithinRangeXTo2X()
    {
        var outcomes = ProbabilityCalculator.CalculateDistribution(7);

        foreach (var outcome in outcomes)
        {
            Assert.That(outcome.NucleusNumber, Is.GreaterThanOrEqualTo(7));
            Assert.That(outcome.NucleusNumber, Is.LessThanOrEqualTo(14));
        }
    }

    [Test]
    public void CalculateDistribution_X50_ThrowsArgumentException_2XEquals100()
    {
        // 2*50 = 100, which is not < 100, so should throw
        Assert.Throws<ArgumentException>(() => ProbabilityCalculator.CalculateDistribution(50));
    }

    [Test]
    public void GetProbabilityForNucleus_ReturnsCorrectProbability()
    {
        var outcomes = ProbabilityCalculator.CalculateDistribution(10);
        var prob = ProbabilityCalculator.GetProbabilityForNucleus(outcomes, 10);

        Assert.That(prob, Is.GreaterThan(0));
    }
}

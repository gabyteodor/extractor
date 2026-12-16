// File: ProbabilityCalculator.cs
// Purpose: Calculates the linear probability distribution for the Atom Accelerator.
// P(Q) = k × (2X - Q + 1) where k = 200.0 / ((X + 1) × (X + 2))
// Q ∈ [X, 2X], with 2X < 100
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents a probability outcome for the Atom Accelerator.
/// </summary>
public class AaOutcome
{
    /// <summary>
    /// The resulting nucleus number Q.
    /// </summary>
    public int NucleusNumber { get; }

    /// <summary>
    /// The probability of this outcome, as a percentage (0-100).
    /// </summary>
    public double Probability { get; }

    /// <summary>
    /// Creates a new AA outcome.
    /// </summary>
    /// <param nucleusNumber">The resulting nucleus number Q.</param>
    /// <param probability">The probability percentage.</param>
    public AaOutcome(int nucleusNumber, double probability)
    {
        NucleusNumber = nucleusNumber;
        Probability = probability;
    }

    public override string ToString()
    {
        return $"Q={NucleusNumber}: {Probability:F2}%";
    }
}

/// <summary>
/// Provides linear probability distribution calculations for the Atom Accelerator.
/// Formula: P(Q) = k × (2X - Q + 1) where k = 200.0 / ((X + 1) × (X + 2))
/// Valid for any X where 2X < 100.
/// </summary>
public static class ProbabilityCalculator
{
    /// <summary>
    /// Calculates the probability distribution for the Atom Accelerator.
    /// Returns outcomes from Q=X to Q=2X, with probabilities summing to 100%.
    /// </summary>
    /// <param name="x">The input atom nucleus number X.</param>
    /// <returns>A collection of AA outcomes with their probabilities.</returns>
    /// <exception cref="ArgumentException">Thrown when 2X >= 100.</exception>
    public static List<AaOutcome> CalculateDistribution(int x)
    {
        if (2 * x >= 100)
        {
            throw new ArgumentException(
                $"Invalid X value: {x}. Requires 2X < 100, but 2X = {2 * x}.");
        }

        // k = 200.0 / ((X + 1) × (X + 2))
        double k = 200.0 / ((x + 1) * (x + 2));

        var outcomes = new List<AaOutcome>();

        // Q ranges from X to 2X inclusive
        for (int q = x; q <= 2 * x; q++)
        {
            // P(Q) = k × (2X - Q + 1)
            double probability = k * (2 * x - q + 1);
            outcomes.Add(new AaOutcome(q, probability));
        }

        return outcomes;
    }

    /// <summary>
    /// Verifies that the probability distribution sums to 100%.
    /// </summary>
    /// <param name="outcomes">The outcomes to verify.</param>
    /// <returns>true if the probabilities sum to 100% (within floating point tolerance).</returns>
    public static bool VerifyDistributionSum(List<AaOutcome> outcomes)
    {
        double total = outcomes.Sum(o => o.Probability);
        return Math.Abs(total - 100.0) < 0.01;
    }

    /// <summary>
    /// Gets a specific outcome by nucleus number.
    /// </summary>
    /// <param name="outcomes">The list of outcomes.</param>
    /// <param name="nucleusNumber">The nucleus number to find.</param>
    /// <returns>The probability for the specified nucleus number, or -1 if not found.</returns>
    public static double GetProbabilityForNucleus(List<AaOutcome> outcomes, int nucleusNumber)
    {
        var outcome = outcomes.FirstOrDefault(o => o.NucleusNumber == nucleusNumber);
        return outcome?.Probability ?? -1.0;
    }
}
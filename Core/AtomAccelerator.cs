// File: AtomAccelerator.cs
// Purpose: AA (Atom Accelerator) component.
// Takes 2 same-type atoms X, produces 1 atom nucleus X→2X (where 2X < 100).
// Linear probability distribution: P(Q) = k × (2X - Q + 1) where k = 200/((X+1)(X+2))
// Electrons preserved, only nucleus changes.
// Limit: 2X ≥ 100 not allowed.
// Only 11 outcomes summing to 100%, with P(2X) > 0 (very low but not impossible)
using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents the result of an Atom Accelerator operation.
/// </summary>
public class AaResult
{
    /// <summary>
    /// The original atom nucleus number X.
    /// </summary>
    public int OriginalNucleus { get; }

    /// <summary>
    /// The new atom nucleus number Q (where X ≤ Q ≤ 2X).
    /// </summary>
    public int NewNucleus { get; }

    /// <summary>
    /// The probability of this outcome, as a percentage.
    /// </summary>
    public double Probability { get; }

    /// <summary>
    /// The number of electrons preserved from the original atoms.
    /// </summary>
    public int ElectronsPreserved { get; }

    /// <summary>
    /// Creates a new AA result.
    /// </summary>
    /// <param name="originalNucleus">The original atom nucleus X.</param>
    /// <param name="newNucleus">The new atom nucleus Q.</param>
    /// <param name="probability">The probability percentage.</param>
    /// <param name="electronsPreserved">Electrons preserved.</param>
    public AaResult(int originalNucleus, int newNucleus, double probability, int electronsPreserved)
    {
        OriginalNucleus = originalNucleus;
        NewNucleus = newNucleus;
        Probability = probability;
        ElectronsPreserved = electronsPreserved;
    }

    public override string ToString()
    {
        return $"AA: {OriginalNucleus}→{NewNucleus} ({Probability:F2}%), Electrons: {ElectronsPreserved}";
    }
}

/// <summary>
/// Atom Accelerator component that fuses 2 same-type atoms into one atom
/// with a linear probability distribution.
/// </summary>
public class AtomAccelerator : Component
{
    /// <summary>
    /// The minimum nucleus number allowed as input.
    /// </summary>
    public const int MinNucleus = 1;

    /// <summary>
    /// The maximum nucleus number allowed as input (2X < 100, so X ≤ 49).
    /// </summary>
    public const int MaxNucleus = 49;

    /// <summary>
    /// The two input atoms to be accelerated.
    /// </summary>
    public Atom Atom1 { get; set; }

    /// <summary>
    /// The second input atom (must be same type as Atom1).
    /// </summary>
    public Atom Atom2 { get; set; }

    /// <summary>
    /// Creates a new AtomAccelerator component.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The rotation in degrees.</param>
    public AtomAccelerator((int X, int Y) position, int rotation = 0)
        : base("AA", 15, position, rotation,
            inputs: (1, 1, 1, 1), // Needs 1 electron per side from each atom
            outputs: (0, 0, 0, 0), // No outputs (consumed)
            maxConnectors: 4)
    {
        TypeId = "AA";
        Tier = 15;
        State = ComponentState.Idle;
        Atom1 = null;
        Atom2 = null;
    }

    /// <summary>
    /// Attempts to accelerate the two input atoms.
    /// Uses the linear probability distribution P(Q) = k × (2X - Q + 1).
    /// </summary>
    /// <returns>AaResult if successful, null if conditions not met.</returns>
    public AaResult Accelerate()
    {
        // Validate: both atoms must be set and be the same type (same nucleus number)
        if (Atom1 == null || Atom2 == null || Atom1.NucleusNumber != Atom2.NucleusNumber)
        {
            return null;
        }

        // Get the nucleus number from the atom type
        // For atoms, the nucleus number is the atom type number (1-99)
        int x = Atom1.NucleusNumber;

        // Validate: 2X < 100
        if (2 * x >= 100)
        {
            return null; // Not allowed per spec
        }

        // Calculate the probability distribution
        var outcomes = ProbabilityCalculator.CalculateDistribution(x);

        if (outcomes == null || outcomes.Count == 0)
        {
            return null;
        }

        // Select a random outcome based on probabilities
        // Simple random selection - in production would use weighted random
        var random = new Random();
        double total = outcomes.Sum(o => o.Probability);
        double randomValue = random.NextDouble() * total;
        double cumulative = 0.0;

        AaOutcome selectedOutcome = outcomes[0];
        foreach (var outcome in outcomes)
        {
            cumulative += outcome.Probability;
            if (randomValue <= cumulative)
            {
                selectedOutcome = outcome;
                break;
            }
        }

        // Create the AA result from the selected outcome
        int electronsPreserved = Atom1.TotalElectrons; // Electrons are preserved
        var selected = new AaResult(
            originalNucleus: selectedOutcome.NucleusNumber,
            newNucleus: selectedOutcome.NucleusNumber,
            probability: selectedOutcome.Probability,
            electronsPreserved: electronsPreserved
        );

        // Create a new atom with the same electron positions
        var newAtom = new Atom(Atom1.Top, Atom1.Right, Atom1.Bottom, Atom1.Left);

        // Return the AA result
        return selected;
    }

    /// <summary>
    /// Updates the component state (called per game tick).
    /// </summary>
    /// <param name="elapsedSeconds">Time elapsed since last update.</param>
    public void Update(double elapsedSeconds)
    {
        // AA doesn't have continuous production - it's a one-time operation
        State = ComponentState.Idle;
    }

    public override string ToString()
    {
        return $"AtomAccelerator(Input1={Atom1 != null}, Input2={Atom2 != null}, Tier={Tier})";
    }
}
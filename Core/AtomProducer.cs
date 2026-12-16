// File: AtomProducer.cs
// Purpose: AP (Atom Producer) production component.
// Combines EE+CS inputs, probability-based electron attachment (15/45/35/4/1 distribution).
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents an Atom Producer component.
/// Combines EE and CS inputs to produce atoms with probability-based electron attachment.
/// </summary>
public class AtomProducer : Component
{
    /// <summary>
    /// The electron emitter input component.
    /// </summary>
    public ElectronEmitter EEInput { get; set; }

    /// <summary>
    /// The core stabilizer input component.
    /// </summary>
    public CoreStabilizer CSInput { get; set; }

    /// <summary>
    /// Creates a new AtomProducer component.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The rotation in degrees.</param>
    public AtomProducer((int X, int Y) position, int rotation = 0)
        : base("AP", 3, position, rotation,
            inputs: (1, 1, 1, 1), // Needs 1 electron per side from EE and CS
            outputs: (1, 1, 1, 1), // 1 output electron area
            maxConnectors: 8)
    {
        TypeId = "AP";
        Tier = 3;
        State = ComponentState.Idle;
        EEInput = null;
        CSInput = null;
    }

    /// <summary>
    /// Processes the component, attaching electrons based on the probability distribution.
    /// </summary>
    /// <param name="elapsedSeconds">Time elapsed since last update.</param>
    /// <returns>true if processing was successful.</returns>
    public bool Process(double elapsedSeconds)
    {
        State = ComponentState.Processing;

        if (EEInput == null || CSInput == null)
        {
            return false;
        }

        // The AP combines electrons from EE and CS inputs
        // The AP attaches an electron to the nucleus based on the probability distribution
        // 15/45/35/4/1 distribution for nucleus number increase

        // Use nucleus number 1 as default for the produced atom
        // The nucleus number will be determined by the game configuration or schematic
        int currentNucleus = 1;

        // Attract an electron using the probability distribution
        var outcomes = AttractElectron(currentNucleus);

        // Select an outcome based on probabilities (roulette wheel selection)
        var random = new Random();
        double total = outcomes.Sum(o => o.Value);
        double randomValue = random.NextDouble() * total;
        double cumulative = 0.0;

        int selectedNucleus = currentNucleus; // Default: no change
        foreach (var outcome in outcomes)
        {
            cumulative += outcome.Value;
            if (randomValue <= cumulative)
            {
                selectedNucleus = outcome.Key;
                break;
            }
        }

        // Create a new atom with the increased nucleus number
        // Preserve electron distribution: EE provides 1 electron per side, CS provides alternating
        // The new atom starts with electrons from the EE input pattern
        var newAtom = new Atom(1, 1, 1, 1, selectedNucleus);

        // Mark as processed
        return true;
    }

    /// <summary>
    /// Attracts an electron to the atom nucleus using the probability distribution.
    /// </summary>
    /// <param name="nucleusNumber">The current nucleus number X.</param>
    /// <returns>A list of possible outcomes with probabilities.</returns>
    public List<KeyValuePair<int, double>> AttractElectron(int nucleusNumber)
    {
        // AP probability distribution: 15/45/35/4/1
        // These are relative weights for nucleus number increases
        var weights = new[] { 15, 45, 35, 4, 1 };
        var totalWeight = weights.Sum();

        var outcomes = new List<KeyValuePair<int, double>>();
        for (int i = 0; i < weights.Length; i++)
        {
            double probability = ((double)weights[i] / totalWeight) * 100.0;
            int newNucleus = nucleusNumber + i + 1; // +1 because outcomes start from X to 2X
            outcomes.Add(new KeyValuePair<int, double>(newNucleus, probability));
        }

        return outcomes;
    }

    public override string ToString()
    {
        return $"AtomProducer(EE={EEInput != null}, CS={CSInput != null}, Outputs={Outputs.Top},{Outputs.Right},{Outputs.Bottom},{Outputs.Left})";
    }
}
// File: AtomProducer.cs
// Purpose: Combines CS nucleus numbers and an EE charge cap into atoms with a
//          randomized electron distribution across their four sides.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Produces atoms using a nucleus from a Core Stabilizer and an electron charge
/// cap supplied by a connected Electron Emitter.
/// </summary>
public class AtomProducer : Component
{
    private const int InputCapacity = 64;
    private const int OutputCapacity = 16;
    private readonly Queue<int> _nuclei = new();
    private readonly Queue<Compound> _outputs = new();
    private bool _inProgress;
    private double _productionRate = 1.0;
    private int _cycleNucleus;
    private int[] _cycleSides = new int[4];

    /// <summary>
    /// Gets or sets the maximum synthesis cycles per second.
    /// </summary>
    public double ProductionRate
    {
        get => _productionRate;
        set => _productionRate = double.IsFinite(value) && value >= 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>
    /// Gets the electron charge cap supplied by the connected emitter.
    /// </summary>
    public int MaximumElectronsPerAtom { get; private set; }

    /// <summary>
    /// Gets the buffered nucleus count.
    /// </summary>
    public int NucleusBuffer => _nuclei.Count;

    /// <summary>
    /// Whether at least one additional nucleus can be buffered.
    /// </summary>
    public bool CanAcceptNucleus => _nuclei.Count < InputCapacity;

    /// <summary>
    /// Gets the completed output count waiting for transfer.
    /// </summary>
    public int OutputBuffer => _outputs.Count;

    /// <summary>
    /// Gets progress through the active cycle, from 0 to 1.
    /// </summary>
    public double CycleProgress { get; private set; }

    /// <summary>
    /// Gets a user-facing description of the current production state.
    /// </summary>
    public string WaitingReason => _outputs.Count >= OutputCapacity ? "Output blocked"
        : _inProgress ? "Processing"
        : _nuclei.Count == 0 ? "Need nucleus"
        : MaximumElectronsPerAtom <= 0 ? "Need EE"
        : "Ready";

    /// <summary>
    /// Creates an atom producer.
    /// </summary>
    public AtomProducer((int X, int Y) position, int rotation = 0)
        : base("AP", 3, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 3)
    {
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Changes the charge cap supplied by the connected emitter.
    /// </summary>
    public void SetMaximumElectronsPerAtom(int maximum)
    {
        MaximumElectronsPerAtom = Math.Clamp(maximum, 0, 16);
    }

    /// <summary>
    /// Adds a CS nucleus number if input space is available.
    /// </summary>
    public bool TryAddNucleus(int nucleusNumber)
    {
        if (nucleusNumber < 1) throw new ArgumentOutOfRangeException(nameof(nucleusNumber));
        if (_nuclei.Count >= InputCapacity) return false;
        _nuclei.Enqueue(nucleusNumber);
        return true;
    }

    /// <summary>
    /// Removes the oldest completed atom from the output buffer.
    /// </summary>
    public Compound? TakeOutput() => _outputs.Count == 0 ? null : _outputs.Dequeue();

    /// <summary>
    /// Builds a preview without consuming inputs.
    /// </summary>
    public Compound CreatePreview(int nucleusNumber = 1) =>
        new(AtomPattern.Create(nucleusNumber, Math.Clamp(MaximumElectronsPerAtom <= 0 ? 1 : MaximumElectronsPerAtom, 1, 16), Rotation));

    /// <summary>
    /// Runs production and returns the number of atoms completed. Power-up effects
    /// are snapshotted when each cycle starts; an active effect does not alter a
    /// cycle that is already in progress.
    /// </summary>
    /// <param name="elapsedSeconds">Elapsed production time in seconds.</param>
    /// <param name="effects">Active power-up snapshot for this tick, or null.</param>
    public int Produce(double elapsedSeconds, PowerUpEffects? effects = null)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
        if (ProductionRate <= 0)
        {
            State = ComponentState.Idle;
            return 0;
        }

        var remaining = elapsedSeconds;
        var produced = 0;
        while (remaining > 1e-9)
        {
            if (_outputs.Count >= OutputCapacity)
            {
                State = ComponentState.WaitingOutput;
                break;
            }

            if (!_inProgress)
            {
                if (_nuclei.Count == 0 || MaximumElectronsPerAtom <= 0)
                {
                    State = ComponentState.WaitingInput;
                    break;
                }

                _cycleNucleus = _nuclei.Dequeue();
                if (effects is not null
                    && effects.TryGetStableBlueprint(Position, out var blueprint))
                {
                    _cycleNucleus = blueprint.NucleusNumber;
                    _cycleSides = new[] { blueprint.Top, blueprint.Right, blueprint.Bottom, blueprint.Left };
                }
                else
                {
                    SideOddsPayload? sideOdds = null;
                    if (effects is not null
                        && effects.TryGetSideOdds(Position, out var payload))
                    {
                        sideOdds = payload;
                    }

                    var continuationChance = effects is not null && effects.IsOverchargeActive(Position)
                        ? 0.80
                        : 0.25;
                    _cycleSides = RollElectrons(MaximumElectronsPerAtom, Random.Shared, continuationChance, sideOdds);
                }

                CycleProgress = 0;
                _inProgress = true;
                State = ComponentState.Processing;
            }

            var secondsNeeded = (1 - CycleProgress) / ProductionRate;
            if (remaining + 1e-9 < secondsNeeded)
            {
                CycleProgress += remaining * ProductionRate;
                remaining = 0;
                break;
            }

            remaining -= secondsNeeded;
            var producedAtom = new Compound(new Atom(_cycleSides[0], _cycleSides[1], _cycleSides[2], _cycleSides[3], _cycleNucleus));
            _outputs.Enqueue(producedAtom);
            MarkProcessed(producedAtom, Component.ProducedAtomAction);
            produced++;
            _inProgress = false;
            CycleProgress = 0;
        }

        if (_outputs.Count >= OutputCapacity)
        {
            State = ComponentState.WaitingOutput;
        }
        else if (_inProgress)
        {
            State = ComponentState.Processing;
        }
        else
        {
            State = _nuclei.Count == 0 || MaximumElectronsPerAtom <= 0
                ? ComponentState.WaitingInput
                : ComponentState.Idle;
        }

        return produced;
    }

    /// <summary>
    /// Compatibility wrapper that reports whether a cycle completed.
    /// </summary>
    public bool Process(double elapsedSeconds) => Produce(elapsedSeconds) > 0;

    private static int[] RollElectrons(
        int cap, Random rng, double continuationChance = 0.25, SideOddsPayload? guaranteed = null)
    {
        var sides = new int[4];
        var free = new List<int> { 0, 1, 2, 3 };
        if (guaranteed is { } sideOdds)
        {
            sides[sideOdds.Side] = Math.Clamp(sideOdds.Electrons, 1, 4);
            free.Remove(sideOdds.Side);
        }

        if (cap <= 0) return sides;

        var remaining = cap;

        while (free.Count > 0 && remaining > 0)
        {
            var roll = WeightedRoll(rng);
            roll = Math.Min(roll, Math.Min(4, remaining));
            if (roll < 1) roll = 1;

            var index = rng.Next(free.Count);
            var side = free[index];
            free.RemoveAt(index);
            sides[side] = roll;
            remaining -= roll;

            if (free.Count == 0 || remaining <= 0) break;
            if (rng.NextDouble() >= continuationChance) break;
        }

        return sides;
    }

    private static int WeightedRoll(Random rng)
    {
        var r = rng.NextDouble();
        if (r < 0.50) return 1;
        if (r < 0.85) return 2;
        if (r < 0.95) return 3;
        return 4;
    }

    public override string ToString() =>
        $"AtomProducer(Nuclei={NucleusBuffer}, Cap={MaximumElectronsPerAtom}, Output={OutputBuffer})";
}

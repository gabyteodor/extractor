// File: AtomProducer.cs
// Purpose: Combines CS nucleus numbers and EE electrons into deterministic single-atom compounds.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Produces atoms using a fixed nucleus and electron recipe.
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
    private int _cycleElectrons;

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
    /// Gets the configured electron count for subsequent cycles.
    /// </summary>
    public int ElectronsPerAtom { get; private set; } = 1;

    /// <summary>
    /// Gets the charge limit supplied by connected emitter upgrades.
    /// </summary>
    public int MaximumElectronsPerAtom { get; private set; } = 1;

    /// <summary>
    /// Gets the buffered electron count.
    /// </summary>
    public int ElectronBuffer { get; private set; }

    /// <summary>
    /// Gets the buffered nucleus count.
    /// </summary>
    public int NucleusBuffer => _nuclei.Count;

    /// <summary>
    /// Gets the completed output count waiting for transfer.
    /// </summary>
    public int OutputBuffer => _outputs.Count;

    /// <summary>
    /// Whether at least one additional electron can be buffered.
    /// </summary>
    public bool CanAcceptElectron => ElectronBuffer < InputCapacity;

    /// <summary>
    /// Whether at least one additional nucleus can be buffered.
    /// </summary>
    public bool CanAcceptNucleus => _nuclei.Count < InputCapacity;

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
        : ElectronBuffer < ElectronsPerAtom ? "Need electrons"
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
    /// Changes the charge limit and clamps the configured recipe if necessary.
    /// </summary>
    public void SetMaximumElectronsPerAtom(int maximum)
    {
        MaximumElectronsPerAtom = Math.Clamp(maximum, 1, 16);
        ElectronsPerAtom = Math.Min(ElectronsPerAtom, MaximumElectronsPerAtom);
    }

    /// <summary>
    /// Configures electrons consumed by each subsequent atom.
    /// </summary>
    public bool TryConfigureElectrons(int electronCount)
    {
        if (electronCount < 1 || electronCount > MaximumElectronsPerAtom) return false;
        ElectronsPerAtom = electronCount;
        return true;
    }

    /// <summary>
    /// Adds an electron if input space is available.
    /// </summary>
    public bool TryAddElectron()
    {
        if (ElectronBuffer >= InputCapacity) return false;
        ElectronBuffer++;
        return true;
    }

    /// <summary>
    /// Adds a CS nucleus number if input space is available. No electrons are attached by this input.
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
        new(AtomPattern.Create(nucleusNumber, ElectronsPerAtom, Rotation));

    /// <summary>
    /// Runs production and returns the number of atoms completed.
    /// </summary>
    public int Produce(double elapsedSeconds)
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
                if (_nuclei.Count == 0 || ElectronBuffer < ElectronsPerAtom)
                {
                    State = ComponentState.WaitingInput;
                    break;
                }

                _cycleNucleus = _nuclei.Dequeue();
                _cycleElectrons = ElectronsPerAtom;
                ElectronBuffer -= _cycleElectrons;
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
            _outputs.Enqueue(new Compound(AtomPattern.Create(_cycleNucleus, _cycleElectrons, Rotation)));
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
            State = _nuclei.Count == 0 || ElectronBuffer < ElectronsPerAtom
                ? ComponentState.WaitingInput
                : ComponentState.Idle;
        }

        return produced;
    }

    /// <summary>
    /// Compatibility wrapper that reports whether a cycle completed.
    /// </summary>
    public bool Process(double elapsedSeconds) => Produce(elapsedSeconds) > 0;

    public override string ToString() =>
        $"AtomProducer(Charge={ElectronsPerAtom}, Nuclei={NucleusBuffer}, Electrons={ElectronBuffer}, Output={OutputBuffer})";
}

// File: ElectronEmitter.cs
// Purpose: Produces buffered electrons at an upgradable per-output rate.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Produces electrons independently on each connected output area.
/// </summary>
public class ElectronEmitter : Component
{
    public const int MaximumUpgradeLevel = 5;
    private const int OutputCapacity = 32;
    private double _productionRate = 1.0;
    private readonly Dictionary<PortSide, int> _buffers = Enum.GetValues<PortSide>().ToDictionary(side => side, _ => 0);
    private readonly Dictionary<PortSide, double> _progress = Enum.GetValues<PortSide>().ToDictionary(side => side, _ => 0.0);

    /// <summary>
    /// Gets or sets the electron production rate per connected output per second.
    /// </summary>
    public double ProductionRate
    {
        get => _productionRate;
        set => _productionRate = double.IsFinite(value) && value >= 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>
    /// Gets the emitter upgrade level.
    /// </summary>
    public int UpgradeLevel { get; private set; } = 1;

    /// <summary>
    /// Gets the maximum atom charge unlocked by this emitter.
    /// </summary>
    public int MaximumAtomCharge => Math.Min(16, 1 << (UpgradeLevel - 1));

    /// <summary>
    /// Gets the total number of electrons waiting in output buffers.
    /// </summary>
    public int BufferedElectrons => _buffers.Values.Sum();

    /// <summary>
    /// Creates an electron emitter.
    /// </summary>
    public ElectronEmitter((int X, int Y) position, int rotation = 0)
        : base("EE", 1, position, rotation,
            inputs: (0, 0, 0, 0), outputs: (1, 1, 1, 1), maxConnectors: 4)
    {
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Upgrades the emitter, doubling output and the supported atom charge.
    /// </summary>
    /// <returns>true when upgraded; false at maximum level.</returns>
    public bool Upgrade()
    {
        if (UpgradeLevel >= MaximumUpgradeLevel) return false;
        UpgradeLevel++;
        ProductionRate = MaximumAtomCharge;
        return true;
    }

    /// <summary>
    /// Produces whole electrons into connected output buffers.
    /// </summary>
    public int Produce(double elapsedSeconds, IEnumerable<PortSide> connectedOutputs)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
        var outputs = connectedOutputs.Distinct().ToArray();
        var produced = 0;
        var blocked = false;

        foreach (var side in outputs)
        {
            if (_buffers[side] >= OutputCapacity)
            {
                blocked = true;
                continue;
            }

            var total = _progress[side] + ProductionRate * elapsedSeconds;
            var whole = (int)Math.Floor(total + 1e-9);
            var accepted = Math.Min(whole, OutputCapacity - _buffers[side]);
            _buffers[side] += accepted;
            produced += accepted;
            _progress[side] = accepted < whole ? total - Math.Floor(total) : total - accepted;
            blocked |= _buffers[side] >= OutputCapacity;
        }

        State = outputs.Length == 0 ? ComponentState.Idle
            : blocked && produced == 0 ? ComponentState.WaitingOutput
            : ComponentState.Processing;
        return produced;
    }

    /// <summary>
    /// Gets the buffered electron count for one output.
    /// </summary>
    public int GetBuffer(PortSide side) => _buffers[side];

    /// <summary>
    /// Removes one electron from an output buffer.
    /// </summary>
    public bool TryTakeElectron(PortSide side)
    {
        if (_buffers[side] == 0) return false;
        _buffers[side]--;
        return true;
    }

    /// <summary>
    /// Marks the emitter active for compatibility with manual component updates.
    /// </summary>
    public void Update(double elapsedSeconds) => State = ComponentState.Processing;

    public override string ToString() =>
        $"ElectronEmitter(Level={UpgradeLevel}, Rate={ProductionRate}/s, Buffered={BufferedElectrons})";
}

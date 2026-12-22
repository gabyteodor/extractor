// File: CoreStabilizer.cs
// Purpose: Produces buffered, typed nuclei for atom production.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Produces nucleus numbers independently on each connected output, without electrons or atoms.
/// </summary>
public class CoreStabilizer : Component
{
    private const int OutputCapacity = 32;
    private double _productionRate = 1.0;
    private readonly Dictionary<PortSide, int> _buffers = Enum.GetValues<PortSide>()
        .ToDictionary(side => side, _ => 0);
    private readonly Dictionary<PortSide, double> _progress = Enum.GetValues<PortSide>()
        .ToDictionary(side => side, _ => 0.0);

    /// <summary>
    /// Gets or sets the element nucleus number produced by this stabilizer.
    /// </summary>
    public int ElementType { get; set; } = 1;

    /// <summary>
    /// Gets the single side on which this stabilizer emits nuclei.
    /// </summary>
    public PortSide OutputSide { get; private set; } = PortSide.Top;

    /// <summary>
    /// Moves the single nucleus output to the requested side. The stabilizer
    /// never has more than one output port.
    /// </summary>
    /// <param name="side">The side that becomes the output.</param>
    public void SetOutputSide(PortSide side)
    {
        OutputSide = side;
        Outputs = side switch
        {
            PortSide.Right => (0, 1, 0, 0),
            PortSide.Bottom => (0, 0, 1, 0),
            PortSide.Left => (0, 0, 0, 1),
            _ => (1, 0, 0, 0)
        };
    }

    /// <summary>
    /// Gets the output ports that can accept a connector. While no connector is
    /// attached, the single output can be placed on any side; once connected,
    /// only the configured output side remains.
    /// </summary>
    /// <param name="hasConnector">Whether a connector is already attached.</param>
    /// <returns>The output capacity per side (Top, Right, Bottom, Left).</returns>
    public (int Top, int Right, int Bottom, int Left) SelectableOutputs(bool hasConnector) =>
        hasConnector ? Outputs : (1, 1, 1, 1);

    /// <summary>
    /// Gets or sets the nucleus production rate per connected output per second.
    /// </summary>
    public double ProductionRate
    {
        get => _productionRate;
        set => _productionRate = double.IsFinite(value) && value >= 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>
    /// Gets the total number of nuclei waiting in output buffers.
    /// </summary>
    public int BufferedNuclei => _buffers.Values.Sum();

    /// <summary>
    /// Creates a core stabilizer.
    /// </summary>
    public CoreStabilizer((int X, int Y) position, int rotation = 0)
        : base("CS", 2, position, rotation,
            inputs: (0, 0, 0, 0), outputs: (1, 0, 0, 0), maxConnectors: 1)
    {
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Produces whole nucleus numbers into connected output buffers.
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
    /// Removes one nucleus number from an output buffer.
    /// </summary>
    public bool TryTakeNucleus(PortSide side, out int nucleusNumber)
    {
        if (_buffers[side] == 0)
        {
            nucleusNumber = 0;
            return false;
        }

        _buffers[side]--;
        nucleusNumber = ElementType;
        return true;
    }

    /// <summary>
    /// Marks the stabilizer active for compatibility with manual component updates.
    /// </summary>
    public void Update(double elapsedSeconds) => State = ComponentState.Processing;

    public override string ToString() =>
        $"CoreStabilizer(Nucleus={ElementType}, Rate={ProductionRate}/s, Buffered={BufferedNuclei})";
}

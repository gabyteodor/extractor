// File: GameTick.cs
// Purpose: Advances connected production components and transfers their buffered resources.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using MediatR;

namespace ElementalSynthesis.Core;

/// <summary>
/// Runs deterministic production over a snapshot of components and connectors.
/// </summary>
public class GameTick
{
    private readonly Component[] _components;
    private readonly Connector[] _connectors;
    private readonly Dictionary<Connector, int> _transferredByConnector = new();

    /// <summary>
    /// Gets the number of production-capable components processed in the last tick.
    /// </summary>
    public int ComponentsProcessed { get; private set; }

    /// <summary>
    /// Gets the number of atoms completed in the last tick.
    /// </summary>
    public int AtomsProduced { get; private set; }

    /// <summary>
    /// Gets the resource transfer count for each connector in the last tick.
    /// </summary>
    public IReadOnlyDictionary<Connector, int> TransferredByConnector => _transferredByConnector;

    /// <summary>
    /// Creates a tick processor without connectors for compatibility with isolated component tests.
    /// </summary>
    public GameTick(IEnumerable<Component> components, IMediator? mediator)
        : this(components, mediator, Array.Empty<Connector>())
    {
    }

    /// <summary>
    /// Creates a tick processor for a component network.
    /// </summary>
    public GameTick(IEnumerable<Component> components, IMediator? mediator, IEnumerable<Connector> connectors)
    {
        _components = components?.ToArray() ?? throw new ArgumentNullException(nameof(components));
        _connectors = connectors?.ToArray() ?? throw new ArgumentNullException(nameof(connectors));
    }

    /// <summary>
    /// Runs one game tick in deterministic substeps, independent of the caller's elapsed interval.
    /// </summary>
    public bool Tick(double elapsedSeconds)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0 || elapsedSeconds > 600)
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
        var byPosition = _components.ToDictionary(component => component.Position);
        ComponentsProcessed = _components.Count(component =>
            component is ElectronEmitter or CoreStabilizer or AtomProducer);
        AtomsProduced = 0;
        _transferredByConnector.Clear();

        var remaining = elapsedSeconds;
        var transferred = 0;
        while (remaining > 1e-9)
        {
            var step = Math.Min(0.1, remaining);
            transferred += TickStep(byPosition, step);
            remaining -= step;
        }

        return ComponentsProcessed > 0 || transferred > 0 || AtomsProduced > 0;
    }

    private int TickStep(IReadOnlyDictionary<(int X, int Y), Component> byPosition, double elapsedSeconds)
    {
        foreach (var emitter in _components.OfType<ElectronEmitter>())
        {
            var outputs = _connectors.Where(c => c.From == emitter.Position).Select(c => c.FromSide);
            emitter.Produce(elapsedSeconds, outputs);
        }

        foreach (var stabilizer in _components.OfType<CoreStabilizer>())
        {
            var outputs = _connectors.Where(c => c.From == stabilizer.Position).Select(c => c.FromSide);
            stabilizer.Produce(elapsedSeconds, outputs);
        }

        var transferred = Transfer(byPosition);
        foreach (var producer in _components.OfType<AtomProducer>())
        {
            producer.SetMaximumElectronsPerAtom(GetMaximumElectronsPerAtom(byPosition, _connectors, producer));
            AtomsProduced += producer.Produce(elapsedSeconds);
        }

        return transferred + Transfer(byPosition);
    }

    /// <summary>
    /// Gets the highest atom charge unlocked by emitters connected to a producer.
    /// </summary>
    public static int GetMaximumElectronsPerAtom(IReadOnlyDictionary<(int X, int Y), Component> byPosition,
        IEnumerable<Connector> connectors, AtomProducer producer)
    {
        var maximum = 1;
        foreach (var connector in connectors.Where(c => c.To == producer.Position))
        {
            if (byPosition.TryGetValue(connector.From, out var source) && source is ElectronEmitter emitter)
                maximum = Math.Max(maximum, emitter.MaximumAtomCharge);
        }

        return maximum;
    }

    private int Transfer(IReadOnlyDictionary<(int X, int Y), Component> byPosition)
    {
        var transferred = 0;
        foreach (var connector in _connectors)
        {
            if (!byPosition.TryGetValue(connector.From, out var source) ||
                !byPosition.TryGetValue(connector.To, out var target)) continue;

            if (source is ElectronEmitter emitter && target is AtomProducer electronTarget)
            {
                while (electronTarget.CanAcceptElectron && emitter.TryTakeElectron(connector.FromSide))
                {
                    electronTarget.TryAddElectron();
                    RecordTransfer(connector);
                    transferred++;
                }
            }
            else if (source is CoreStabilizer stabilizer && target is AtomProducer nucleusTarget)
            {
                while (nucleusTarget.CanAcceptNucleus && stabilizer.TryTakeNucleus(connector.FromSide, out var nucleus))
                {
                    nucleusTarget.TryAddNucleus(nucleus);
                    RecordTransfer(connector);
                    transferred++;
                }
            }
            else if (source is AtomProducer producer && target is MatterContainer container)
            {
                while (!container.IsFull && producer.TakeOutput() is { } matter)
                {
                    container.TryAdd(matter);
                    RecordTransfer(connector);
                    transferred++;
                }
            }
        }

        return transferred;
    }

    private void RecordTransfer(Connector connector)
    {
        _transferredByConnector[connector] = _transferredByConnector.GetValueOrDefault(connector) + 1;
    }
}

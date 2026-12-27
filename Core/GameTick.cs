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
/// Matter moves through every connector to any compatible input, so processing
/// components can be chained directly.
/// </summary>
public class GameTick
{
    private readonly Component[] _components;
    private readonly Connector[] _connectors;
    private readonly Compound? _winCompound;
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
    public GameTick(IEnumerable<Component> components, IMediator? mediator, IEnumerable<Connector> connectors,
        Compound? winCompound = null)
    {
        _components = components?.ToArray() ?? throw new ArgumentNullException(nameof(components));
        _connectors = connectors?.ToArray() ?? throw new ArgumentNullException(nameof(connectors));
        _winCompound = winCompound;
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
            component is ElectronEmitter or CoreStabilizer or AtomProducer or ElectronFilterComponent or NucleusFilterComponent or CompoundFilterComponent or PatternMatch or AtomAcceleratorComponent or AtomColliderComponent or EnhancerComponent or LinkEnhancer or CompoundEnricher or CompoundEnhancer or AtomicFuser or CompoundFuser or RotatorComponent or MirrorComponent or ReverserComponent or SplitterComponent);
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
        foreach (var stabilizer in _components.OfType<CoreStabilizer>())
        {
            var outputs = _connectors.Where(c => c.From == stabilizer.Position).Select(c => c.FromSide);
            stabilizer.Produce(elapsedSeconds, outputs);
        }

        var transferred = Transfer(byPosition);
        transferred += TransferContainerOutputs(byPosition);
        foreach (var producer in _components.OfType<AtomProducer>())
        {
            // Backpressure: do not produce when all connected output containers are full,
            // so completed atoms are not retained in the producer's output buffer.
            var outputConnectors = _connectors.Where(c => c.From == producer.Position).ToList();
            var connectedContainers = outputConnectors
                .Select(c => byPosition.TryGetValue(c.To, out var target) ? target as MatterContainer : null)
                .Where(container => container is not null)
                .Cast<MatterContainer>()
                .ToList();

            if (connectedContainers.Count > 0 && connectedContainers.All(container => container.IsFull))
            {
                producer.State = ComponentState.WaitingOutput;
                continue;
            }

            producer.SetMaximumElectronsPerAtom(GetMaximumElectronsPerAtom(byPosition, _connectors, producer));
            AtomsProduced += producer.Produce(elapsedSeconds);
        }

        // Enqueue atoms from connected producers into electron filters and advance their timers.
        foreach (var filter in _components.OfType<ElectronFilterComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.To == filter.Position))
            {
                if (!byPosition.TryGetValue(connector.From, out var source) || source is not AtomProducer producer)
                    continue;

                // Backpressure: only accept a new atom when the filter is idle.
                if (filter.PendingCount == 0)
                {
                    var matter = producer.TakeOutput();
                    if (matter is not null)
                    {
                        filter.EnqueueInput(matter);
                        RecordTransfer(connector);
                        transferred++;
                    }
                }
            }
            filter.Update(elapsedSeconds);
        }

        // Route processed filter atoms to their connected success/fail targets.
        foreach (var filter in _components.OfType<ElectronFilterComponent>())
        {
            var outputs = _connectors.Where(c => c.From == filter.Position).ToList();
            if (outputs.Count > 0)
                transferred += RouteMatterOutput(outputs[0], filter.TryTakeSuccess, byPosition);
            if (outputs.Count > 1)
                transferred += RouteMatterOutput(outputs[1], filter.TryTakeFail, byPosition);
        }

        // Nucleus Filter: enqueue, process, route.
        foreach (var filter in _components.OfType<NucleusFilterComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.To == filter.Position))
            {
                if (!byPosition.TryGetValue(connector.From, out var source) || source is not AtomProducer producer)
                    continue;

                // Backpressure: only accept a new atom when the filter is idle.
                if (filter.PendingCount == 0)
                {
                    var matter = producer.TakeOutput();
                    if (matter is not null)
                    {
                        filter.EnqueueInput(matter);
                        RecordTransfer(connector);
                        transferred++;
                    }
                }
            }
            filter.Update(elapsedSeconds);
        }

        foreach (var filter in _components.OfType<NucleusFilterComponent>())
        {
            var outputs = _connectors.Where(c => c.From == filter.Position).ToList();
            if (outputs.Count > 0)
                transferred += RouteMatterOutput(outputs[0], filter.TryTakeSuccess, byPosition);
            if (outputs.Count > 1)
                transferred += RouteMatterOutput(outputs[1], filter.TryTakeFail, byPosition);
        }

        // Atom Accelerator: enqueue, process, route.
        foreach (var accelerator in _components.OfType<AtomAcceleratorComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.To == accelerator.Position))
            {
                if (!byPosition.TryGetValue(connector.From, out var source) || source is not AtomProducer producer)
                    continue;

                // Backpressure: only accept new input when the accelerator is idle (not processing).
                if (accelerator.IsIdle)
                {
                    var matter = producer.TakeOutput();
                    if (matter is not null)
                    {
                        accelerator.EnqueueInput(matter);
                        RecordTransfer(connector);
                        transferred++;
                    }
                }
            }
            accelerator.Update(elapsedSeconds);
        }

        foreach (var accelerator in _components.OfType<AtomAcceleratorComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.From == accelerator.Position))
                transferred += RouteMatterOutput(connector, accelerator.TryTakeOutput, byPosition);
        }

        // Atom Collider: enqueue, process, route.
        foreach (var collider in _components.OfType<AtomColliderComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.To == collider.Position))
            {
                if (!byPosition.TryGetValue(connector.From, out var source) || source is not AtomProducer producer)
                    continue;

                // Backpressure: only accept new input when the collider is idle (not processing).
                if (collider.IsIdle)
                {
                    var matter = producer.TakeOutput();
                    if (matter is not null)
                    {
                        collider.EnqueueInput(matter);
                        RecordTransfer(connector);
                        transferred++;
                    }
                }
            }
            collider.Update(elapsedSeconds);
        }

        foreach (var collider in _components.OfType<AtomColliderComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.From == collider.Position))
                transferred += RouteMatterOutput(connector, collider.TryTakeOutput, byPosition);
        }

        // Rotator: enqueue, process, route.
        foreach (var rotator in _components.OfType<RotatorComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.To == rotator.Position))
            {
                if (!byPosition.TryGetValue(connector.From, out var source) || source is not AtomProducer producer)
                    continue;

                if (rotator.IsIdle)
                {
                    var matter = producer.TakeOutput();
                    if (matter is not null)
                    {
                        rotator.EnqueueInput(matter);
                        RecordTransfer(connector);
                        transferred++;
                    }
                }
            }
            rotator.Update(elapsedSeconds);
        }

        foreach (var rotator in _components.OfType<RotatorComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.From == rotator.Position))
                transferred += RouteMatterOutput(connector, rotator.TryTakeOutput, byPosition);
        }

        // Mirror: enqueue, process, route.
        foreach (var mirror in _components.OfType<MirrorComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.To == mirror.Position))
            {
                if (!byPosition.TryGetValue(connector.From, out var source) || source is not AtomProducer producer)
                    continue;

                if (mirror.IsIdle)
                {
                    var matter = producer.TakeOutput();
                    if (matter is not null)
                    {
                        mirror.EnqueueInput(matter);
                        RecordTransfer(connector);
                        transferred++;
                    }
                }
            }
            mirror.Update(elapsedSeconds);
        }

        foreach (var mirror in _components.OfType<MirrorComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.From == mirror.Position))
                transferred += RouteMatterOutput(connector, mirror.TryTakeOutput, byPosition);
        }

        // Reverser: enqueue, process, route.
        foreach (var reverser in _components.OfType<ReverserComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.To == reverser.Position))
            {
                if (!byPosition.TryGetValue(connector.From, out var source) || source is not AtomProducer producer)
                    continue;

                if (reverser.IsIdle)
                {
                    var matter = producer.TakeOutput();
                    if (matter is not null)
                    {
                        reverser.EnqueueInput(matter);
                        RecordTransfer(connector);
                        transferred++;
                    }
                }
            }
            reverser.Update(elapsedSeconds);
        }

        foreach (var reverser in _components.OfType<ReverserComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.From == reverser.Position))
                transferred += RouteMatterOutput(connector, reverser.TryTakeOutput, byPosition);
        }

        // Electron Enhancer: enqueue, process, route.
        foreach (var enhancer in _components.OfType<EnhancerComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.To == enhancer.Position))
            {
                if (!byPosition.TryGetValue(connector.From, out var source) || source is not AtomProducer producer)
                    continue;

                if (enhancer.IsIdle)
                {
                    var matter = producer.TakeOutput();
                    if (matter is not null)
                    {
                        enhancer.EnqueueInput(matter);
                        RecordTransfer(connector);
                        transferred++;
                    }
                }
            }
            enhancer.Update(elapsedSeconds);
        }

        foreach (var enhancer in _components.OfType<EnhancerComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.From == enhancer.Position))
                transferred += RouteMatterOutput(connector, enhancer.TryTakeOutput, byPosition);
        }

        // Atomic Fuser: enqueue, fuse, route.
        foreach (var fuser in _components.OfType<AtomicFuser>())
        {
            foreach (var connector in _connectors.Where(c => c.To == fuser.Position))
            {
                if (!byPosition.TryGetValue(connector.From, out var source) || source is not AtomProducer producer)
                    continue;

                if (fuser.IsIdle)
                {
                    var matter = producer.TakeOutput();
                    if (matter is not null)
                    {
                        fuser.EnqueueInput(matter);
                        RecordTransfer(connector);
                        transferred++;
                    }
                }
            }
            fuser.Update(elapsedSeconds);
        }

        foreach (var fuser in _components.OfType<AtomicFuser>())
        {
            var outputs = _connectors.Where(c => c.From == fuser.Position).ToList();
            if (outputs.Count > 0 && byPosition.TryGetValue(outputs[0].To, out var target))
            {
                transferred += RouteCompoundOutput(target, fuser.TryTakeOutput, outputs[0]);
            }
        }

        // Compound Fuser: enqueue, fuse, route.
        foreach (var fuser in _components.OfType<CompoundFuser>())
        {
            foreach (var connector in _connectors.Where(c => c.To == fuser.Position))
            {
                if (!byPosition.TryGetValue(connector.From, out var source) || source is not AtomProducer producer)
                    continue;

                if (fuser.IsIdle)
                {
                    var matter = producer.TakeOutput();
                    if (matter is not null)
                    {
                        fuser.EnqueueInput(matter);
                        RecordTransfer(connector);
                        transferred++;
                    }
                }
            }
            fuser.Update(elapsedSeconds);
        }

        foreach (var fuser in _components.OfType<CompoundFuser>())
        {
            var outputs = _connectors.Where(c => c.From == fuser.Position).ToList();
            if (outputs.Count > 0 && byPosition.TryGetValue(outputs[0].To, out var target))
            {
                transferred += RouteCompoundOutput(target, fuser.TryTakeOutput, outputs[0]);
            }
        }

        // Compound Filters: enqueue from compound sources, process, then route success/fail.
        foreach (var filter in _components.OfType<CompoundFilterComponent>())
        {
            foreach (var connector in _connectors.Where(c => c.To == filter.Position))
            {
                // Backpressure: accept one compound at a time.
                if (filter.PendingCount > 0) break;
                if (!byPosition.TryGetValue(connector.From, out var source)) continue;

                var matter = TakeSingleCompound(source);
                if (matter is null) continue;

                filter.EnqueueInput(matter);
                RecordTransfer(connector);
                transferred++;
            }
            filter.Update(elapsedSeconds);
        }

        foreach (var filter in _components.OfType<CompoundFilterComponent>())
        {
            var outputs = _connectors.Where(c => c.From == filter.Position).ToList();
            if (outputs.Count > 0 && byPosition.TryGetValue(outputs[0].To, out var successTarget))
            {
                transferred += RouteCompoundOutput(successTarget, filter.TryTakeSuccess, outputs[0]);
            }
            if (outputs.Count > 1 && byPosition.TryGetValue(outputs[1].To, out var failTarget))
            {
                transferred += RouteCompoundOutput(failTarget, filter.TryTakeFail, outputs[1]);
            }
        }

        // Link Enhancer: enqueue from compound sources, process, then route the result.
        foreach (var enhancer in _components.OfType<LinkEnhancer>())
        {
            foreach (var connector in _connectors.Where(c => c.To == enhancer.Position))
            {
                // Backpressure: accept one compound at a time.
                if (enhancer.PendingCount > 0) break;
                if (!byPosition.TryGetValue(connector.From, out var source)) continue;

                var matter = TakeSingleCompound(source);
                if (matter is null) continue;

                enhancer.EnqueueInput(matter);
                RecordTransfer(connector);
                transferred++;
            }
            enhancer.Update(elapsedSeconds);
        }

        foreach (var enhancer in _components.OfType<LinkEnhancer>())
        {
            foreach (var connector in _connectors.Where(c => c.From == enhancer.Position))
            {
                if (byPosition.TryGetValue(connector.To, out var target))
                    transferred += RouteCompoundOutput(target, enhancer.TryTakeOutput, connector);
            }
        }

        // Compound Enricher: enqueue from compound sources, process, then route the result.
        foreach (var enricher in _components.OfType<CompoundEnricher>())
        {
            foreach (var connector in _connectors.Where(c => c.To == enricher.Position))
            {
                // Backpressure: accept one compound at a time.
                if (enricher.PendingCount > 0) break;
                if (!byPosition.TryGetValue(connector.From, out var source)) continue;

                var matter = TakeSingleCompound(source);
                if (matter is null) continue;

                enricher.EnqueueInput(matter);
                RecordTransfer(connector);
                transferred++;
            }
            enricher.Update(elapsedSeconds);
        }

        foreach (var enricher in _components.OfType<CompoundEnricher>())
        {
            foreach (var connector in _connectors.Where(c => c.From == enricher.Position))
            {
                if (byPosition.TryGetValue(connector.To, out var target))
                    transferred += RouteCompoundOutput(target, enricher.TryTakeOutput, connector);
            }
        }

        // Splitter: distribute queued matter between its two outputs in connector order.
        foreach (var splitter in _components.OfType<SplitterComponent>())
        {
            splitter.Update(elapsedSeconds);
            var outputs = _connectors.Where(c => c.From == splitter.Position).ToList();
            if (outputs.Count > 0)
                transferred += RouteMatterOutput(outputs[0], splitter.TryTakeFirstOutput, byPosition);
            if (outputs.Count > 1)
                transferred += RouteMatterOutput(outputs[1], splitter.TryTakeSecondOutput, byPosition);
        }

        // Compound Enhancer: pull atoms from producers, process atoms with compounds, then route the result.
        foreach (var enhancer in _components.OfType<CompoundEnhancer>())
        {
            foreach (var connector in _connectors.Where(c => c.To == enhancer.Position))
            {
                if (!enhancer.HasInputRoom) break;
                if (!byPosition.TryGetValue(connector.From, out var source)) continue;
                if (source is not AtomProducer producer) continue;

                var matter = producer.TakeOutput();
                if (matter is null) continue;

                enhancer.EnqueueInput(matter);
                RecordTransfer(connector);
                transferred++;
            }
            enhancer.Update(elapsedSeconds);
        }

        foreach (var enhancer in _components.OfType<CompoundEnhancer>())
        {
            foreach (var connector in _connectors.Where(c => c.From == enhancer.Position))
            {
                if (byPosition.TryGetValue(connector.To, out var target))
                    transferred += RouteCompoundOutput(target, enhancer.TryTakeOutput, connector);
            }
        }

        // Pattern Match: route queued results. Output connectors are ordered fail, success, win.
        foreach (var pattern in _components.OfType<PatternMatch>())
        {
            var outputs = _connectors.Where(c => c.From == pattern.Position).ToList();
            if (outputs.Count > 0 && byPosition.TryGetValue(outputs[0].To, out var failTarget))
            {
                transferred += RouteCompoundOutput(failTarget, pattern.TryTakeFail, outputs[0]);
            }
            if (outputs.Count > 1 && byPosition.TryGetValue(outputs[1].To, out var successTarget))
            {
                transferred += RouteCompoundOutput(successTarget, pattern.TryTakeSuccess, outputs[1]);
            }
            if (outputs.Count > 2 && byPosition.TryGetValue(outputs[2].To, out var winTarget))
            {
                transferred += RouteCompoundOutput(winTarget, pattern.TryTakeWin, outputs[2]);
            }
        }

        return transferred + Transfer(byPosition);
    }

    /// <summary>
    /// Gets the highest atom charge unlocked by emitters connected to a producer.
    /// </summary>
    public static int GetMaximumElectronsPerAtom(IReadOnlyDictionary<(int X, int Y), Component> byPosition,
        IEnumerable<Connector> connectors, AtomProducer producer)
    {
        var maximum = 0;
        foreach (var connector in connectors.Where(c => c.To == producer.Position))
        {
            if (byPosition.TryGetValue(connector.From, out var source) && source is ElectronEmitter emitter)
                maximum = Math.Max(maximum, (int)Math.Round(emitter.ProductionRate));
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

            if (source is CoreStabilizer stabilizer && target is AtomProducer nucleusTarget)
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

    /// <summary>
    /// Moves stored matter from container output ports into connected targets.
    /// Containers fill other containers; processing components receive at most
    /// one item per substep when they can accept it.
    /// </summary>
    private int TransferContainerOutputs(IReadOnlyDictionary<(int X, int Y), Component> byPosition)
    {
        var transferred = 0;
        foreach (var container in _components.OfType<MatterContainer>())
        {
            foreach (var connector in _connectors.Where(c => c.From == container.Position))
            {
                if (!byPosition.TryGetValue(connector.To, out var target)) continue;

                if (target is MatterContainer targetContainer)
                {
                    while (!targetContainer.IsFull && container.TryTake(out var matter) && matter is not null)
                    {
                        if (!targetContainer.TryAdd(matter)) break;
                        RecordTransfer(connector);
                        transferred++;
                    }
                }
                else if (CanAcceptMatter(target)
                    && container.TryTake(out var item) && item is not null)
                {
                    if (!DeliverMatter(target, item))
                    {
                        container.TryAdd(item);
                        break;
                    }

                    RecordTransfer(connector);
                    transferred++;
                }
            }
        }

        return transferred;
    }

    private delegate bool TryTakeMatter(out Compound? matter);

    /// <summary>
    /// Moves buffered compound matter from a source into a target while the target
    /// can accept it.
    /// </summary>
    private int RouteCompoundOutput(Component target, TryTakeMatter take, Connector connector)
    {
        var routed = 0;
        while (CanAcceptCompound(target) && take(out var matter) && matter is not null)
        {
            if (!DeliverCompound(target, matter)) break;
            RecordTransfer(connector);
            routed++;
        }
        return routed;
    }

    /// <summary>
    /// Moves buffered atom or compound matter from a processor output into any
    /// connected processing component (or container) that can accept it.
    /// </summary>
    private int RouteMatterOutput(Connector connector, TryTakeMatter take,
        IReadOnlyDictionary<(int X, int Y), Component> byPosition)
    {
        if (!byPosition.TryGetValue(connector.To, out var target)) return 0;

        var routed = 0;
        while (CanAcceptMatter(target) && take(out var matter) && matter is not null)
        {
            if (!DeliverMatter(target, matter)) break;
            RecordTransfer(connector);
            routed++;
        }
        return routed;
    }

    private static bool CanAcceptCompound(Component target) => target switch
    {
        MatterContainer container => !container.IsFull,
        CompoundFuser fuser => fuser.IsIdle,
        CompoundFilterComponent filter => filter.PendingCount == 0,
        LinkEnhancer enhancer => enhancer.IsIdle,
        CompoundEnricher enricher => enricher.IsIdle,
        CompoundEnhancer enhancer => enhancer.HasInputRoom,
        PatternMatch => true,
        _ => false
    };

    private bool DeliverCompound(Component target, Compound matter)
    {
        switch (target)
        {
            case MatterContainer container:
                return container.TryAdd(matter);
            case CompoundFuser fuser:
                fuser.EnqueueInput(matter);
                return true;
            case CompoundFilterComponent filter:
                filter.EnqueueInput(matter);
                return true;
            case LinkEnhancer enhancer:
                enhancer.EnqueueInput(matter);
                return true;
            case CompoundEnricher enricher:
                enricher.EnqueueInput(matter);
                return true;
            case CompoundEnhancer enhancer:
                enhancer.EnqueueInput(matter);
                return true;
            case PatternMatch pattern:
                pattern.Accept(matter, _winCompound);
                return true;
            default:
                return false;
        }
    }

    private static Compound? TakeSingleCompound(Component source)
    {
        Compound? matter = null;
        switch (source)
        {
            case CompoundFuser fuser:
                fuser.TryTakeOutput(out matter);
                break;
            case AtomicFuser fuser:
                fuser.TryTakeOutput(out matter);
                break;
            case LinkEnhancer enhancer:
                enhancer.TryTakeOutput(out matter);
                break;
            case CompoundEnricher enricher:
                enricher.TryTakeOutput(out matter);
                break;
            case CompoundEnhancer enhancer:
                enhancer.TryTakeOutput(out matter);
                break;
        }
        return matter;
    }

    private bool CanAcceptMatter(Component target) => target switch
    {
        MatterContainer container => !container.IsFull,
        ElectronFilterComponent filter => filter.PendingCount == 0,
        NucleusFilterComponent filter => filter.PendingCount == 0,
        CompoundFilterComponent filter => filter.PendingCount == 0,
        LinkEnhancer enhancer => enhancer.IsIdle,
        CompoundEnricher enricher => enricher.IsIdle,
        CompoundEnhancer enhancer => enhancer.HasInputRoom,
        PatternMatch => true,
        AtomAcceleratorComponent accelerator => accelerator.IsIdle,
        AtomColliderComponent collider => collider.IsIdle,
        EnhancerComponent enhancer => enhancer.IsIdle,
        AtomicFuser fuser => fuser.IsIdle,
        CompoundFuser compoundFuser => compoundFuser.IsIdle,
        RotatorComponent rotator => rotator.IsIdle,
        MirrorComponent mirror => mirror.IsIdle,
        ReverserComponent reverser => reverser.IsIdle,
        SplitterComponent splitter => splitter.HasInputRoom,
        _ => false
    };

    private bool DeliverMatter(Component target, Compound matter)
    {
        switch (target)
        {
            case MatterContainer container:
                return container.TryAdd(matter);
            case ElectronFilterComponent filter:
                filter.EnqueueInput(matter);
                return true;
            case NucleusFilterComponent filter:
                filter.EnqueueInput(matter);
                return true;
            case CompoundFilterComponent filter:
                filter.EnqueueInput(matter);
                return true;
            case LinkEnhancer enhancer:
                enhancer.EnqueueInput(matter);
                return true;
            case CompoundEnricher enricher:
                enricher.EnqueueInput(matter);
                return true;
            case CompoundEnhancer enhancer:
                enhancer.EnqueueInput(matter);
                return true;
            case PatternMatch pattern:
                pattern.Accept(matter, _winCompound);
                return true;
            case AtomAcceleratorComponent accelerator:
                accelerator.EnqueueInput(matter);
                return true;
            case AtomColliderComponent collider:
                collider.EnqueueInput(matter);
                return true;
            case EnhancerComponent enhancer:
                enhancer.EnqueueInput(matter);
                return true;
            case AtomicFuser fuser:
                fuser.EnqueueInput(matter);
                return true;
            case CompoundFuser compoundFuser:
                compoundFuser.EnqueueInput(matter);
                return true;
            case RotatorComponent rotator:
                rotator.EnqueueInput(matter);
                return true;
            case MirrorComponent mirror:
                mirror.EnqueueInput(matter);
                return true;
            case ReverserComponent reverser:
                reverser.EnqueueInput(matter);
                return true;
            case SplitterComponent splitter:
                splitter.EnqueueInput(matter);
                return true;
            default:
                return false;
        }
    }

    private void RecordTransfer(Connector connector)
    {
        _transferredByConnector[connector] = _transferredByConnector.GetValueOrDefault(connector) + 1;
    }
}

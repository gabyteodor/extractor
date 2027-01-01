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
    private readonly PowerUpState? _powerUps;
    private readonly Codex? _codex;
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
    /// Whether any container transitioned from not full to full during the last tick.
    /// </summary>
    public bool ContainerFilledThisTick { get; private set; }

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
        Compound? winCompound = null, PowerUpState? powerUps = null, Codex? codex = null)
    {
        _components = components?.ToArray() ?? throw new ArgumentNullException(nameof(components));
        _connectors = connectors?.ToArray() ?? throw new ArgumentNullException(nameof(connectors));
        _winCompound = winCompound;
        _powerUps = powerUps;
        _codex = codex;
    }

    /// <summary>
    /// Runs one game tick in deterministic substeps, independent of the caller's elapsed interval.
    /// </summary>
    public bool Tick(double elapsedSeconds)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0 || elapsedSeconds > 600)
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
        var byPosition = _components.ToDictionary(component => component.Position);
        var nucleusTransfers = _connectors.Where(connector =>
            byPosition.TryGetValue(connector.From, out var source) && source is CoreStabilizer
            && byPosition.TryGetValue(connector.To, out var target) && target is AtomProducer).ToArray();
        var atomTransfers = _connectors.Where(connector =>
            byPosition.TryGetValue(connector.From, out var source) && source is AtomProducer
            && byPosition.TryGetValue(connector.To, out var target) && target is MatterContainer).ToArray();
        ComponentsProcessed = _components.Count(component =>
            component is ElectronEmitter or CoreStabilizer or AtomProducer or ElectronFilterComponent or NucleusFilterComponent or CompoundFilterComponent or PatternMatch or AtomAcceleratorComponent or AtomColliderComponent or EnhancerComponent or LinkEnhancer or CompoundEnricher or CompoundEnhancer or AtomicFuser or CompoundFuser or RotatorComponent or MirrorComponent or ReverserComponent or SplitterComponent or CompoundSplitter);
        AtomsProduced = 0;
        ContainerFilledThisTick = false;
        _transferredByConnector.Clear();

        var containers = _components.OfType<MatterContainer>().ToArray();
        var remaining = elapsedSeconds;
        var transferred = 0;
        while (remaining > 1e-9)
        {
            var step = Math.Min(0.1, remaining);
            var fullBefore = containers.Where(container => container.IsFull).ToHashSet();
            var effects = _powerUps?.CaptureEffects() ?? PowerUpEffects.Empty;
            transferred += TickStep(byPosition, step, nucleusTransfers, atomTransfers, effects);
            if (!ContainerFilledThisTick
                && containers.Any(container => container.IsFull && !fullBefore.Contains(container)))
            {
                ContainerFilledThisTick = true;
            }
            _powerUps?.AdvanceTimers(step);
            remaining -= step;
        }

        return ComponentsProcessed > 0 || transferred > 0 || AtomsProduced > 0;
    }

    private int TickStep(IReadOnlyDictionary<(int X, int Y), Component> byPosition, double elapsedSeconds,
        Connector[] nucleusTransfers, Connector[] atomTransfers, PowerUpEffects effects)
    {
        foreach (var stabilizer in _components.OfType<CoreStabilizer>())
        {
            var outputs = _connectors.Where(c => c.From == stabilizer.Position).Select(c => c.FromSide);
            stabilizer.Produce(elapsedSeconds, outputs);
        }

        var transferred = TransferNuclei(byPosition, nucleusTransfers);
        transferred += TransferContainerOutputs(byPosition);
        foreach (var producer in _components.OfType<AtomProducer>())
        {
            // Backpressure applies only when every connected atom consumer is blocked.
            // A full container must not starve another processor that can accept output.
            var outputConnectors = _connectors.Where(c => c.From == producer.Position).ToList();
            var hasAvailableOutput = outputConnectors.Any(connector =>
                byPosition.TryGetValue(connector.To, out var target)
                && ConnectionRules.AcceptsAtom(target.TypeId)
                && CanAcceptAtom(target));

            if (outputConnectors.Count > 0 && !hasAvailableOutput)
            {
                producer.State = ComponentState.WaitingOutput;
                continue;
            }

            producer.SetMaximumElectronsPerAtom(GetMaximumElectronsPerAtom(byPosition, _connectors, producer));
            AtomsProduced += producer.Produce(elapsedSeconds, effects);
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
            filter.Update(elapsedSeconds, effects.OverclockActive);
        }

        // Route processed filter atoms to their connected success/fail targets.
        foreach (var filter in _components.OfType<ElectronFilterComponent>())
        {
            var outputs = OutputSlots(filter);
            if (outputs.Length > 0 && outputs[0] is { } success)
                transferred += RouteMatterOutput(success, filter.TryTakeSuccess, byPosition);
            if (outputs.Length > 1 && outputs[1] is { } fail)
                transferred += RouteMatterOutput(fail, filter.TryTakeFail, byPosition);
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
            filter.Update(elapsedSeconds, effects.OverclockActive);
        }

        foreach (var filter in _components.OfType<NucleusFilterComponent>())
        {
            var outputs = OutputSlots(filter);
            if (outputs.Length > 0 && outputs[0] is { } success)
                transferred += RouteMatterOutput(success, filter.TryTakeSuccess, byPosition);
            if (outputs.Length > 1 && outputs[1] is { } fail)
                transferred += RouteMatterOutput(fail, filter.TryTakeFail, byPosition);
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
                transferred += RouteCompoundOutput(target, fuser.TryTakeOutput, outputs[0], byPosition);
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
                transferred += RouteCompoundOutput(target, fuser.TryTakeOutput, outputs[0], byPosition);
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
            filter.Update(elapsedSeconds, effects.OverclockActive);
        }

        foreach (var filter in _components.OfType<CompoundFilterComponent>())
        {
            var outputs = OutputSlots(filter);
            if (outputs.Length > 0 && outputs[0] is { } success &&
                byPosition.TryGetValue(success.To, out var successTarget))
            {
                transferred += RouteCompoundOutput(successTarget, filter.TryTakeSuccess, success, byPosition);
            }
            if (outputs.Length > 1 && outputs[1] is { } fail &&
                byPosition.TryGetValue(fail.To, out var failTarget))
            {
                transferred += RouteCompoundOutput(failTarget, filter.TryTakeFail, fail, byPosition);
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
            enhancer.Update(elapsedSeconds, effects);
        }

        foreach (var enhancer in _components.OfType<LinkEnhancer>())
        {
            foreach (var connector in _connectors.Where(c => c.From == enhancer.Position))
            {
                if (byPosition.TryGetValue(connector.To, out var target))
                    transferred += RouteCompoundOutput(target, enhancer.TryTakeOutput, connector, byPosition);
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
            enricher.Update(elapsedSeconds, effects);
        }

        foreach (var enricher in _components.OfType<CompoundEnricher>())
        {
            foreach (var connector in _connectors.Where(c => c.From == enricher.Position))
            {
                if (byPosition.TryGetValue(connector.To, out var target))
                    transferred += RouteCompoundOutput(target, enricher.TryTakeOutput, connector, byPosition);
            }
        }

        // Splitter: pull from atom producers, distribute queued matter between its two fixed output roles.
        foreach (var splitter in _components.OfType<SplitterComponent>())
        {
            var outputs = OutputSlots(splitter);
            var canDeliver = GetSplitterDeliveryCheck(splitter, outputs, byPosition);

            foreach (var connector in _connectors.Where(c => c.To == splitter.Position))
            {
                if (!splitter.HasInputRoom) break;
                if (!byPosition.TryGetValue(connector.From, out var source) || source is not AtomProducer producer)
                    continue;

                var matter = producer.TakeOutput();
                if (matter is null) continue;

                splitter.EnqueueInput(matter, canDeliver);
                RecordTransfer(connector);
                transferred++;
            }
            splitter.Update(elapsedSeconds, canDeliver);
            transferred += RouteSplitterOutput(splitter, 0, outputs, canDeliver, byPosition);
            transferred += RouteSplitterOutput(splitter, 1, outputs, canDeliver, byPosition);
            splitter.Update(0, canDeliver);
        }

        // Compound Enhancer: pull atoms from producers, process atoms with compounds, then route the result.
        foreach (var enhancer in _components.OfType<CompoundEnhancer>())
        {
            foreach (var connector in _connectors.Where(c => c.To == enhancer.Position))
            {
                if (!enhancer.HasAtomRoom) break;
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
                    transferred += RouteCompoundOutput(target, enhancer.TryTakeOutput, connector, byPosition);
            }
        }

        // Pattern Match: scan queued compounds, then route results. Output roles are fixed fail, success, win.
        foreach (var pattern in _components.OfType<PatternMatch>())
        {
            pattern.Update(elapsedSeconds, _winCompound, effects.PatternInsightActive, _codex);
        }

        foreach (var pattern in _components.OfType<PatternMatch>())
        {
            var outputs = OutputSlots(pattern);
            if (outputs.Length > 0 && outputs[0] is { } fail &&
                byPosition.TryGetValue(fail.To, out var failTarget))
            {
                transferred += RouteCompoundOutput(failTarget, pattern.TryTakeFail, fail, byPosition);
            }
            if (outputs.Length > 1 && outputs[1] is { } success &&
                byPosition.TryGetValue(success.To, out var successTarget))
            {
                transferred += RouteCompoundOutput(successTarget, pattern.TryTakeSuccess, success, byPosition);
            }
            if (outputs.Length > 2 && outputs[2] is { } win &&
                byPosition.TryGetValue(win.To, out var winTarget))
            {
                transferred += RouteCompoundOutput(winTarget, pattern.TryTakeWin, win, byPosition);
            }
        }

        // Compound Splitter: split queued compounds and route fixed piece roles.
        foreach (var splitter in _components.OfType<CompoundSplitter>())
        {
            splitter.Update(elapsedSeconds);
            var outputs = OutputSlots(splitter);
            for (var role = 0; role < outputs.Length && role < 2; role++)
            {
                if (outputs[role] is { } connector)
                    transferred += RouteSplitterRoleOutput(splitter, role, connector, byPosition);
            }
            splitter.Update(0);
        }

        return transferred + TransferAtoms(byPosition, atomTransfers);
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

    private int TransferNuclei(IReadOnlyDictionary<(int X, int Y), Component> byPosition,
        IEnumerable<Connector> connectors)
    {
        var transferred = 0;
        foreach (var connector in connectors)
        {
            if (byPosition[connector.From] is not CoreStabilizer stabilizer
                || byPosition[connector.To] is not AtomProducer producer) continue;

            while (producer.CanAcceptNucleus && stabilizer.TryTakeNucleus(connector.FromSide, out var nucleus))
            {
                producer.TryAddNucleus(nucleus);
                RecordTransfer(connector);
                transferred++;
            }
        }

        return transferred;
    }

    private int TransferAtoms(IReadOnlyDictionary<(int X, int Y), Component> byPosition,
        IEnumerable<Connector> connectors)
    {
        var transferred = 0;
        foreach (var connector in connectors)
        {
            if (byPosition[connector.From] is not AtomProducer producer
                || byPosition[connector.To] is not MatterContainer container) continue;

            while (!container.IsFull && producer.TakeOutput() is { } matter)
            {
                container.TryAdd(matter);
                RecordTransfer(connector);
                transferred++;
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
                    while (!targetContainer.IsFull && container.TryTakeForTransfer(out var matter) && matter is not null)
                    {
                        if (!targetContainer.TryAdd(matter))
                        {
                            container.TryAddFront(matter);
                            break;
                        }
                        container.EvaluateAlarms();
                        RecordTransfer(connector);
                        transferred++;
                    }
                }
                else if (container.TryPeek(out var item) && item is not null
                    && ConnectionRules.AcceptsMatter(target.TypeId, item)
                    && CanAcceptMatter(target, item))
                {
                    if (!container.TryTakeForTransfer(out var taken) || taken is null) break;
                    if (!DeliverMatter(target, taken, byPosition))
                    {
                        container.TryAddFront(taken);
                        break;
                    }

                    container.EvaluateAlarms();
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
    private int RouteCompoundOutput(Component target, TryTakeMatter take, Connector connector,
        IReadOnlyDictionary<(int X, int Y), Component> byPosition)
    {
        if (!ConnectionRules.AcceptsCompound(target.TypeId)) return 0;

        var routed = 0;
        while (CanAcceptCompound(target) && take(out var matter) && matter is not null)
        {
            if (!DeliverCompound(target, matter, byPosition)) break;
            RecordTransfer(connector);
            routed++;
        }
        return routed;
    }

    /// <summary>
    /// Moves buffered atom matter from a processor output into any connected
    /// processing component (or container) that can accept it.
    /// </summary>
    private int RouteMatterOutput(Connector connector, TryTakeMatter take,
        IReadOnlyDictionary<(int X, int Y), Component> byPosition)
    {
        if (!byPosition.TryGetValue(connector.To, out var target)) return 0;
        if (!ConnectionRules.AcceptsAtom(target.TypeId)) return 0;

        var routed = 0;
        while (CanAcceptAtom(target) && take(out var matter) && matter is not null)
        {
            if (!DeliverMatter(target, matter, byPosition)) break;
            RecordTransfer(connector);
            routed++;
        }
        return routed;
    }

    /// <summary>
    /// Moves matter from one Splitter output role into its target while the target
    /// accepts the item and the output's payload type.
    /// </summary>
    private int RouteSplitterOutput(SplitterComponent splitter, int outputIndex,
        Connector?[] outputs, Func<int, Compound, bool> canDeliver,
        IReadOnlyDictionary<(int X, int Y), Component> byPosition)
    {
        if (outputIndex < 0 || outputIndex >= outputs.Length || outputs[outputIndex] is not { } connector)
            return 0;
        if (!byPosition.TryGetValue(connector.To, out var target)) return 0;

        var routed = 0;
        while (splitter.TryPeekOutput(outputIndex, out var item) && item is not null
            && ConnectionRules.AcceptsMatter(target.TypeId, item)
            && CanAcceptMatter(target, item))
        {
            if (!splitter.TryTakeOutputForDelivery(outputIndex, out var taken) || taken is null)
                break;
            if (!DeliverMatter(target, taken, byPosition))
            {
                splitter.EnqueueInput(taken, canDeliver);
                break;
            }
            RecordTransfer(connector);
            routed++;
        }
        return routed;
    }

    private int RouteSplitterRoleOutput(CompoundSplitter splitter, int outputIndex, Connector connector,
        IReadOnlyDictionary<(int X, int Y), Component> byPosition)
    {
        if (!byPosition.TryGetValue(connector.To, out var target)) return 0;

        var routed = 0;
        while (splitter.TryPeekOutput(outputIndex, out var item) && item is not null
            && ConnectionRules.AcceptsMatter(target.TypeId, item)
            && CanAcceptMatter(target, item))
        {
            if (!splitter.TryTakeOutput(outputIndex, out var taken) || taken is null)
                break;
            if (!DeliverMatter(target, taken, byPosition))
            {
                splitter.RequeueOutput(outputIndex, taken);
                break;
            }
            RecordTransfer(connector);
            routed++;
        }
        return routed;
    }

    private Func<int, Compound, bool> GetSplitterDeliveryCheck(SplitterComponent splitter,
        Connector?[] outputs, IReadOnlyDictionary<(int X, int Y), Component> byPosition)
    {
        return (outputIndex, matter) =>
        {
            if (outputIndex < 0 || outputIndex >= outputs.Length) return false;
            if (outputs[outputIndex] is not { } connector) return false;
            if (!byPosition.TryGetValue(connector.To, out var target)) return false;
            if (!ConnectionRules.AcceptsMatter(target.TypeId, matter)) return false;

            var pending = splitter.OutputCountAt(outputIndex);
            if (target is MatterContainer container)
                return container.Count + pending < container.Capacity;

            return pending == 0 && CanAcceptMatter(target, matter);
        };
    }

    private void EnqueueSplitter(SplitterComponent splitter, Compound matter,
        IReadOnlyDictionary<(int X, int Y), Component> byPosition)
    {
        var outputs = OutputSlots(splitter);
        splitter.EnqueueInput(matter, GetSplitterDeliveryCheck(splitter, outputs, byPosition));
    }

    private static bool CanAcceptCompound(Component target) => target switch
    {
        MatterContainer container => !container.IsFull,
        CompoundFuser fuser => fuser.IsIdle,
        CompoundFilterComponent filter => filter.PendingCount == 0,
        LinkEnhancer enhancer => enhancer.IsIdle,
        CompoundEnricher enricher => enricher.IsIdle,
        CompoundEnhancer enhancer => enhancer.HasCompoundRoom,
        PatternMatch pattern => pattern.PendingCount == 0,
        SplitterComponent splitter => splitter.HasInputRoom,
        CompoundSplitter splitter => splitter.HasInputRoom,
        _ => false
    };

    private bool DeliverCompound(Component target, Compound matter,
        IReadOnlyDictionary<(int X, int Y), Component> byPosition)
    {
        if (!ConnectionRules.AcceptsMatter(target.TypeId, matter)) return false;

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
                pattern.EnqueueInput(matter);
                return true;
            case SplitterComponent splitter:
                EnqueueSplitter(splitter, matter, byPosition);
                return true;
            case CompoundSplitter splitter:
                splitter.EnqueueInput(matter);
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

    private static bool CanAcceptAtom(Component target) =>
        target is CompoundEnhancer enhancer ? enhancer.HasAtomRoom : CanAcceptMatter(target);

    private static bool CanAcceptMatter(Component target, Compound matter) =>
        target is CompoundEnhancer enhancer
            ? matter.Atoms.Count == 1 ? enhancer.HasAtomRoom : enhancer.HasCompoundRoom
            : CanAcceptMatter(target);

    private static bool CanAcceptMatter(Component target) => target switch
    {
        MatterContainer container => !container.IsFull,
        ElectronFilterComponent filter => filter.PendingCount == 0,
        NucleusFilterComponent filter => filter.PendingCount == 0,
        CompoundFilterComponent filter => filter.PendingCount == 0,
        LinkEnhancer enhancer => enhancer.IsIdle,
        CompoundEnricher enricher => enricher.IsIdle,
        CompoundEnhancer enhancer => enhancer.HasInputRoom,
        PatternMatch pattern => pattern.PendingCount == 0,
        AtomAcceleratorComponent accelerator => accelerator.IsIdle,
        AtomColliderComponent collider => collider.IsIdle,
        EnhancerComponent enhancer => enhancer.IsIdle,
        AtomicFuser fuser => fuser.IsIdle,
        CompoundFuser compoundFuser => compoundFuser.IsIdle,
        RotatorComponent rotator => rotator.IsIdle,
        MirrorComponent mirror => mirror.IsIdle,
        ReverserComponent reverser => reverser.IsIdle,
        SplitterComponent splitter => splitter.HasInputRoom,
        CompoundSplitter splitter => splitter.HasInputRoom,
        _ => false
    };

    private bool DeliverMatter(Component target, Compound matter,
        IReadOnlyDictionary<(int X, int Y), Component> byPosition)
    {
        if (!ConnectionRules.AcceptsMatter(target.TypeId, matter)) return false;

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
                pattern.EnqueueInput(matter);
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
                EnqueueSplitter(splitter, matter, byPosition);
                return true;
            case CompoundSplitter splitter:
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

    private Connector?[] OutputSlots(Component component) =>
        ConnectionRules.GetOutputSlots(component.Position, component.TypeId, _connectors);
}

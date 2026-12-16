// File: GameTick.cs
// Purpose: Server-side game tick loop that processes all components per game tick.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using MediatR;

namespace ElementalSynthesis.Core;

/// <summary>
/// Game tick loop that processes all active components per tick.
/// This is the server-side game loop that drives production, fusion, and filter evaluation.
/// </summary>
public class GameTick
{
    private readonly IEnumerable<Component> _components;
    private readonly IMediator _mediator;

    /// <summary>
    /// Creates a new GameTick.
    /// </summary>
    /// <param name "components">All active components in the game.</param>
    /// <param name "mediator">MediatR instance for dispatching requests.</param>
    public GameTick(IEnumerable<Component> components, IMediator mediator)
    {
        _components = components;
        _mediator = mediator;
    }

    /// <summary>
    /// Runs one game tick, processing all components.
    /// </summary>
    /// <param name "elapsedSeconds">Time elapsed since last tick in seconds.</param>
    /// <returns>True if the tick was processed successfully.</returns>
    public bool Tick(double elapsedSeconds)
    {
        bool anyProcessed = false;

        foreach (var component in _components)
        {
            anyProcessed |= ProcessComponent(component, elapsedSeconds);
        }

        return anyProcessed;
    }

    /// <summary>
    /// Processes a single component during a game tick.
    /// </summary>
    /// <param "component">The component to process.</param>
    /// <param "elapsedSeconds">Time elapsed since last tick.</param>
    /// <returns>true if the component was processed.</returns>
    private bool ProcessComponent(Component component, double elapsedSeconds)
    {
        switch (component)
        {
            case ElectronEmitter ee:
                return ProcessElectronEmitter(ee, elapsedSeconds);

            case CoreStabilizer cs:
                return ProcessCoreStabilizer(cs, elapsedSeconds);

            case AtomProducer ap:
                return ProcessAtomProducer(ap, elapsedSeconds);

            case AtomAccelerator aa:
                return ProcessAtomAccelerator(aa, elapsedSeconds);

            case AtomicFuser fz:
                return ProcessAtomicFuser(fz, elapsedSeconds);

            default:
                // Component has its own Update method or is idle
                component.TransitionTo(ComponentState.Idle);
                return false;
        }
    }

    /// <summary>
    /// Processes an ElectronEmitter tick.
    /// </summary>
    /// <param name="component">The EE component.</param>
    /// <param name="elapsedSeconds">Time elapsed.</param>
    /// <returns>true if processed.</returns>
    private bool ProcessElectronEmitter(ElectronEmitter component, double elapsedSeconds)
    {
        // EE produces electrons per second across 4 output areas
        // Per tick, produce (rate * elapsedSeconds) electrons
        // The electrons are produced as output - the game system handles routing

        component.Update(elapsedSeconds);
        return true;
    }

    /// <summary>
    /// Processes a CoreStabilizer tick.
    /// </summary>
    /// <param "component">The CS component.</param>
    /// <param "elapsedSeconds">Time elapsed.</param>
    /// <returns>true if processed.</returns>
    private bool ProcessCoreStabilizer(CoreStabilizer component, double elapsedSeconds)
    {
        // CS produces element X per second with 2 outputs
        component.Update(elapsedSeconds);
        return true;
    }

    /// <summary>
    /// Processes an AtomProducer tick.
    /// </summary>
    /// <param "component">The AP component.</param>
    /// <param "elapsedSeconds">Time elapsed.</param>
    /// <returns>true if processed.</returns>
    private bool ProcessAtomProducer(AtomProducer component, double elapsedSeconds)
    {
        // AP combines EE and CS inputs, probability-based electron attachment
        return component.Process(elapsedSeconds);
    }

    /// <summary>
    /// Processes an AtomAccelerator tick.
    /// </summary>
    /// <param "component">The AA component.</param>
    /// <param "elapsedSeconds">Time elapsed.</param>
    /// <returns>true if processed.</returns>
    private bool ProcessAtomAccelerator(AtomAccelerator component, double elapsedSeconds)
    {
        // AA is a one-time operation - not continuous production
        // It operates when triggered, not per tick
        component.Update(elapsedSeconds);
        return false;
    }

    /// <summary>
    /// Processes an AtomicFuser tick.
    /// </summary>
    /// <param "component">The FZ component.</param>
    /// <param "elapsedSeconds">Time elapsed.</param>
    /// <returns>true if processed.</returns>
    private bool ProcessAtomicFuser(AtomicFuser component, double elapsedSeconds)
    {
        // FZ is a one-time operation - not continuous production
        // It operates when triggered, not per tick
        component.Update(elapsedSeconds);
        return false;
    }
}
// File: ProductionVisualStateTests.cs
// Purpose: Tests connection activity colors and component visual indicators.
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class ProductionVisualStateTests
{
    [Test]
    public void ConnectionVisualState_NoRecentTransfer_IsDefault()
    {
        var state = new GameStateService(includeStarterNetwork: true);

        Assert.That(state.Connectors.Select(state.GetConnectionVisualState),
            Is.All.EqualTo(ConnectionVisualState.Default));

        // Emitter and stabilizer have no inputs, so they never warn.
        Assert.That(state.HasMissingInputsAndNoOutputs(
            state.Grid.Components.OfType<ElectronEmitter>().Single()), Is.False);
        Assert.That(state.HasMissingInputsAndNoOutputs(
            state.Grid.Components.OfType<CoreStabilizer>().Single()), Is.False);

        // AP has both inputs connected and an output connected, so it does not warn.
        Assert.That(state.HasMissingInputsAndNoOutputs(
            state.Grid.Components.OfType<AtomProducer>().Single()), Is.False);

        // CON has multiple inputs, only one connected, and no output connected.
        Assert.That(state.HasMissingInputsAndNoOutputs(
            state.Grid.Components.OfType<MatterContainer>().Single()), Is.True);
    }

    [Test]
    public void ConnectionVisualState_Transfer_IsWorkingThenReturnsToDefault()
    {
        var state = new GameStateService(includeStarterNetwork: true);

        state.Advance(2);
        var states = state.Connectors.Select(state.GetConnectionVisualState).ToArray();
        Assert.That(states[1], Is.EqualTo(ConnectionVisualState.Working));
        Assert.That(states[2], Is.EqualTo(ConnectionVisualState.Working));

        state.Advance(0.7);
        Assert.That(state.Connectors.Select(state.GetConnectionVisualState),
            Is.All.EqualTo(ConnectionVisualState.Default));
    }

    [Test]
    public void ConnectionVisualState_FullContainer_IsBlockedEvenAfterTransfer()
    {
        var state = new GameStateService();
        var emitter = new ElectronEmitter((-1, 0));
        var producer = new AtomProducer((0, 0));
        var container = new MatterContainer((1, 0), capacity: 1);
        state.Grid.TryPlace(emitter);
        state.Grid.TryPlace(producer);
        state.Grid.TryPlace(container);
        state.AddConnector(new Connector(emitter.Position, PortSide.Right, producer.Position, PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        var connector = new Connector(producer.Position, PortSide.Right, container.Position, PortSide.Left,
            Array.Empty<(int X, int Y)>());
        state.AddConnector(connector);
        producer.TryAddNucleus(1);

        state.Advance(1);

        Assert.That(container.IsFull, Is.True);
        Assert.That(state.GetConnectionVisualState(connector), Is.EqualTo(ConnectionVisualState.Blocked));
        Assert.That(GameStateService.IsComponentBlocked(container), Is.True);
    }

    [Test]
    public void MissingInputsAndNoOutputs_SingleInputSide_NeverWarns()
    {
        var state = new GameStateService();
        // Electron emitter: zero input sides, so no warning even with unused outputs.
        var ee = new ElectronEmitter((0, 0));
        state.Grid.TryPlace(ee);

        Assert.That(state.HasMissingInputsAndNoOutputs(ee), Is.False);
    }

    [Test]
    public void MissingInputsAndNoOutputs_MultipleInputsAndNoOutput_Warns()
    {
        var state = new GameStateService();
        var component = new Component("TEST", 1, (0, 0), 0,
            inputs: (1, 1, 0, 0), outputs: (0, 0, 0, 0));
        state.Grid.TryPlace(component);
        // Only one of two input sides is connected, and no output exists.
        state.AddConnector(new Connector((-1, 0), PortSide.Right, component.Position, PortSide.Left,
            Array.Empty<(int X, int Y)>()));

        Assert.That(state.HasMissingInputsAndNoOutputs(component), Is.True);
    }

    [Test]
    public void MissingInputsAndNoOutputs_OutputConnected_DoesNotWarn()
    {
        var state = new GameStateService();
        var component = new Component("TEST", 1, (0, 0), 0,
            inputs: (1, 1, 0, 0), outputs: (0, 1, 0, 0));
        state.Grid.TryPlace(component);
        state.AddConnector(new Connector((-1, 0), PortSide.Right, component.Position, PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        state.AddConnector(new Connector(component.Position, PortSide.Right, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));

        Assert.That(state.HasMissingInputsAndNoOutputs(component), Is.False);
    }
}

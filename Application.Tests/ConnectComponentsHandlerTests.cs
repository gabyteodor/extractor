// File: ConnectComponentsHandlerTests.cs
// Purpose: Unit tests for the ConnectComponentsHandler.
// Spec: Section 5 / Section 14 - connections dispatched as MediatR commands
// Part of: Elemental Synthesis - Game Specification

using System.Linq;
using NUnit.Framework;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Core;
using System.Threading;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class ConnectComponentsHandlerTests
{
    private static GameStateService StateWithTwoComponents()
    {
        var gameState = new GameStateService();
        // AP at (0,0) with an atom output on its Right side.
        gameState.Grid.TryPlace(new Component("AP", 1, (0, 0), 0, (0, 0, 0, 0), (0, 1, 0, 0), maxConnectors: 3));
        // CON at (2,0) with a matter input on its Left side.
        gameState.Grid.TryPlace(new Component("CON", 1, (2, 0), 0, (0, 0, 0, 1), (0, 0, 0, 0), maxConnectors: 2));
        return gameState;
    }

    [Test]
    public async Task ConnectComponentsHandler_FacingPorts_AddsConnector()
    {
        var gameState = StateWithTwoComponents();
        var handler = new ConnectComponentsHandler(gameState);

        var response = await handler.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Right, 2, 0, PortSide.Left), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.Error, Is.Null);
        Assert.That(gameState.Connectors.Count, Is.EqualTo(1));
        Assert.That(gameState.Connectors[0].Cells, Is.EqualTo(new[] { (1, 0) }));
    }

    [Test]
    public async Task ConnectComponentsHandler_MissingEndpoint_ReturnsFailure()
    {
        var gameState = StateWithTwoComponents();
        var handler = new ConnectComponentsHandler(gameState);

        var response = await handler.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Right, 9, 9, PortSide.Left), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("Both connector endpoints must be placed components"));
        Assert.That(gameState.Connectors, Is.Empty);
    }

    [Test]
    public async Task ConnectComponentsHandler_SameComponent_ReturnsFailure()
    {
        var gameState = StateWithTwoComponents();
        var handler = new ConnectComponentsHandler(gameState);

        var response = await handler.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Right, 0, 0, PortSide.Left), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("Cannot connect a component to itself"));
    }

    [Test]
    public async Task ConnectComponentsHandler_BlockedRoute_ReturnsFailure()
    {
        var gameState = StateWithTwoComponents();
        gameState.Grid.TryPlace(new Component("CS", 1, (1, 0), 0, (0, 0, 0, 1), (0, 0, 0, 0)));
        var handler = new ConnectComponentsHandler(gameState);

        var response = await handler.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Right, 2, 0, PortSide.Left), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("No free route between the selected ports"));
    }

    [Test]
    public async Task ConnectComponentsHandler_ReservedRoute_ReturnsFailure()
    {
        var gameState = StateWithTwoComponents();
        var handler = new ConnectComponentsHandler(gameState);
        await handler.Handle(new ConnectComponentsCommand(0, 0, PortSide.Right, 2, 0, PortSide.Left), CancellationToken.None);

        var response = await handler.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Right, 2, 0, PortSide.Left), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(gameState.Connectors.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task ConnectComponentsHandler_SourceWithoutOutput_ReturnsFailure()
    {
        var gameState = StateWithTwoComponents();
        var handler = new ConnectComponentsHandler(gameState);

        var response = await handler.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Left, 2, 0, PortSide.Left), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("AP Left side is not an output port"));
        Assert.That(gameState.Connectors, Is.Empty);
    }

    [Test]
    public async Task ConnectComponentsHandler_TargetWithoutInput_ReturnsFailure()
    {
        var gameState = StateWithTwoComponents();
        var handler = new ConnectComponentsHandler(gameState);

        var response = await handler.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Right, 2, 0, PortSide.Top), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("CON Top side is not an input port"));
        Assert.That(gameState.Connectors, Is.Empty);
    }

    [Test]
    public async Task ConnectComponentsHandler_ContainerAsThirdAtomProducerInput_ReturnsFailure()
    {
        var gameState = new GameStateService();
        gameState.Grid.TryPlace(new Component("EE", 1, (0, 0), 0, (0, 0, 0, 0), (1, 1, 1, 1), 4));
        gameState.Grid.TryPlace(new Component("CS", 2, (2, -2), 0, (0, 0, 0, 0), (1, 0, 1, 0), 2));
        gameState.Grid.TryPlace(new Component("AP", 3, (2, 0), 0, (1, 1, 1, 1), (1, 1, 1, 1), 3));
        gameState.Grid.TryPlace(new Component("CON", 1, (4, 0), 0, (1, 1, 1, 1), (1, 1, 1, 1), 2));
        var handler = new ConnectComponentsHandler(gameState);

        var electronInput = await handler.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Right, 2, 0, PortSide.Left), CancellationToken.None);
        var coreInput = await handler.Handle(
            new ConnectComponentsCommand(2, -2, PortSide.Bottom, 2, 0, PortSide.Top), CancellationToken.None);
        var invalidInput = await handler.Handle(
            new ConnectComponentsCommand(4, 0, PortSide.Left, 2, 0, PortSide.Right), CancellationToken.None);

        Assert.That(electronInput.Success, Is.True, electronInput.Error);
        Assert.That(coreInput.Success, Is.True, coreInput.Error);
        Assert.That(invalidInput.Success, Is.False);
        Assert.That(invalidInput.Error, Is.EqualTo("AP cannot accept output from CON: incompatible port types"));
        Assert.That(gameState.Connectors.Count, Is.EqualTo(2));
        Assert.That(gameState.Connectors.Count(c => c.To == (2, 0)), Is.EqualTo(2));

        // The third AP connector remains available for its produced atom output.
        var atomOutput = await handler.Handle(
            new ConnectComponentsCommand(2, 0, PortSide.Right, 4, 0, PortSide.Left), CancellationToken.None);

        Assert.That(atomOutput.Success, Is.True, atomOutput.Error);
        Assert.That(gameState.Connectors.Count, Is.EqualTo(3));
        Assert.That(gameState.Connectors.Count(c => c.To == (2, 0)), Is.EqualTo(2));
        Assert.That(gameState.Connectors.Count(c => c.From == (2, 0)), Is.EqualTo(1));
    }

    [Test]
    public async Task ConnectComponentsHandler_SecondAtomOnlyCompoundEnhancerInput_ReturnsFailure()
    {
        var gameState = new GameStateService();
        gameState.Grid.TryPlace(new AtomProducer((0, 0)));
        gameState.Grid.TryPlace(new AtomProducer((0, 2)));
        gameState.Grid.TryPlace(new CompoundEnhancer((2, 0)));
        var handler = new ConnectComponentsHandler(gameState);

        var first = await handler.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Right, 2, 0, PortSide.Left), CancellationToken.None);
        var second = await handler.Handle(
            new ConnectComponentsCommand(0, 2, PortSide.Right, 2, 0, PortSide.Top), CancellationToken.None);

        Assert.That(first.Success, Is.True, first.Error);
        Assert.That(second.Success, Is.False);
        Assert.That(second.Error, Is.EqualTo("CH requires one atom input and one compound input"));
        Assert.That(gameState.Connectors, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task ConnectComponentsHandler_AfterRemovingOutputConnector_ReusesLowestFreeRole()
    {
        var gameState = new GameStateService();
        gameState.Grid.TryPlace(new PatternMatch((0, 0)));
        gameState.Grid.TryPlace(new Component("CON", 1, (2, 0), 0, (0, 0, 0, 1), (0, 0, 0, 0), maxConnectors: 2));
        gameState.Grid.TryPlace(new Component("CON", 1, (0, 2), 0, (1, 0, 0, 0), (0, 0, 0, 0), maxConnectors: 2));
        gameState.Grid.TryPlace(new Component("CON", 1, (0, -2), 0, (0, 0, 1, 0), (0, 0, 0, 0), maxConnectors: 2));
        var connect = new ConnectComponentsHandler(gameState);

        Assert.That((await connect.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Right, 2, 0, PortSide.Left), CancellationToken.None)).Success, Is.True);
        Assert.That((await connect.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Bottom, 0, 2, PortSide.Top), CancellationToken.None)).Success, Is.True);
        Assert.That((await connect.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Top, 0, -2, PortSide.Bottom), CancellationToken.None)).Success, Is.True);
        Assert.That(gameState.Connectors.Select(connector => connector.OutputIndex), Is.EqualTo(new[] { 0, 1, 2 }));

        var remove = new RemoveConnectorHandler(gameState);
        var removed = await remove.Handle(
            new RemoveConnectorCommand(0, 0, PortSide.Right, 2, 0, PortSide.Left), CancellationToken.None);

        Assert.That(removed.Success, Is.True, removed.Error);
        Assert.That(gameState.Connectors.Select(connector => connector.OutputIndex), Is.EqualTo(new[] { 1, 2 }));

        var reconnected = await connect.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Right, 2, 0, PortSide.Left), CancellationToken.None);

        Assert.That(reconnected.Success, Is.True, reconnected.Error);
        Assert.That(gameState.Connectors.Select(connector => connector.OutputIndex), Is.EqualTo(new[] { 1, 2, 0 }));
        Assert.That(gameState.Connectors.Single(connector => connector.FromSide == PortSide.Bottom).OutputIndex, Is.EqualTo(1));
        Assert.That(gameState.Connectors.Single(connector => connector.FromSide == PortSide.Top).OutputIndex, Is.EqualTo(2));
    }
}

// File: ConnectComponentsHandlerTests.cs
// Purpose: Unit tests for the ConnectComponentsHandler.
// Spec: Section 5 / Section 14 - connections dispatched as MediatR commands
// Part of: Elemental Synthesis - Game Specification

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
        // ROT at (0,0) with an output on its Right side
        gameState.Grid.TryPlace(new Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 1, 0, 0)));
        // EE at (2,0) with an input on its Left side
        gameState.Grid.TryPlace(new Component("EE", 1, (2, 0), 0, (0, 0, 0, 1), (0, 0, 0, 0)));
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
}

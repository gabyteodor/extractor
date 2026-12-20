// File: RemoveComponentHandlerTests.cs
// Purpose: Unit tests for the RemoveComponentHandler.
// Spec: Section 14 - user actions dispatched as MediatR commands
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Core;
using System.Threading;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class RemoveComponentHandlerTests
{
    private static GameStateService StateWithConnectedPair()
    {
        var gameState = new GameStateService();
        gameState.Grid.TryPlace(new Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        gameState.Grid.TryPlace(new Component("EE", 1, (2, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        gameState.AddConnector(new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }));
        return gameState;
    }

    [Test]
    public async Task RemoveComponentHandler_PlacedComponent_RemovesItAndItsConnectors()
    {
        var gameState = StateWithConnectedPair();
        var handler = new RemoveComponentHandler(gameState);

        var response = await handler.Handle(new RemoveComponentCommand(0, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.RemovedConnectors, Is.EqualTo(1));
        Assert.That(gameState.Grid.GetAt(0, 0), Is.Null);
        Assert.That(gameState.Connectors, Is.Empty);
        Assert.That(gameState.Grid.GetAt(2, 0), Is.Not.Null);
    }

    [Test]
    public async Task RemoveComponentHandler_LockedComponent_ReturnsFailure()
    {
        var gameState = StateWithConnectedPair();
        gameState.Grid.GetAt(0, 0)!.IsLocked = true;
        var handler = new RemoveComponentHandler(gameState);

        var response = await handler.Handle(new RemoveComponentCommand(0, 0), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Does.Contain("locked"));
        Assert.That(gameState.Grid.GetAt(0, 0), Is.Not.Null);
        Assert.That(gameState.Connectors.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task RemoveComponentHandler_EmptyCell_ReturnsFailure()
    {
        var gameState = StateWithConnectedPair();
        var handler = new RemoveComponentHandler(gameState);

        var response = await handler.Handle(new RemoveComponentCommand(5, 5), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("No component at (5, 5)"));
        Assert.That(gameState.Grid.Count, Is.EqualTo(2));
        Assert.That(gameState.Connectors.Count, Is.EqualTo(1));
    }
}

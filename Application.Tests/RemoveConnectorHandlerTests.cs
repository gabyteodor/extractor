// File: RemoveConnectorHandlerTests.cs
// Purpose: Unit tests for the RemoveConnectorHandler.
// Spec: Section 5 / Section 14 - connections and user actions
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Core;
using System.Threading;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class RemoveConnectorHandlerTests
{
    private static GameStateService StateWithConnector()
    {
        var gameState = new GameStateService();
        gameState.Grid.TryPlace(new Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        gameState.Grid.TryPlace(new Component("EE", 1, (2, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        gameState.AddConnector(new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }));
        return gameState;
    }

    [Test]
    public async Task RemoveConnectorHandler_MatchingPorts_RemovesConnector()
    {
        var gameState = StateWithConnector();
        var handler = new RemoveConnectorHandler(gameState);

        var response = await handler.Handle(
            new RemoveConnectorCommand(0, 0, PortSide.Right, 2, 0, PortSide.Left), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(gameState.Connectors, Is.Empty);
        Assert.That(gameState.Grid.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task RemoveConnectorHandler_UnknownPorts_ReturnsFailure()
    {
        var gameState = StateWithConnector();
        var handler = new RemoveConnectorHandler(gameState);

        var response = await handler.Handle(
            new RemoveConnectorCommand(0, 0, PortSide.Top, 2, 0, PortSide.Left), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("No connector between the selected ports"));
        Assert.That(gameState.Connectors.Count, Is.EqualTo(1));
    }
}

// File: MoveComponentHandlerTests.cs
// Purpose: Unit tests for the MoveComponentHandler and connector re-routing.
// Spec: Section 5 / Section 14 - connections and user actions
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Core;
using System.Threading;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class MoveComponentHandlerTests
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
    public async Task MoveComponentHandler_FreeTarget_MovesAndReroutesConnector()
    {
        var gameState = StateWithConnectedPair();
        var handler = new MoveComponentHandler(gameState);

        var response = await handler.Handle(new MoveComponentCommand(0, 0, 0, 2), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(gameState.Grid.GetAt(0, 0), Is.Null);
        Assert.That(gameState.Grid.GetAt(0, 2)!.TypeId, Is.EqualTo("ROT"));
        Assert.That(gameState.Connectors.Count, Is.EqualTo(1));
        Assert.That(gameState.Connectors[0].From, Is.EqualTo((0, 2)));
        Assert.That(gameState.Connectors[0].To, Is.EqualTo((2, 0)));
    }

    [Test]
    public async Task MoveComponentHandler_OccupiedTarget_FailsAndKeepsState()
    {
        var gameState = StateWithConnectedPair();
        var handler = new MoveComponentHandler(gameState);

        var response = await handler.Handle(new MoveComponentCommand(0, 0, 2, 0), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("Cell (2, 0) is already occupied"));
        Assert.That(gameState.Grid.GetAt(0, 0), Is.Not.Null);
        Assert.That(gameState.Connectors.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task MoveComponentHandler_ConnectorCellTarget_Fails()
    {
        var gameState = StateWithConnectedPair();
        var handler = new MoveComponentHandler(gameState);

        var response = await handler.Handle(new MoveComponentCommand(0, 0, 1, 0), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("Cell (1, 0) is crossed by a connector"));
    }

    [Test]
    public async Task MoveComponentHandler_BlockedReroute_BlocksMoveAndKeepsConnector()
    {
        var gameState = StateWithConnectedPair();
        gameState.Grid.TryPlace(new Component("CS", 1, (1, 2), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        var handler = new MoveComponentHandler(gameState);

        var response = await handler.Handle(new MoveComponentCommand(0, 0, 0, 2), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Does.StartWith("Move blocked"));
        Assert.That(gameState.Grid.GetAt(0, 0), Is.Not.Null);
        Assert.That(gameState.Grid.GetAt(0, 2), Is.Null);
        Assert.That(gameState.Connectors.Count, Is.EqualTo(1));
        Assert.That(gameState.Connectors[0].Cells, Is.EqualTo(new[] { (1, 0) }));
    }

    [Test]
    public async Task MoveComponentHandler_GreedyOrderConflict_TriesOtherOrdersAndKeepsBothConnectors()
    {
        var gameState = new GameStateService();
        gameState.Grid.TryPlace(new Component("EE", 1, (-3, 0), 0, (0, 0, 0, 0), (0, 1, 1, 0)));
        gameState.Grid.TryPlace(new Component("AP", 1, (0, 3), 0, (0, 0, 0, 1), (0, 0, 0, 0)));
        gameState.Grid.TryPlace(new Component("AP", 1, (1, 3), 0, (1, 0, 0, 0), (0, 0, 0, 0)));
        var connect = new ConnectComponentsHandler(gameState);
        Assert.That((await connect.Handle(new ConnectComponentsCommand(-3, 0, PortSide.Right, 0, 3, PortSide.Left), CancellationToken.None)).Success, Is.True);
        Assert.That((await connect.Handle(new ConnectComponentsCommand(-3, 0, PortSide.Bottom, 1, 3, PortSide.Top), CancellationToken.None)).Success, Is.True);
        var handler = new MoveComponentHandler(gameState);

        var response = await handler.Handle(new MoveComponentCommand(-3, 0, 0, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        Assert.That(gameState.Connectors.Count, Is.EqualTo(2));
        Assert.That(gameState.Grid.GetAt(0, 0)!.TypeId, Is.EqualTo("EE"));
    }

    [Test]
    public async Task MoveComponentHandler_Success_PreservesConnectorOrderAndOutputRoles()
    {
        var gameState = new GameStateService();
        gameState.Grid.TryPlace(new PatternMatch((0, 0)));
        gameState.Grid.TryPlace(new MatterContainer((0, 2)));
        gameState.Grid.TryPlace(new MatterContainer((2, 0)));
        gameState.Grid.TryPlace(new MatterContainer((5, 0)));
        gameState.Grid.TryPlace(new MatterContainer((7, 0)));
        var fail = new Connector((0, 0), PortSide.Bottom, (0, 2), PortSide.Top, new[] { (0, 1) }, 0);
        var success = new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }, 1);
        var unrelated = new Connector((5, 0), PortSide.Right, (7, 0), PortSide.Left, new[] { (6, 0) }, 0);
        gameState.AddConnector(fail);
        gameState.AddConnector(success);
        gameState.AddConnector(unrelated);
        var handler = new MoveComponentHandler(gameState);

        var response = await handler.Handle(new MoveComponentCommand(2, 0, 2, 2), CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        Assert.That(gameState.Connectors, Has.Count.EqualTo(3));
        Assert.That(gameState.Connectors[0].To, Is.EqualTo((0, 2)));
        Assert.That(gameState.Connectors[0].OutputIndex, Is.EqualTo(0));
        Assert.That(gameState.Connectors[1].To, Is.EqualTo((2, 2)));
        Assert.That(gameState.Connectors[1].OutputIndex, Is.EqualTo(1));
        Assert.That(gameState.Connectors[2].To, Is.EqualTo((7, 0)));
        Assert.That(gameState.Connectors[2].OutputIndex, Is.EqualTo(0));
    }

    [Test]
    public async Task MoveComponentHandler_BlockedReroute_RestoresConnectorOrderAndRoles()
    {
        var gameState = new GameStateService();
        gameState.Grid.TryPlace(new Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        gameState.Grid.TryPlace(new Component("EE", 1, (2, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        gameState.Grid.TryPlace(new Component("CS", 1, (1, 2), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        gameState.Grid.TryPlace(new Component("ROT", 1, (5, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        gameState.Grid.TryPlace(new Component("EE", 1, (7, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        var attached = new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }, 0);
        var unrelated = new Connector((5, 0), PortSide.Right, (7, 0), PortSide.Left, new[] { (6, 0) });
        gameState.AddConnector(attached);
        gameState.AddConnector(unrelated);
        var handler = new MoveComponentHandler(gameState);

        var response = await handler.Handle(new MoveComponentCommand(0, 0, 0, 2), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(gameState.Grid.GetAt(0, 0), Is.Not.Null);
        Assert.That(gameState.Grid.GetAt(0, 2), Is.Null);
        Assert.That(gameState.Connectors, Has.Count.EqualTo(2));
        Assert.That(gameState.Connectors[0].From, Is.EqualTo((0, 0)));
        Assert.That(gameState.Connectors[0].To, Is.EqualTo((2, 0)));
        Assert.That(gameState.Connectors[0].Cells, Is.EqualTo(new[] { (1, 0) }));
        Assert.That(gameState.Connectors[0].OutputIndex, Is.EqualTo(0));
        Assert.That(gameState.Connectors[1].From, Is.EqualTo((5, 0)));
        Assert.That(gameState.Connectors[1].To, Is.EqualTo((7, 0)));
    }

    [Test]
    public async Task MoveComponentHandler_LockedComponent_FailsAndKeepsState()
    {
        var gameState = StateWithConnectedPair();
        gameState.Grid.GetAt(0, 0)!.IsLocked = true;
        var handler = new MoveComponentHandler(gameState);

        var response = await handler.Handle(new MoveComponentCommand(0, 0, 0, 2), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Does.Contain("locked"));
        Assert.That(gameState.Grid.GetAt(0, 0), Is.Not.Null);
        Assert.That(gameState.Connectors.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task MoveComponentHandler_MissingSource_ReturnsFailure()
    {
        var gameState = StateWithConnectedPair();
        var handler = new MoveComponentHandler(gameState);

        var response = await handler.Handle(new MoveComponentCommand(9, 9, 0, 2), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("No component at (9, 9)"));
    }

    [Test]
    public async Task MoveComponentHandler_SameCell_NoOpSuccess()
    {
        var gameState = StateWithConnectedPair();
        var handler = new MoveComponentHandler(gameState);

        var response = await handler.Handle(new MoveComponentCommand(0, 0, 0, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(gameState.Connectors.Count, Is.EqualTo(1));
    }
}

// File: ConnectorNotificationTests.cs
// Purpose: Verifies change notifications for atomic connector-related commands.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Threading;
using System.Threading.Tasks;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class ConnectorNotificationTests
{
    [Test]
    public async Task ConnectComponentsHandler_Success_RaisesChangedOnce()
    {
        var state = StateWithConnectablePair();
        var changed = CountChanges(state);
        var handler = new ConnectComponentsHandler(state);

        var response = await handler.Handle(
            new ConnectComponentsCommand(0, 0, PortSide.Right, 1, 0, PortSide.Left), CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        Assert.That(changed(), Is.EqualTo(1));
    }

    [Test]
    public async Task RemoveConnectorHandler_Success_RaisesChangedOnce()
    {
        var state = StateWithConnectablePair();
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        var changed = CountChanges(state);
        var handler = new RemoveConnectorHandler(state);

        var response = await handler.Handle(
            new RemoveConnectorCommand(0, 0, PortSide.Right, 1, 0, PortSide.Left), CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        Assert.That(changed(), Is.EqualTo(1));
    }

    [Test]
    public async Task MoveComponentHandler_Success_RaisesChangedOnce()
    {
        var state = StateWithConnectablePair();
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        var changed = CountChanges(state);
        var handler = new MoveComponentHandler(state);

        var response = await handler.Handle(new MoveComponentCommand(1, 0, 2, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        Assert.That(changed(), Is.EqualTo(1));
    }

    [Test]
    public async Task MoveComponentHandler_BlockedReroute_DoesNotRaiseChanged()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.Grid.TryPlace(new Component("EE", 1, (2, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.Grid.TryPlace(new Component("CS", 1, (1, 2), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }));
        var changed = CountChanges(state);
        var handler = new MoveComponentHandler(state);

        var response = await handler.Handle(new MoveComponentCommand(0, 0, 0, 2), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(changed(), Is.Zero);
    }

    [Test]
    public async Task PasteComponentsHandler_Success_RaisesChangedOnce()
    {
        var state = new GameStateService { Money = 1_000_000 };
        var changed = CountChanges(state);
        var handler = new PasteComponentsHandler(state);
        var command = new PasteComponentsCommand(
            5, 5,
            new[]
            {
                new ClipboardComponent(new AtomProducer((0, 0)), 0, 0),
                new ClipboardComponent(new MatterContainer((0, 0)), 1, 0)
            },
            new[] { new ClipboardConnector(0, 0, PortSide.Right, 1, 0, PortSide.Left) });

        var response = await handler.Handle(command, CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        Assert.That(changed(), Is.EqualTo(1));
    }

    [Test]
    public async Task RemoveComponentHandler_Success_RaisesChangedOnce()
    {
        var state = StateWithConnectablePair();
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        var changed = CountChanges(state);
        var handler = new RemoveComponentHandler(state);

        var response = await handler.Handle(new RemoveComponentCommand(1, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        Assert.That(changed(), Is.EqualTo(1));
    }

    private static GameStateService StateWithConnectablePair()
    {
        var state = new GameStateService();
        var stabilizer = new CoreStabilizer((0, 0));
        stabilizer.SetOutputSide(PortSide.Right);
        state.Grid.TryPlace(stabilizer);
        state.Grid.TryPlace(new AtomProducer((1, 0)));
        return state;
    }

    private static Func<int> CountChanges(GameStateService state)
    {
        var count = 0;
        state.Changed += (_, _) => count++;
        return () => count;
    }
}

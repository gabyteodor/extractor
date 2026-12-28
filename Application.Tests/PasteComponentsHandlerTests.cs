// File: PasteComponentsHandlerTests.cs
// Purpose: Unit tests for the PasteComponentsHandler.
// Spec: Section 14 - user actions dispatched as MediatR commands
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Threading;
using NUnit.Framework;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class PasteComponentsHandlerTests
{
    /// <summary>
    /// Builds a connected AP -> CON pair at (0,0) and (1,0).
    /// </summary>
    private static GameStateService StateWithSourceNetwork()
    {
        var state = new GameStateService { Money = 10_000_000 };
        state.Grid.TryPlace(new AtomProducer((0, 0)));
        state.Grid.TryPlace(new MatterContainer((1, 0)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        return state;
    }

    private static ClipboardComponent CopyOf(GameStateService state, int x, int y, int offsetX, int offsetY)
    {
        var source = state.Grid.GetAt(x, y)!;
        return new ClipboardComponent(ComponentCloner.CreateFreshCopy(source, (0, 0)), offsetX, offsetY);
    }

    [Test]
    public async Task PasteComponentsHandler_ValidClipboard_PlacesFreshComponentsAndConnector()
    {
        var state = StateWithSourceNetwork();
        var sourceContainer = (MatterContainer)state.Grid.GetAt(1, 0)!;
        sourceContainer.TryAdd(new Compound(new Atom(1, 0, 0, 0, 2)));

        var handler = new PasteComponentsHandler(state);
        var command = new PasteComponentsCommand(
            5, 5,
            new[]
            {
                CopyOf(state, 0, 0, 0, 0),
                CopyOf(state, 1, 0, 1, 0)
            },
            new[] { new ClipboardConnector(0, 0, PortSide.Right, 1, 0, PortSide.Left) });

        var response = await handler.Handle(command, CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        Assert.That(response.PastedComponents, Is.EqualTo(2));
        Assert.That(response.PastedConnectors, Is.EqualTo(1));
        Assert.That(state.Grid.Count, Is.EqualTo(4));
        Assert.That(state.Grid.GetAt(5, 5), Is.InstanceOf<AtomProducer>());
        var pastedContainer = state.Grid.GetAt(6, 5);
        Assert.That(pastedContainer, Is.InstanceOf<MatterContainer>());
        Assert.That(((MatterContainer)pastedContainer!).Items, Is.Empty);
        Assert.That(state.Connectors.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task PasteComponentsHandler_ClipboardConnector_PreservesOutputRoleAndOrder()
    {
        var state = new GameStateService { Money = 10_000_000 };
        var handler = new PasteComponentsHandler(state);
        var command = new PasteComponentsCommand(
            5, 5,
            new[]
            {
                new ClipboardComponent(new CompoundNumberFilter((0, 0)) { Mode = "exact", Value = 5 }, 0, 0),
                new ClipboardComponent(new MatterContainer((0, 0)), 2, 0),
                new ClipboardComponent(new MatterContainer((0, 0)), 0, 2)
            },
            new[]
            {
                new ClipboardConnector(0, 0, PortSide.Bottom, 0, 2, PortSide.Top, 1),
                new ClipboardConnector(0, 0, PortSide.Right, 2, 0, PortSide.Left, 0)
            });

        var response = await handler.Handle(command, CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        Assert.That(state.Connectors, Has.Count.EqualTo(2));
        Assert.That(state.Connectors[0].To, Is.EqualTo((5, 7)));
        Assert.That(state.Connectors[0].OutputIndex, Is.EqualTo(1));
        Assert.That(state.Connectors[1].To, Is.EqualTo((7, 5)));
        Assert.That(state.Connectors[1].OutputIndex, Is.EqualTo(0));
    }

    [Test]
    public async Task PasteComponentsHandler_OccupiedTarget_FailsWithoutChanges()
    {
        var state = StateWithSourceNetwork();
        state.Grid.TryPlace(new Component("ROT", 1, (5, 5), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        var handler = new PasteComponentsHandler(state);

        var response = await handler.Handle(new PasteComponentsCommand(
            5, 5,
            new[] { CopyOf(state, 0, 0, 0, 0) },
            Array.Empty<ClipboardConnector>()), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("Cell (5, 5) is already occupied"));
        Assert.That(state.Grid.Count, Is.EqualTo(3));
        Assert.That(state.Connectors.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task PasteComponentsHandler_ConnectorCellTarget_FailsWithoutChanges()
    {
        var state = StateWithSourceNetwork();
        state.AddConnector(new Connector((4, 5), PortSide.Right, (6, 5), PortSide.Left, new[] { (5, 5) }));
        var handler = new PasteComponentsHandler(state);

        var response = await handler.Handle(new PasteComponentsCommand(
            5, 5,
            new[] { CopyOf(state, 0, 0, 0, 0) },
            Array.Empty<ClipboardConnector>()), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("Cell (5, 5) is crossed by a connector"));
        Assert.That(state.Grid.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task PasteComponentsHandler_EmptyClipboard_ReturnsFailure()
    {
        var state = new GameStateService { Money = 10_000_000 };
        var handler = new PasteComponentsHandler(state);

        var response = await handler.Handle(new PasteComponentsCommand(
            0, 0, Array.Empty<ClipboardComponent>(), Array.Empty<ClipboardConnector>()), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("Nothing to paste"));
    }

    [Test]
    public async Task PasteComponentsHandler_InvalidConnector_RollsBackEverything()
    {
        var state = new GameStateService { Money = 10_000_000 };
        state.Grid.TryPlace(new CoreStabilizer((0, 0)));
        state.Grid.TryPlace(new MatterContainer((1, 0)));
        var handler = new PasteComponentsHandler(state);

        // The CS emits from its Top side only, so a Right-side connector is invalid.
        var response = await handler.Handle(new PasteComponentsCommand(
            5, 5,
            new[] { CopyOf(state, 0, 0, 0, 0), CopyOf(state, 1, 0, 1, 0) },
            new[] { new ClipboardConnector(0, 0, PortSide.Right, 1, 0, PortSide.Left) }), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("CS Right side is not an output port"));
        Assert.That(state.Grid.Count, Is.EqualTo(2));
        Assert.That(state.Grid.GetAt(5, 5), Is.Null);
        Assert.That(state.Grid.GetAt(6, 5), Is.Null);
        Assert.That(state.Connectors, Is.Empty);
    }

    [Test]
    public async Task PasteComponentsHandler_CoreStabilizer_CopiesConfiguration()
    {
        var state = new GameStateService { Money = 10_000_000 };
        var stabilizer = new CoreStabilizer((0, 0)) { ElementType = 5 };
        stabilizer.SetOutputSide(PortSide.Right);
        state.Grid.TryPlace(stabilizer);

        var handler = new PasteComponentsHandler(state);
        var response = await handler.Handle(new PasteComponentsCommand(
            3, 3,
            new[] { CopyOf(state, 0, 0, 0, 0) },
            Array.Empty<ClipboardConnector>()), CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        var pasted = state.Grid.GetAt(3, 3) as CoreStabilizer;
        Assert.That(pasted, Is.Not.Null);
        Assert.That(pasted!.ElementType, Is.EqualTo(5));
        Assert.That(pasted.OutputSide, Is.EqualTo(PortSide.Right));
        Assert.That(pasted.Outputs, Is.EqualTo((0, 1, 0, 0)));
    }

    [Test]
    public async Task PasteComponentsHandler_LockedSource_PastesUnlockedIdleCopy()
    {
        var state = StateWithSourceNetwork();
        var source = state.Grid.GetAt(0, 0)!;
        source.IsLocked = true;
        source.State = ComponentState.Processing;

        var handler = new PasteComponentsHandler(state);
        var response = await handler.Handle(new PasteComponentsCommand(
            -3, -3,
            new[] { CopyOf(state, 0, 0, 0, 0) },
            Array.Empty<ClipboardConnector>()), CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        var pasted = state.Grid.GetAt(-3, -3);
        Assert.That(pasted, Is.Not.Null);
        Assert.That(pasted!.IsLocked, Is.False);
        Assert.That(pasted.State, Is.EqualTo(ComponentState.Idle));
    }
}

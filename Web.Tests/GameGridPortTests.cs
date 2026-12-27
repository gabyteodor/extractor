// File: GameGridPortTests.cs
// Purpose: Tests for choosing a Core Stabilizer output side from the grid ports.
// Part of: Elemental Synthesis - Game Specification

using System.Reflection;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Components;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class GameGridPortTests
{
    private static readonly PropertyInfo GameStateProperty =
        typeof(GameGrid).GetProperty("GameState", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static GameGrid CreateGrid(GameStateService state)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddMediatR(config => config.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        var provider = services.BuildServiceProvider();

        var grid = new GameGrid();
        GameStateProperty.SetValue(grid, state);
        typeof(GameGrid)
            .GetProperty("Mediator", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(grid, provider.GetRequiredService<IMediator>());
        typeof(GameGrid)
            .GetProperty("JS", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(grid, null);

        return grid;
    }

    private static GameStateService StateOf(GameGrid grid) =>
        (GameStateService)GameStateProperty.GetValue(grid)!;

    private static T? Field<T>(GameGrid grid, string name) =>
        (T?)typeof(GameGrid).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(grid);

    [Test]
    public async Task OnPortClicked_CoreStabilizerUnconnectedSide_MovesSingleOutput()
    {
        var state = new GameStateService();
        var stabilizer = new CoreStabilizer((0, 0));
        state.Grid.TryPlace(stabilizer);
        var grid = CreateGrid(state);

        var handled = await grid.OnPortClicked(0, 0, (int)PortSide.Right, "output");

        Assert.That(handled, Is.True);
        Assert.That(stabilizer.OutputSide, Is.EqualTo(PortSide.Right));
        Assert.That(stabilizer.Outputs.Right, Is.EqualTo(1));
        Assert.That(stabilizer.Outputs.Top, Is.EqualTo(0));
        Assert.That(Field<(int X, int Y, PortSide Side)>(grid, "pendingPort"),
            Is.EqualTo((0, 0, PortSide.Right)));
    }

    [Test]
    public async Task OnPortClicked_CoreStabilizerThenProducer_ConnectsFromChosenSide()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new CoreStabilizer((0, 0)));
        state.Grid.TryPlace(new AtomProducer((1, 0)));
        var grid = CreateGrid(state);

        Assert.That(await grid.OnPortClicked(0, 0, (int)PortSide.Right, "output"), Is.True);
        Assert.That(await grid.OnPortClicked(1, 0, (int)PortSide.Left, "input"), Is.True);

        var connector = StateOf(grid).Connectors.Single();
        Assert.That(connector.From, Is.EqualTo((0, 0)));
        Assert.That(connector.FromSide, Is.EqualTo(PortSide.Right));
        Assert.That(connector.To, Is.EqualTo((1, 0)));
        Assert.That(connector.ToSide, Is.EqualTo(PortSide.Left));
    }

    [Test]
    public async Task OnPortClicked_ProducerInputThenCoreStabilizer_ConnectsFromChosenSide()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new CoreStabilizer((0, 0)));
        state.Grid.TryPlace(new AtomProducer((1, 0)));
        var grid = CreateGrid(state);

        Assert.That(await grid.OnPortClicked(1, 0, (int)PortSide.Left, "input"), Is.True);
        Assert.That(await grid.OnPortClicked(0, 0, (int)PortSide.Right, "output"), Is.True);

        var connector = StateOf(grid).Connectors.Single();
        Assert.That(connector.From, Is.EqualTo((0, 0)));
        Assert.That(connector.FromSide, Is.EqualTo(PortSide.Right));
        Assert.That(connector.To, Is.EqualTo((1, 0)));
        Assert.That(connector.ToSide, Is.EqualTo(PortSide.Left));
    }

    [Test]
    public async Task OnPortClicked_CoreStabilizerConnected_PushesComponentPortState()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new CoreStabilizer((0, 0)));
        state.Grid.TryPlace(new AtomProducer((1, 0)));
        var grid = CreateGrid(state);
        var module = AttachRecordingModule(grid);

        await grid.OnPortClicked(0, 0, (int)PortSide.Right, "output");
        await grid.OnPortClicked(1, 0, (int)PortSide.Left, "input");

        Assert.That(module.Calls, Does.Contain("setComponents"));
    }

    [Test]
    public async Task OnConnectorRightClicked_CoreStabilizerDisconnected_PushesComponentPortState()
    {
        var state = new GameStateService();
        var stabilizer = new CoreStabilizer((0, 0));
        state.Grid.TryPlace(stabilizer);
        state.Grid.TryPlace(new AtomProducer((0, -1)));
        state.AddConnector(new Connector(
            stabilizer.Position, PortSide.Top, (0, -1), PortSide.Bottom,
            Array.Empty<(int X, int Y)>()));
        var grid = CreateGrid(state);
        var module = AttachRecordingModule(grid);

        var handled = await grid.OnConnectorRightClicked(
            0, 0, (int)PortSide.Top, 0, -1, (int)PortSide.Bottom);

        Assert.That(handled, Is.True);
        Assert.That(module.Calls, Does.Contain("setComponents"));
    }

    [Test]
    public async Task OnPortClicked_ConnectedCoreStabilizerOtherSide_RejectsAndKeepsSide()
    {
        var state = new GameStateService();
        var stabilizer = new CoreStabilizer((0, 0));
        state.Grid.TryPlace(stabilizer);
        state.Grid.TryPlace(new AtomProducer((0, -1)));
        state.AddConnector(new Connector(
            stabilizer.Position, PortSide.Top, (0, -1), PortSide.Bottom,
            Array.Empty<(int X, int Y)>()));
        var grid = CreateGrid(state);

        var handled = await grid.OnPortClicked(0, 0, (int)PortSide.Right, "output");

        Assert.That(handled, Is.False);
        Assert.That(stabilizer.OutputSide, Is.EqualTo(PortSide.Top));
        Assert.That(Field<string>(grid, "notice"),
            Is.EqualTo("Remove the connector from the Core Stabilizer first."));
        Assert.That(StateOf(grid).Connectors.Count, Is.EqualTo(1));
    }

    private static RecordingJsModule AttachRecordingModule(GameGrid grid)
    {
        var module = new RecordingJsModule();
        typeof(GameGrid)
            .GetField("module", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(grid, module);
        return module;
    }

    private sealed class RecordingJsModule : IJSObjectReference
    {
        public List<string> Calls { get; } = new();

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            Calls.Add(identifier);
            return ValueTask.FromResult(default(TValue)!);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken,
            object?[]? args) => InvokeAsync<TValue>(identifier, args);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

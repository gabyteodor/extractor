// File: GameGridCopyPasteTests.cs
// Purpose: Tests for component/connector copy and paste in GameGrid.
// Part of: Elemental Synthesis - Game Specification

using System.Reflection;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Components;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class GameGridCopyPasteTests
{
    private static readonly PropertyInfo GameStateProperty =
        typeof(GameGrid).GetProperty("GameState", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static GameGrid CreateGrid(GameStateService? state = null)
    {
        state ??= new GameStateService();
        state.Money = 10_000_000;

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

    private static int ClipboardComponentCount(GameGrid grid)
    {
        var clipboard = typeof(GameGrid)
            .GetField("copiedComponents", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(grid);
        return clipboard is null ? 0 : (int)clipboard.GetType().GetProperty("Count")!.GetValue(clipboard)!;
    }

    private static int ClipboardConnectorCount(GameGrid grid)
    {
        var clipboard = typeof(GameGrid)
            .GetField("copiedConnectors", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(grid);
        return clipboard is null ? 0 : (int)clipboard.GetType().GetProperty("Count")!.GetValue(clipboard)!;
    }

    /// <summary>
    /// Builds a valid EE -> AP -> CON network at (0,0), (1,0), (2,0).
    /// </summary>
    private static GameStateService BuildConnectedState()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        state.Grid.TryPlace(new AtomProducer((1, 0)));
        state.Grid.TryPlace(new MatterContainer((2, 0)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        state.AddConnector(new Connector((1, 0), PortSide.Right, (2, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        return state;
    }

    [Test]
    public async Task OnCopySelection_NothingSelected_SetsNotice()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        var grid = CreateGrid(state);

        await grid.OnCopySelection();

        Assert.That(Field<string>(grid, "notice"), Is.Not.Null);
        Assert.That(ClipboardComponentCount(grid), Is.EqualTo(0));
    }

    [Test]
    public async Task OnCopySelection_SingleSelectedInstance_CopiesOneComponent()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        var grid = CreateGrid(state);

        await grid.OnInstanceSelected(true, 0, 0);
        await grid.OnCopySelection();

        Assert.That(ClipboardComponentCount(grid), Is.EqualTo(1));

        var pasted = await grid.OnPasteAt(5, 5);

        Assert.That(pasted, Is.True);
        Assert.That(StateOf(grid).Grid.GetAt(5, 5), Is.InstanceOf<ElectronEmitter>());
    }

    [Test]
    public async Task OnCopySelection_SelectionMode_CopiesSelectedComponentsAndConnectors()
    {
        var state = BuildConnectedState();
        var grid = CreateGrid(state);

        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 2, 0);
        await grid.OnCopySelection();

        Assert.That(ClipboardComponentCount(grid), Is.EqualTo(3));

        var pasted = await grid.OnPasteAt(5, 5);

        Assert.That(pasted, Is.True);
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(6));
        Assert.That(StateOf(grid).Connectors.Count, Is.EqualTo(4));
        Assert.That(StateOf(grid).Grid.GetAt(5, 5), Is.InstanceOf<ElectronEmitter>());
        Assert.That(StateOf(grid).Grid.GetAt(6, 5), Is.InstanceOf<AtomProducer>());
        Assert.That(StateOf(grid).Grid.GetAt(7, 5), Is.InstanceOf<MatterContainer>());
    }

    [Test]
    public async Task OnPasteAt_FilterNetwork_PreservesOutputRoles()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new CompoundNumberFilter((0, 0)) { Mode = "exact", Value = 5 });
        state.Grid.TryPlace(new MatterContainer((2, 0)));
        state.Grid.TryPlace(new MatterContainer((0, 2)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }, 0));
        state.AddConnector(new Connector((0, 0), PortSide.Bottom, (0, 2), PortSide.Top, new[] { (0, 1) }, 1));
        var grid = CreateGrid(state);

        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 2, 2);
        await grid.OnCopySelection();
        var pasted = await grid.OnPasteAt(5, 5);

        Assert.That(pasted, Is.True);
        Assert.That(state.Connectors, Has.Count.EqualTo(4));
        Assert.That(state.Connectors[2].To, Is.EqualTo((7, 5)));
        Assert.That(state.Connectors[2].OutputIndex, Is.EqualTo(0));
        Assert.That(state.Connectors[3].To, Is.EqualTo((5, 7)));
        Assert.That(state.Connectors[3].OutputIndex, Is.EqualTo(1));
    }

    [Test]
    public async Task OnStartPaste_EmptyClipboard_SetsNotice()
    {
        var grid = CreateGrid();

        await grid.OnStartPaste();

        Assert.That(Field<string>(grid, "notice"), Is.Not.Null);
        Assert.That(Field<bool>(grid, "pastePreviewActive"), Is.False);
    }

    [Test]
    public async Task OnStartPaste_WithClipboard_ActivatesAndCancelClearsPreview()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        var grid = CreateGrid(state);

        await grid.OnInstanceSelected(true, 0, 0);
        await grid.OnCopySelection();
        await grid.OnStartPaste();

        Assert.That(Field<bool>(grid, "pastePreviewActive"), Is.True);

        await grid.OnCancelPaste();

        Assert.That(Field<bool>(grid, "pastePreviewActive"), Is.False);
    }

    [Test]
    public async Task OnPasteAt_ContainerSelection_PastesEmptyContainer()
    {
        var state = new GameStateService();
        var container = new MatterContainer((0, 0));
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 3)));
        state.Grid.TryPlace(container);
        var grid = CreateGrid(state);

        await grid.OnInstanceSelected(true, 0, 0);
        await grid.OnCopySelection();
        var pasted = await grid.OnPasteAt(5, 5);

        Assert.That(pasted, Is.True);
        var pastedContainer = StateOf(grid).Grid.GetAt(5, 5) as MatterContainer;
        Assert.That(pastedContainer, Is.Not.Null);
        Assert.That(pastedContainer!.Items, Is.Empty);
        Assert.That(container.Items.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task OnPasteAt_OccupiedTarget_ReturnsFalseAndSetsNotice()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        state.Grid.TryPlace(new RotatorComponent((5, 5)));
        var grid = CreateGrid(state);

        await grid.OnInstanceSelected(true, 0, 0);
        await grid.OnCopySelection();
        var pasted = await grid.OnPasteAt(5, 5);

        Assert.That(pasted, Is.False);
        Assert.That(Field<string>(grid, "notice"), Is.Not.Null);
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task OnCopySelection_ConnectorSelected_CopiesBothEndpoints()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new AtomProducer((0, 0)));
        state.Grid.TryPlace(new MatterContainer((1, 0)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        var grid = CreateGrid(state);

        await grid.OnConnectorSelected(true, 0, 0, (int)PortSide.Right, 1, 0, (int)PortSide.Left);
        await grid.OnCopySelection();

        Assert.That(ClipboardComponentCount(grid), Is.EqualTo(2));

        var pasted = await grid.OnPasteAt(5, 5);

        Assert.That(pasted, Is.True);
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(4));
        Assert.That(StateOf(grid).Connectors.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task OnCopySelection_ConnectorSelected_CopiesOnlySelectedConnector()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new MatterContainer((0, 0)));
        state.Grid.TryPlace(new MatterContainer((1, 0)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        state.AddConnector(new Connector((1, 0), PortSide.Top, (0, 0), PortSide.Top,
            new[] { (1, -1), (0, -1) }));
        var grid = CreateGrid(state);

        await grid.OnConnectorSelected(true, 0, 0, (int)PortSide.Right, 1, 0, (int)PortSide.Left);
        await grid.OnCopySelection();

        Assert.That(ClipboardComponentCount(grid), Is.EqualTo(2));
        Assert.That(ClipboardConnectorCount(grid), Is.EqualTo(1));

        var pasted = await grid.OnPasteAt(5, 5);

        Assert.That(pasted, Is.True);
        Assert.That(state.Connectors, Has.Count.EqualTo(3));
        Assert.That(state.Connectors[2].From, Is.EqualTo((5, 5)));
        Assert.That(state.Connectors[2].FromSide, Is.EqualTo(PortSide.Right));
        Assert.That(state.Connectors[2].To, Is.EqualTo((6, 5)));
        Assert.That(state.Connectors[2].ToSide, Is.EqualTo(PortSide.Left));
    }
}

// File: GameGridSelectionTests.cs
// Purpose: Tests for rectangle area selection mode in GameGrid.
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
public class GameGridSelectionTests
{
    /// <summary>
    /// Builds a GameState with four components forming a 2x2 block and two connectors.
    /// </summary>
    private static GameStateService BuildGridState()
    {
        var state = new GameStateService();

        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        state.Grid.TryPlace(new CoreStabilizer((0, 1)));
        state.Grid.TryPlace(new AtomProducer((1, 0)));
        state.Grid.TryPlace(new MatterContainer((1, 1)));

        state.AddConnector(new Connector((0, 0), PortSide.Bottom, (0, 1), PortSide.Top,
            Array.Empty<(int X, int Y)>()));
        state.AddConnector(new Connector((0, 1), PortSide.Right, (1, 1), PortSide.Left,
            Array.Empty<(int X, int Y)>()));

        return state;
    }

    private static readonly PropertyInfo GameStateProperty =
        typeof(GameGrid).GetProperty("GameState", BindingFlags.NonPublic | BindingFlags.Instance)!;

    /// <summary>
    /// Creates a GameGrid instance wired to the given game state via reflection
    /// (Blazor @inject properties are privately settable by the renderer).
    /// </summary>
    private static GameGrid CreateGrid(GameStateService? state = null)
    {
        state ??= BuildGridState();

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

    [Test]
    public async Task OnSelectionModeToggled_True_EntersSelectionMode()
    {
        var grid = CreateGrid();

        await grid.OnSelectionModeToggled(true);

        // With nothing selected, entering selection mode then deleting should remove nothing.
        await grid.DeleteAllSelected();
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(4));
    }

    [Test]
    public async Task OnSelectionModeToggled_False_ExitsSelectionMode()
    {
        var grid = CreateGrid();

        await grid.OnSelectionModeToggled(true);
        await grid.OnSelectionModeToggled(false);

        // With mode exited, DeleteAllSelected should not remove anything.
        await grid.DeleteAllSelected();
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(4));
    }

    [Test]
    public async Task OnAreaSelected_RectangleOverAllComponents_SelectsAllFour()
    {
        var grid = CreateGrid();

        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 1);

        // All four components lie inside the 0,0 -> 1,1 rectangle.
        await grid.DeleteAllSelected();
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(0));
        Assert.That(StateOf(grid).Connectors.Count, Is.EqualTo(0));
    }

    [Test]
    public async Task OnAreaSelected_RectangleOverSingleComponent_SelectsOnlyThatOne()
    {
        var grid = CreateGrid();

        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 0, 0);

        await grid.DeleteAllSelected();
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(3));
    }

    [Test]
    public async Task OnAreaSelected_EmptyRectangle_SelectsNothing()
    {
        var grid = CreateGrid();

        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(5, 5, 6, 6);

        await grid.DeleteAllSelected();
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(4));
    }

    [Test]
    public async Task OnAreaSelected_UnorderedCorners_StillSelectsCorrectly()
    {
        var grid = CreateGrid();

        await grid.OnSelectionModeToggled(true);
        // Pass corners bottom-right then top-left (reversed).
        await grid.OnAreaSelected(1, 1, 0, 0);

        await grid.DeleteAllSelected();
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(0));
        Assert.That(StateOf(grid).Connectors.Count, Is.EqualTo(0));
    }

    [Test]
    public async Task OnToggleInstanceSelection_AddsAndRemovesComponent()
    {
        var grid = CreateGrid();

        await grid.OnSelectionModeToggled(true);
        await grid.OnToggleInstanceSelection(0, 0);
        await grid.DeleteAllSelected();
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(3));

        // Rebuild state since components were deleted.
        grid = CreateGrid();
        await grid.OnSelectionModeToggled(true);
        await grid.OnToggleInstanceSelection(0, 0);
        await grid.OnToggleInstanceSelection(1, 1);
        await grid.DeleteAllSelected();
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task OnToggleInstanceSelection_ConnectorSelectedOnlyWhenBothEndpointsSelected()
    {
        var grid = CreateGrid();

        await grid.OnSelectionModeToggled(true);
        await grid.OnToggleInstanceSelection(0, 0);
        await grid.OnToggleInstanceSelection(0, 1);

        // Both endpoints of the (0,0)->(0,1) connector are selected.
        await grid.DeleteAllSelected();
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(2)); // (1,0) and (1,1) remain
        Assert.That(StateOf(grid).Connectors.Count, Is.EqualTo(0));
    }

    [Test]
    public async Task OnClearSelection_ClearsSelection()
    {
        var grid = CreateGrid();

        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 1);
        await grid.OnClearSelection();

        // Nothing selected anymore -> delete removes nothing.
        await grid.DeleteAllSelected();
        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(4));
    }

    [Test]
    public async Task DeleteAllSelected_RemovesComponentsAndConnectors()
    {
        var grid = CreateGrid();

        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 1);

        await grid.DeleteAllSelected();

        Assert.That(StateOf(grid).Grid.Count, Is.EqualTo(0));
        Assert.That(StateOf(grid).Connectors.Count, Is.EqualTo(0));
    }

    [Test]
    public async Task SelectionMode_CancelsPlacementSelection()
    {
        var state = BuildGridState();
        var grid = CreateGrid(state);

        // Simulate having a toolbox component selected in placement mode.
        grid.SelectedTypeId = "EE";
        await grid.OnSelectionModeToggled(true);

        // Entering selection mode should cancel the toolbox selection.
        Assert.That(grid.SelectedTypeId, Is.Null);
    }
}

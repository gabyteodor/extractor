// File: GameGridInventoryTests.cs
// Purpose: Tests moving the current grid selection into inventory.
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
public class GameGridInventoryTests
{
    private static readonly PropertyInfo GameStateProperty =
        typeof(GameGrid).GetProperty("GameState", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static readonly FieldInfo NoticeField =
        typeof(GameGrid).GetField("notice", BindingFlags.NonPublic | BindingFlags.Instance)!;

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

    private static GameStateService BuildGridState()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        state.Grid.TryPlace(new AtomProducer((1, 0)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        return state;
    }

    [Test]
    public async Task StoreSelectionInInventory_AreaSelection_MovesAllAndDropsConnectors()
    {
        var state = BuildGridState();
        var grid = CreateGrid(state);
        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 0);

        await grid.StoreSelectionInInventory();

        Assert.Multiple(() =>
        {
            Assert.That(state.Grid.Count, Is.EqualTo(0));
            Assert.That(state.Connectors, Is.Empty);
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task StoreSelectionInInventory_SingleSelection_MovesOnlyThatComponent()
    {
        var state = BuildGridState();
        var grid = CreateGrid(state);
        await grid.OnInstanceSelected(true, 0, 0);

        await grid.StoreSelectionInInventory();

        Assert.Multiple(() =>
        {
            Assert.That(state.Grid.GetAt(0, 0), Is.Null);
            Assert.That(state.Grid.GetAt(1, 0), Is.Not.Null);
            Assert.That(state.Connectors, Is.Empty);
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task StoreSelectionInInventory_InventoryFull_SetsNoticeAndLeavesGridUnchanged()
    {
        var state = BuildGridState();
        for (var slot = 0; slot < state.Inventory.Slots.Length; slot++)
            state.Inventory.AddComponent(new MatterContainer((slot, 10)));

        var grid = CreateGrid(state);
        await grid.OnInstanceSelected(true, 0, 0);

        await grid.StoreSelectionInInventory();

        Assert.Multiple(() =>
        {
            Assert.That(state.Grid.GetAt(0, 0), Is.Not.Null);
            Assert.That(state.Connectors, Has.Count.EqualTo(1));
            Assert.That(NoticeField.GetValue(grid), Does.Contain("0 free slot"));
        });
    }
}

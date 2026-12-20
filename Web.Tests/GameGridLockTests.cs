// File: GameGridLockTests.cs
// Purpose: Tests for the component lock feature in GameGrid.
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
public class GameGridLockTests
{
    private static readonly PropertyInfo GameStateProperty =
        typeof(GameGrid).GetProperty("GameState", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static GameGrid CreateGrid(GameStateService? state = null)
    {
        state ??= new GameStateService();
        state.Grid.TryPlace(new Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddMediatR(config => config.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        var provider = services.BuildServiceProvider();

        var grid = new GameGrid();
        GameStateProperty.SetValue(grid, state);
        typeof(GameGrid).GetProperty("Mediator", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(grid, provider.GetRequiredService<IMediator>());
        typeof(GameGrid).GetProperty("JS", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(grid, null);

        return grid;
    }

    [Test]
    public async Task OnComponentDropped_LockedComponent_FailsAndSetsNotice()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.Grid.TryPlace(new Component("EE", 1, (2, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.Grid.GetAt(0, 0)!.IsLocked = true;

        var grid = CreateGrid(state);

        var result = await grid.OnComponentDropped(0, 0, 0, 2);

        Assert.That(result, Is.False);
        var noticeField = typeof(GameGrid).GetField("notice", BindingFlags.NonPublic | BindingFlags.Instance)!;
        Assert.That(noticeField.GetValue(grid), Is.Not.Null);
    }

    [Test]
    public async Task DeleteAllSelected_SkipsLockedComponents()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.Grid.TryPlace(new Component("EE", 1, (1, 1), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.Grid.GetAt(0, 0)!.IsLocked = true;

        var grid = CreateGrid(state);
        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 1);

        await grid.DeleteAllSelected();

        Assert.That(state.Grid.GetAt(0, 0), Is.Not.Null); // locked remains
        Assert.That(state.Grid.GetAt(1, 1), Is.Null); // unlocked deleted
    }

    [Test]
    public async Task ToggleSelectedLock_AllUnlocked_LocksAll()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.Grid.TryPlace(new Component("EE", 1, (1, 1), 0, (0, 0, 0, 0), (0, 0, 0, 0)));

        var grid = CreateGrid(state);
        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 1);

        await grid.OnToggleLockSelection();

        Assert.That(state.Grid.GetAt(0, 0)!.IsLocked, Is.True);
        Assert.That(state.Grid.GetAt(1, 1)!.IsLocked, Is.True);
    }

    [Test]
    public async Task ToggleSelectedLock_AllLocked_UnlocksAll()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.Grid.TryPlace(new Component("EE", 1, (1, 1), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.Grid.GetAt(0, 0)!.IsLocked = true;
        state.Grid.GetAt(1, 1)!.IsLocked = true;

        var grid = CreateGrid(state);
        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 1);

        await grid.OnToggleLockSelection();

        Assert.That(state.Grid.GetAt(0, 0)!.IsLocked, Is.False);
        Assert.That(state.Grid.GetAt(1, 1)!.IsLocked, Is.False);
    }

    [Test]
    public async Task ToggleSelectedLock_Mixed_LocksAll()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.Grid.TryPlace(new Component("EE", 1, (1, 1), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.Grid.GetAt(0, 0)!.IsLocked = true;

        var grid = CreateGrid(state);
        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 1);

        await grid.OnToggleLockSelection();

        Assert.That(state.Grid.GetAt(0, 0)!.IsLocked, Is.True);
        Assert.That(state.Grid.GetAt(1, 1)!.IsLocked, Is.True);
    }

    [Test]
    public async Task OnDeleteSelected_LockedComponent_FailsAndSetsNotice()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        state.Grid.GetAt(0, 0)!.IsLocked = true;

        var grid = CreateGrid(state);
        await grid.OnInstanceSelected(true, 0, 0);

        var result = await grid.OnDeleteSelected();

        Assert.That(result, Is.False);
        var noticeField = typeof(GameGrid).GetField("notice", BindingFlags.NonPublic | BindingFlags.Instance)!;
        Assert.That(noticeField.GetValue(grid), Is.Not.Null);
    }
}
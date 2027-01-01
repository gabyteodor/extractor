// File: GameGridSchematicTests.cs
// Purpose: Tests the grid's create-schematic dialog and market listing dispatch.
// Spec: Section 10.2 - Create Schematic
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Reflection;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Components;
using ElementalSynthesis.Web.Services;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class GameGridSchematicTests
{
    private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
    private const BindingFlags AnyInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    private static void SetProperty(object target, string name, object? value) =>
        target.GetType().GetProperty(name, AnyInstance)!.SetValue(target, value);

    private static void SetField(object target, string name, object? value) =>
        target.GetType().GetField(name, PrivateInstance)!.SetValue(target, value);

    private static T? Field<T>(object target, string name) =>
        (T?)target.GetType().GetField(name, PrivateInstance)!.GetValue(target);

    private static object? Invoke(object target, string method, params object?[] args) =>
        target.GetType().GetMethod(method, PrivateInstance)!.Invoke(target, args);

    private static async Task InvokeTask(object target, string method, params object?[] args)
    {
        if (Invoke(target, method, args) is Task task) await task;
    }

    private static GameGrid CreateGrid(GameStateService state, SchematicMarket market)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddSingleton(market);
        services.AddMediatR(config => config.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        var provider = services.BuildServiceProvider();

        var player = new PlayerContext(
            new FakeAuthenticationStateProvider(FakeAuthenticationStateProvider.CreateUser("seller-1")),
            new HttpContextAccessor());
        var grid = new GameGrid();
        SetProperty(grid, "GameState", state);
        SetProperty(grid, "Mediator", provider.GetRequiredService<IMediator>());
        SetProperty(grid, "JS", null);
        SetProperty(grid, "Blueprints", new BlueprintLibrary());
        SetProperty(grid, "Player", player);
        return grid;
    }

    private static GameStateService BuildSelectedState(bool unlocked)
    {
        var state = new GameStateService { Money = 10_000 };
        if (unlocked) state.TechTree.GetNode(TechTree.SchematixId)!.IsPurchased = true;
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        state.Grid.TryPlace(new AtomProducer((1, 0)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        return state;
    }

    [Test]
    public async Task OpenSchematicDialog_UnlockedSelection_ComputesPreview()
    {
        var state = BuildSelectedState(unlocked: true);
        var grid = CreateGrid(state, new SchematicMarket());
        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 0);

        Invoke(grid, "OpenSchematicDialog");

        Assert.That(Field<bool>(grid, "schematicDialogOpen"), Is.True);
        var preview = Field<SchematicAnalysis>(grid, "schematicPreview");
        Assert.That(preview, Is.Not.Null);
        Assert.That(preview!.ComponentCost, Is.GreaterThan(0));
        Assert.That(preview.InputRequirements, Is.Empty);
        Assert.That(Field<int>(grid, "schematicWidth"), Is.EqualTo(2));
        Assert.That(Field<int>(grid, "schematicHeight"), Is.EqualTo(1));
    }

    [Test]
    public async Task OpenSchematicDialog_LockedTech_DoesNotOpen()
    {
        var state = BuildSelectedState(unlocked: false);
        var grid = CreateGrid(state, new SchematicMarket());
        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 0);

        Invoke(grid, "OpenSchematicDialog");

        Assert.That(Field<bool>(grid, "schematicDialogOpen"), Is.False);
    }

    [Test]
    public async Task ConfirmSchematicCreate_ValidSelection_ListsSchematic()
    {
        var state = BuildSelectedState(unlocked: true);
        var market = new SchematicMarket();
        var grid = CreateGrid(state, market);
        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 0);
        Invoke(grid, "OpenSchematicDialog");
        SetField(grid, "schematicName", "Emitter producer");
        SetField(grid, "schematicPrice", 175d);

        await InvokeTask(grid, "ConfirmSchematicCreate");

        Assert.That(market.Listings, Has.Count.EqualTo(1));
        Assert.That(market.Listings[0].Name, Is.EqualTo("Emitter producer"));
        Assert.That(market.Listings[0].SchematicPrice, Is.EqualTo(175));
        Assert.That(market.Listings[0].SellerId, Is.EqualTo("seller-1"));
        Assert.That(Field<bool>(grid, "schematicDialogOpen"), Is.False);
        Assert.That(Field<string>(grid, "notice"), Does.Contain("listed"));
    }

    [Test]
    public async Task ConfirmSchematicCreate_NegativePrice_ShowsErrorAndDoesNotList()
    {
        var state = BuildSelectedState(unlocked: true);
        var market = new SchematicMarket();
        var grid = CreateGrid(state, market);
        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 0);
        Invoke(grid, "OpenSchematicDialog");
        SetField(grid, "schematicName", "Bad price");
        SetField(grid, "schematicPrice", -5d);

        await InvokeTask(grid, "ConfirmSchematicCreate");

        Assert.That(market.Listings, Is.Empty);
        Assert.That(Field<string>(grid, "schematicError"), Does.Contain("price"));
        Assert.That(Field<bool>(grid, "schematicDialogOpen"), Is.True);
    }
}

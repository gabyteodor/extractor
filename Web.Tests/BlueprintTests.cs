// File: BlueprintTests.cs
// Purpose: Tests for saving, previewing and placing blueprints from the game grid and toolbox.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections;
using System.Reflection;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Components;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class BlueprintTests
{
    private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
    private const BindingFlags AnyInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    private static GameGrid CreateGrid(GameStateService state, BlueprintLibrary library)
    {
        state.Money = 10_000_000;
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddSingleton(library);
        services.AddMediatR(config => config.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        var provider = services.BuildServiceProvider();

        var grid = new GameGrid();
        SetProperty(grid, "GameState", state);
        SetProperty(grid, "Mediator", provider.GetRequiredService<IMediator>());
        SetProperty(grid, "JS", null);
        SetProperty(grid, "Blueprints", library);

        return grid;
    }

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

    [Test]
    public void OpenBlueprintDialog_NoSelection_DoesNotOpen()
    {
        var grid = CreateGrid(new GameStateService(), new BlueprintLibrary());

        Invoke(grid, "OpenBlueprintDialog");

        Assert.That(Field<bool>(grid, "blueprintDialogOpen"), Is.False);
    }

    [Test]
    public async Task OpenBlueprintDialog_SelectedInstance_Opens()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        var grid = CreateGrid(state, new BlueprintLibrary());

        await grid.OnInstanceSelected(true, 0, 0);
        Invoke(grid, "OpenBlueprintDialog");

        Assert.That(Field<bool>(grid, "blueprintDialogOpen"), Is.True);
    }

    [Test]
    public async Task ConfirmBlueprintSave_SelectedEmitter_StoresConfiguredTemplate()
    {
        var state = new GameStateService();
        var emitter = new ElectronEmitter((0, 0));
        emitter.Upgrade();
        emitter.Upgrade();
        state.Grid.TryPlace(emitter);
        var library = new BlueprintLibrary();
        var grid = CreateGrid(state, library);

        await grid.OnInstanceSelected(true, 0, 0);
        Invoke(grid, "OpenBlueprintDialog");
        SetField(grid, "blueprintName", "Emitter x3");
        Invoke(grid, "ConfirmBlueprintSave");

        Assert.That(library.Blueprints, Has.Count.EqualTo(1));
        Assert.That(library.Blueprints[0].Name, Is.EqualTo("Emitter x3"));
        var saved = (ElectronEmitter)library.Blueprints[0].Components[0].Template;
        Assert.That(saved.UpgradeLevel, Is.EqualTo(3));
        Assert.That(Field<bool>(grid, "blueprintDialogOpen"), Is.False);
    }

    [Test]
    public async Task ConfirmBlueprintSave_DuplicateName_KeepsDialogOpenWithError()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        var library = new BlueprintLibrary();
        library.TrySave(new Blueprint("Same", new[] { new BlueprintComponent(new RotatorComponent((0, 0)), 0, 0) }), out _);
        var grid = CreateGrid(state, library);

        await grid.OnInstanceSelected(true, 0, 0);
        Invoke(grid, "OpenBlueprintDialog");
        SetField(grid, "blueprintName", "same");
        Invoke(grid, "ConfirmBlueprintSave");

        Assert.That(Field<string>(grid, "blueprintError"), Does.Contain("already exists"));
        Assert.That(Field<bool>(grid, "blueprintDialogOpen"), Is.True);
        Assert.That(library.Blueprints, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task ConfirmBlueprintSave_EmptyName_ShowsError()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        var library = new BlueprintLibrary();
        var grid = CreateGrid(state, library);

        await grid.OnInstanceSelected(true, 0, 0);
        Invoke(grid, "OpenBlueprintDialog");
        SetField(grid, "blueprintName", "   ");
        Invoke(grid, "ConfirmBlueprintSave");

        Assert.That(Field<string>(grid, "blueprintError"), Is.Not.Null);
        Assert.That(library.Blueprints, Is.Empty);
    }

    [Test]
    public async Task StartBlueprintPreview_ThenPasteAt_PlacesConfiguredComponentsAndConnector()
    {
        var state = new GameStateService();
        var emitter = new ElectronEmitter((0, 0));
        emitter.Upgrade();
        state.Grid.TryPlace(emitter);
        state.Grid.TryPlace(new AtomProducer((1, 0)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        var library = new BlueprintLibrary();
        var grid = CreateGrid(state, library);

        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 1, 0);
        Invoke(grid, "OpenBlueprintDialog");
        SetField(grid, "blueprintName", "Network");
        Invoke(grid, "ConfirmBlueprintSave");
        var blueprint = library.Blueprints[0];
        Assert.That(blueprint.Connectors, Has.Count.EqualTo(1));

        await InvokeTask(grid, "StartBlueprintPreview", blueprint);

        Assert.That(Field<bool>(grid, "pastePreviewActive"), Is.True);
        Assert.That(Field<bool>(grid, "blueprintPreviewActive"), Is.True);

        var placed = await grid.OnPasteAt(5, 5);

        Assert.That(placed, Is.True);
        Assert.That(state.Grid.GetAt(5, 5), Is.InstanceOf<ElectronEmitter>());
        Assert.That(((ElectronEmitter)state.Grid.GetAt(5, 5)!).UpgradeLevel, Is.EqualTo(2));
        Assert.That(state.Grid.GetAt(6, 5), Is.InstanceOf<AtomProducer>());
        Assert.That(state.Connectors, Has.Count.EqualTo(2));
        Assert.That(Field<bool>(grid, "pastePreviewActive"), Is.False);
        Assert.That(Field<bool>(grid, "blueprintPreviewActive"), Is.False);
    }

    [Test]
    public async Task ConfirmBlueprintSave_ThenRotatedPaste_PreservesOutputRoles()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new CompoundNumberFilter((0, 0)) { Mode = "exact", Value = 5 });
        state.Grid.TryPlace(new MatterContainer((2, 0)));
        state.Grid.TryPlace(new MatterContainer((0, 2)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }, 0));
        state.AddConnector(new Connector((0, 0), PortSide.Bottom, (0, 2), PortSide.Top, new[] { (0, 1) }, 1));
        var library = new BlueprintLibrary();
        var grid = CreateGrid(state, library);

        await grid.OnSelectionModeToggled(true);
        await grid.OnAreaSelected(0, 0, 2, 2);
        Invoke(grid, "OpenBlueprintDialog");
        SetField(grid, "blueprintName", "Filter network");
        Invoke(grid, "ConfirmBlueprintSave");

        Assert.That(library.Blueprints, Has.Count.EqualTo(1));
        Assert.That(library.Blueprints[0].Connectors.Select(connector => connector.OutputIndex),
            Is.EqualTo(new[] { 0, 1 }));

        await InvokeTask(grid, "StartBlueprintPreview", library.Blueprints[0]);
        await grid.OnPasteRightClicked();
        var placed = await grid.OnPasteAt(5, 5);

        Assert.That(placed, Is.True);
        Assert.That(state.Connectors, Has.Count.EqualTo(4));
        Assert.That(state.Connectors[2].OutputIndex, Is.EqualTo(0));
        Assert.That(state.Connectors[3].OutputIndex, Is.EqualTo(1));
    }

    [Test]
    public async Task OnPasteRightClicked_BlueprintPreview_RotatesWholeLayout()
    {
        var state = new GameStateService();
        var library = new BlueprintLibrary();
        library.TrySave(new Blueprint(
            "Line",
            new[]
            {
                new BlueprintComponent(new ElectronEmitter((0, 0)), 0, 0),
                new BlueprintComponent(new AtomProducer((0, 0)), 1, 0)
            },
            new[]
            {
                new BlueprintConnector(0, 0, PortSide.Right, 1, 0, PortSide.Left)
            }), out _);
        var grid = CreateGrid(state, library);

        await InvokeTask(grid, "StartBlueprintPreview", library.Blueprints[0]);
        await grid.OnPasteRightClicked();
        var placed = await grid.OnPasteAt(5, 5);

        Assert.That(placed, Is.True);
        Assert.That(state.Grid.GetAt(5, 5), Is.InstanceOf<ElectronEmitter>());
        Assert.That(state.Grid.GetAt(5, 5)!.Rotation, Is.EqualTo(90));
        Assert.That(state.Grid.GetAt(5, 6), Is.InstanceOf<AtomProducer>());
        Assert.That(state.Grid.GetAt(5, 6)!.Rotation, Is.EqualTo(90));
        Assert.That(state.Connectors, Has.Count.EqualTo(1));
        Assert.That(state.Connectors[0].From, Is.EqualTo((5, 5)));
        Assert.That(state.Connectors[0].FromSide, Is.EqualTo(PortSide.Bottom));
        Assert.That(state.Connectors[0].To, Is.EqualTo((5, 6)));
        Assert.That(state.Connectors[0].ToSide, Is.EqualTo(PortSide.Top));

        // The saved blueprint keeps its original orientation.
        Assert.That(library.Blueprints[0].Components[0].Template.Rotation, Is.EqualTo(0));
    }

    [Test]
    public async Task OnPasteRightClicked_PlainPaste_RotatesPreview()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        var grid = CreateGrid(state, new BlueprintLibrary());

        await grid.OnInstanceSelected(true, 0, 0);
        await grid.OnCopySelection();
        await grid.OnStartPaste();
        Assert.That(Field<bool>(grid, "pastePreviewActive"), Is.True);

        await grid.OnPasteRightClicked();
        var pasted = await grid.OnPasteAt(5, 5);

        Assert.That(pasted, Is.True);
        Assert.That(state.Grid.GetAt(5, 5)!.Rotation, Is.EqualTo(90));
    }

    [Test]
    public async Task OnPasteRightClicked_FourTimes_PlacesOriginalLayout()
    {
        var state = new GameStateService();
        var library = new BlueprintLibrary();
        library.TrySave(new Blueprint(
            "L",
            new[]
            {
                new BlueprintComponent(new ElectronEmitter((0, 0)), 0, 0),
                new BlueprintComponent(new AtomProducer((0, 0)), 1, 0),
                new BlueprintComponent(new AtomProducer((0, 0)), 0, 1)
            }), out _);
        var grid = CreateGrid(state, library);

        await InvokeTask(grid, "StartBlueprintPreview", library.Blueprints[0]);
        for (var i = 0; i < 4; i++) await grid.OnPasteRightClicked();
        var placed = await grid.OnPasteAt(5, 5);

        Assert.That(placed, Is.True);
        Assert.That(state.Grid.GetAt(5, 5), Is.InstanceOf<ElectronEmitter>());
        Assert.That(state.Grid.GetAt(6, 5), Is.InstanceOf<AtomProducer>());
        Assert.That(state.Grid.GetAt(5, 6), Is.InstanceOf<AtomProducer>());
    }

    [Test]
    public async Task StartBlueprintPreview_DoesNotReplaceClipboard()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        var library = new BlueprintLibrary();
        library.TrySave(new Blueprint("Saved", new[] { new BlueprintComponent(new RotatorComponent((0, 0)), 0, 0) }), out _);
        var grid = CreateGrid(state, library);

        await grid.OnInstanceSelected(true, 0, 0);
        await grid.OnCopySelection();
        await InvokeTask(grid, "StartBlueprintPreview", library.Blueprints[0]);
        await grid.OnCancelPaste();

        var pasted = await grid.OnPasteAt(7, 7);

        Assert.That(pasted, Is.True);
        Assert.That(state.Grid.GetAt(7, 7), Is.InstanceOf<ElectronEmitter>());
    }

    [Test]
    public void Toolbox_OnInitialized_LoadsSavedBlueprints()
    {
        var library = new BlueprintLibrary();
        library.TrySave(new Blueprint("Saved", new[] { new BlueprintComponent(new ElectronEmitter((0, 0)), 0, 0) }), out _);
        var toolbox = new Toolbox();
        SetProperty(toolbox, "Blueprints", library);

        Invoke(toolbox, "OnInitialized");

        var list = (IEnumerable)typeof(Toolbox).GetField("BlueprintList", PrivateInstance)!.GetValue(toolbox)!;
        Assert.That(list, Has.Exactly(1).Items);
    }

    [Test]
    public async Task Toolbox_SelectBlueprint_RaisesSelectionAndTogglesOff()
    {
        var library = new BlueprintLibrary();
        library.TrySave(new Blueprint("Saved", new[] { new BlueprintComponent(new ElectronEmitter((0, 0)), 0, 0) }), out _);
        var toolbox = new Toolbox();
        SetProperty(toolbox, "Blueprints", library);
        Blueprint? picked = null;
        SetProperty(toolbox, "BlueprintSelected",
            EventCallback.Factory.Create<Blueprint?>(new object(), blueprint => picked = blueprint));

        await InvokeTask(toolbox, "SelectBlueprint", library.Blueprints[0]);
        Assert.That(picked?.Name, Is.EqualTo("Saved"));

        SetProperty(toolbox, "SelectedBlueprintName", "Saved");
        await InvokeTask(toolbox, "SelectBlueprint", library.Blueprints[0]);
        Assert.That(picked, Is.Null);
    }
}

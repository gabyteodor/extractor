// File: GameGrid.razor.cs
// Purpose: Copy/paste support for the factory grid (clipboard, preview and paste dispatch).
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Core;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace ElementalSynthesis.Web.Components;

public partial class GameGrid
{
    private List<CopiedComponent>? copiedComponents;
    private List<CopiedConnector>? copiedConnectors;
    private bool pastePreviewActive;
    private List<CopiedComponent>? placementComponents;
    private List<CopiedConnector>? placementConnectors;
    private bool blueprintPreviewActive;
    private Blueprint? startedBlueprint;
    private Blueprint? previewSource;
    private int previewRotation;
    private bool blueprintDialogOpen;
    private string blueprintName = string.Empty;
    private string? blueprintError;

    private async Task<bool> TryCompletePowerUpTarget(int x, int y)
    {
        var pending = GameState.PendingPowerUpActivation;
        if (pending is null) return false;

        var response = await Mediator.Send(new SelectPowerUpTargetCommand(x, y));
        if (response.Success)
        {
            notice = $"{pending.Item.Name} activated on ({x}, {y})";
            selectedInstance = null;
            await PushInstance();
            await SelectedPositionChanged.InvokeAsync(null);
            await PushComponents();
            SafeStateHasChanged();
            return true;
        }

        notice = response.Error;
        selectedInstance = null;
        await PushInstance();
        SafeStateHasChanged();
        return false;
    }

    private async Task CancelPowerUpTargeting()
    {
        await Mediator.Send(new CancelPowerUpTargetingCommand());
        notice = null;
        SafeStateHasChanged();
    }

    private static string TargetComponentName(string typeId) =>
        ComponentCatalog.Find(typeId)?.Name ?? typeId;

    /// <summary>
    /// Copies the current selection into the clipboard. In selection mode the
    /// selected components and the connectors between them are copied; otherwise
    /// the selected component, or both endpoints and only the selected connector,
    /// even when other connectors join the same components.
    /// Templates are fresh instances: configuration only, no state or contents.
    /// </summary>
    [JSInvokable]
    public async Task OnCopySelection()
    {
        if (!TryCaptureSelection(out var components, out var connectors, out var error))
        {
            notice = error;
            SafeStateHasChanged();
            return;
        }

        await CancelPastePreview();

        copiedComponents = components;
        copiedConnectors = connectors;
        notice = null;
        SafeStateHasChanged();
    }

    /// <summary>
    /// Whether at least one placed component is selected, either individually or
    /// through the area selection.
    /// </summary>
    private bool HasSelectedComponents => selectedInstances.Count > 0 || selectedInstance is not null;

    /// <summary>
    /// Moves the selected component(s) from the grid into inventory. Connectors
    /// attached to moved components are removed permanently. Locked components are
    /// skipped, and nothing moves when the inventory cannot hold every unlocked
    /// component in the selection.
    /// </summary>
    public async Task StoreSelectionInInventory()
    {
        var positions = new List<(int X, int Y)>();
        if (selectionMode && selectedInstances.Count > 0)
        {
            positions.AddRange(selectedInstances);
        }
        else if (selectedInstance is not null)
        {
            positions.Add(selectedInstance.Value);
        }

        if (positions.Count == 0) return;

        var response = await Mediator.Send(new StoreComponentsCommand(positions));
        if (!response.Success)
        {
            notice = response.Error;
            SafeStateHasChanged();
            return;
        }

        selectedInstances.Clear();
        selectedConnectors.Clear();
        selectedInstance = null;
        selectedConnector = null;

        notice = response.SkippedLocked > 0
            ? $"Moved {response.MovedCount} component(s) to inventory; {response.SkippedLocked} locked component(s) stayed on the grid"
            : $"Moved {response.MovedCount} component(s) to inventory";

        await PushComponents();
        await PushConnectors();
        await PushInstance();
        await PushSelectedInstances();
        await PushSelectedConnectors();
        await PushSelectedConnector();
        await SelectedPositionChanged.InvokeAsync(null);
        SafeStateHasChanged();
    }

    /// <summary>
    /// Whether a component, connector or area is selected and can be saved as a blueprint.
    /// </summary>
    private bool HasSavableSelection =>
        selectedInstances.Count > 0 || selectedConnector is not null || selectedInstance is not null;

    /// <summary>
    /// Opens the blueprint name dialog for the current selection.
    /// </summary>
    private void OpenBlueprintDialog()
    {
        if (!HasSavableSelection) return;

        blueprintName = string.Empty;
        blueprintError = null;
        blueprintDialogOpen = true;
        SafeStateHasChanged();
    }

    /// <summary>
    /// Closes the blueprint dialog without saving.
    /// </summary>
    private void CancelBlueprintDialog()
    {
        blueprintDialogOpen = false;
        blueprintName = string.Empty;
        blueprintError = null;
        SafeStateHasChanged();
    }

    /// <summary>
    /// Saves the current selection as a named blueprint.
    /// </summary>
    private void ConfirmBlueprintSave()
    {
        var name = blueprintName.Trim();
        if (name.Length == 0)
        {
            blueprintError = "Enter a name for the blueprint.";
            return;
        }

        if (!TryCaptureSelection(out var components, out var connectors, out var error))
        {
            blueprintError = error;
            return;
        }

        var blueprint = new Blueprint(
            name,
            components.Select(component =>
                new BlueprintComponent(component.Template, component.OffsetX, component.OffsetY)).ToArray(),
            connectors.Select(connector => new BlueprintConnector(
                connector.FromOffsetX, connector.FromOffsetY, connector.FromSide,
                connector.ToOffsetX, connector.ToOffsetY, connector.ToSide,
                connector.Cells, connector.OutputIndex)).ToArray());

        if (!Blueprints.TrySave(blueprint, out var saveError))
        {
            blueprintError = saveError;
            return;
        }

        blueprintDialogOpen = false;
        blueprintName = string.Empty;
        blueprintError = null;
        notice = $"Blueprint '{name}' saved";
        SafeStateHasChanged();
    }

    private void OnBlueprintNameKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Enter") ConfirmBlueprintSave();
        else if (args.Key == "Escape") CancelBlueprintDialog();
    }

    /// <summary>
    /// Captures the current selection as fresh component templates and the
    /// connectors whose endpoints are both selected, with offsets from the
    /// selection's top-left corner.
    /// </summary>
    private bool TryCaptureSelection(
        out List<CopiedComponent> components,
        out List<CopiedConnector> connectors,
        out string? error)
    {
        components = new List<CopiedComponent>();
        connectors = new List<CopiedConnector>();
        error = null;

        var positions = new List<(int X, int Y)>();
        if (selectionMode && selectedInstances.Count > 0)
        {
            positions.AddRange(selectedInstances);
        }
        else if (selectedConnector is not null)
        {
            var selection = selectedConnector.Value;
            positions.Add((selection.FromX, selection.FromY));
            positions.Add((selection.ToX, selection.ToY));
        }
        else if (selectedInstance is not null)
        {
            positions.Add(selectedInstance.Value);
        }

        if (positions.Count == 0)
        {
            error = "Select a component, connector or area first";
            return false;
        }

        var originX = positions.Min(position => position.X);
        var originY = positions.Min(position => position.Y);

        foreach (var position in positions)
        {
            var component = GameState.Grid.GetAt(position.X, position.Y);
            if (component is null) continue;
            components.Add(new CopiedComponent(
                ComponentCloner.CreateFreshCopy(component, (0, 0)),
                position.X - originX, position.Y - originY));
        }

        if (components.Count == 0)
        {
            error = "The selection no longer contains placed components";
            return false;
        }

        var positionSet = positions.ToHashSet();
        var connectorSelection = selectionMode ? null : selectedConnector;
        connectors = GameState.Connectors
            .Where(connector => connectorSelection is { } selected
                ? connector.From == (selected.FromX, selected.FromY)
                    && connector.FromSide == (PortSide)selected.FromSide
                    && connector.To == (selected.ToX, selected.ToY)
                    && connector.ToSide == (PortSide)selected.ToSide
                : positionSet.Contains(connector.From) && positionSet.Contains(connector.To))
            .Select(connector => new CopiedConnector(
                connector.From.X - originX, connector.From.Y - originY, connector.FromSide,
                connector.To.X - originX, connector.To.Y - originY, connector.ToSide,
                connector.Cells.Select(cell => (cell.X - originX, cell.Y - originY)).ToArray(),
                connector.OutputIndex))
            .ToList();

        return true;
    }

    /// <summary>
    /// Starts the paste preview: the clipboard follows the pointer and the next
    /// click places it. Cancels any other active mode first.
    /// </summary>
    [JSInvokable]
    public async Task OnStartPaste()
    {
        if (copiedComponents is null || copiedComponents.Count == 0)
        {
            notice = "Clipboard is empty - copy a selection first";
            SafeStateHasChanged();
            return;
        }

        await CancelPastePreview();

        pendingPort = null;
        pendingPortRole = null;
        selectedInstance = null;
        selectedConnector = null;
        selectedInstances.Clear();
        selectedConnectors.Clear();
        selectionMode = false;
        notice = null;
        previewSource = BuildClipboardBlueprint();
        previewRotation = 0;
        pastePreviewActive = true;
        blueprintPreviewActive = false;

        await PushPending();
        await PushInstance();
        await PushSelectedConnector();
        await PushSelectedInstances();
        await PushSelectedConnectors();
        await PushSelectionMode(false);
        await SelectedPositionChanged.InvokeAsync(null);
        await SelectionModeChanged.InvokeAsync(false);
        await SelectedTypeIdChanged.InvokeAsync(null);

        await ApplyPreview();
        SafeStateHasChanged();
    }

    /// <summary>
    /// Starts the placement preview for a saved blueprint: its ghost follows
    /// the pointer and the next click places it. Cancels any other active mode.
    /// </summary>
    /// <param name="blueprint">The blueprint to preview.</param>
    private async Task StartBlueprintPreview(Blueprint blueprint)
    {
        if (blueprint.Components.Count == 0)
        {
            notice = "This blueprint has no components";
            await SelectedBlueprintChanged.InvokeAsync(null);
            SafeStateHasChanged();
            return;
        }

        pendingPort = null;
        pendingPortRole = null;
        selectedInstance = null;
        selectedConnector = null;
        selectedInstances.Clear();
        selectedConnectors.Clear();
        selectionMode = false;
        notice = null;
        previewSource = blueprint;
        previewRotation = 0;
        pastePreviewActive = true;
        blueprintPreviewActive = true;

        await PushPending();
        await PushInstance();
        await PushSelectedConnector();
        await PushSelectedInstances();
        await PushSelectedConnectors();
        await PushSelectionMode(false);
        await SelectedPositionChanged.InvokeAsync(null);
        await SelectionModeChanged.InvokeAsync(false);
        await SelectedTypeIdChanged.InvokeAsync(null);

        await ApplyPreview();
        SafeStateHasChanged();
    }

    /// <summary>
    /// Rebuilds the placement preview from its source (clipboard or blueprint)
    /// at the current rotation and refreshes the canvas ghost.
    /// </summary>
    private async Task ApplyPreview()
    {
        if (previewSource is null) return;

        var rotated = previewSource.RotatedClockwise(previewRotation);
        placementComponents = rotated.Components
            .Select(component => new CopiedComponent(component.Template, component.OffsetX, component.OffsetY))
            .ToList();
        placementConnectors = rotated.Connectors
            .Select(connector => new CopiedConnector(
                connector.FromOffsetX, connector.FromOffsetY, connector.FromSide,
                connector.ToOffsetX, connector.ToOffsetY, connector.ToSide,
                connector.Cells, connector.OutputIndex))
            .ToList();

        if (module is not null)
        {
            await module.InvokeVoidAsync("startPastePreview",
                BuildClipboardPayload(placementComponents, placementConnectors));
        }

        SafeStateHasChanged();
    }

    /// <summary>
    /// Called from the canvas module on right-click during a paste preview;
    /// rotates the whole preview 90° clockwise.
    /// </summary>
    [JSInvokable]
    public async Task OnPasteRightClicked()
    {
        if (!pastePreviewActive) return;

        previewRotation = (previewRotation + 1) % 4;
        await ApplyPreview();
    }

    /// <summary>
    /// Pastes the clipboard with its top-left corner at the clicked cell.
    /// </summary>
    /// <param name="x">Anchor cell column.</param>
    /// <param name="y">Anchor cell row.</param>
    /// <returns>true when the clipboard was pasted.</returns>
    [JSInvokable]
    public async Task<bool> OnPasteAt(int x, int y)
    {
        var components = placementComponents ?? copiedComponents;
        var connectors = placementConnectors ?? copiedConnectors;
        if (components is null || components.Count == 0) return false;

        var command = new PasteComponentsCommand(
            x, y,
            components.Select(component =>
                new ClipboardComponent(component.Template, component.OffsetX, component.OffsetY)).ToArray(),
            (connectors ?? new List<CopiedConnector>())
                .Select(connector => new ClipboardConnector(
                    connector.FromOffsetX, connector.FromOffsetY, connector.FromSide,
                    connector.ToOffsetX, connector.ToOffsetY, connector.ToSide,
                    connector.OutputIndex))
                .ToArray());

        var response = await Mediator.Send(command);
        if (response.Success)
        {
            notice = null;
            var wasBlueprint = blueprintPreviewActive;
            pastePreviewActive = false;
            blueprintPreviewActive = false;
            placementComponents = null;
            placementConnectors = null;
            previewSource = null;
            previewRotation = 0;
            if (module is not null) await module.InvokeVoidAsync("endPastePreview");
            await PushComponents();
            await PushConnectors();
            if (wasBlueprint) await SelectedBlueprintChanged.InvokeAsync(null);
        }
        else
        {
            notice = response.Error;
        }

        SafeStateHasChanged();
        return response.Success;
    }

    /// <summary>
    /// Cancels the paste preview without placing anything.
    /// </summary>
    [JSInvokable]
    public async Task OnCancelPaste()
    {
        await CancelPastePreview();
        SafeStateHasChanged();
    }

    private async Task CancelPastePreview()
    {
        var wasBlueprint = blueprintPreviewActive;
        placementComponents = null;
        placementConnectors = null;
        previewSource = null;
        previewRotation = 0;
        blueprintPreviewActive = false;

        if (pastePreviewActive)
        {
            pastePreviewActive = false;
            if (module is not null) await module.InvokeVoidAsync("endPastePreview");
        }

        if (wasBlueprint) await SelectedBlueprintChanged.InvokeAsync(null);
    }

    /// <summary>
    /// Wraps the clipboard in the blueprint shape so paste and blueprint
    /// previews share the same rotation logic.
    /// </summary>
    private Blueprint BuildClipboardBlueprint() =>
        new("Clipboard",
            (copiedComponents ?? new List<CopiedComponent>())
                .Select(component => new BlueprintComponent(component.Template, component.OffsetX, component.OffsetY))
                .ToArray(),
            (copiedConnectors ?? new List<CopiedConnector>())
                .Select(connector => new BlueprintConnector(
                    connector.FromOffsetX, connector.FromOffsetY, connector.FromSide,
                    connector.ToOffsetX, connector.ToOffsetY, connector.ToSide,
                    connector.Cells, connector.OutputIndex))
                .ToArray());

    private object BuildClipboardPayload(
        List<CopiedComponent>? components, List<CopiedConnector>? connectors)
    {
        var componentPayload = (components ?? new List<CopiedComponent>())
            .Select(component => new
            {
                dx = component.OffsetX,
                dy = component.OffsetY,
                typeId = component.Template.TypeId,
                icon = ComponentCatalog.Find(component.Template.TypeId)?.Icon ?? "?"
            })
            .ToArray();

        var connectorPayload = (connectors ?? new List<CopiedConnector>())
            .Select(connector => new
            {
                from = new { dx = connector.FromOffsetX, dy = connector.FromOffsetY, side = (int)connector.FromSide },
                to = new { dx = connector.ToOffsetX, dy = connector.ToOffsetY, side = (int)connector.ToSide },
                cells = connector.Cells.Select(cell => new { dx = cell.X, dy = cell.Y }).ToArray()
            })
            .ToArray();

        return new { components = componentPayload, connectors = connectorPayload };
    }

    private sealed record CopiedComponent(Component Template, int OffsetX, int OffsetY);

    private sealed record CopiedConnector(
        int FromOffsetX, int FromOffsetY, PortSide FromSide,
        int ToOffsetX, int ToOffsetY, PortSide ToSide,
        IReadOnlyList<(int X, int Y)> Cells,
        int OutputIndex);
}

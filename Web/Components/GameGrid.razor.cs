// File: GameGrid.razor.cs
// Purpose: Copy/paste support for the factory grid (clipboard, preview and paste dispatch).
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Core;
using Microsoft.JSInterop;

namespace ElementalSynthesis.Web.Components;

public partial class GameGrid
{
    private List<CopiedComponent>? copiedComponents;
    private List<CopiedConnector>? copiedConnectors;
    private bool pastePreviewActive;

    /// <summary>
    /// Copies the current selection into the clipboard. In selection mode the
    /// selected components and the connectors between them are copied; otherwise
    /// the selected component, or both endpoints of the selected connector.
    /// Templates are fresh instances: configuration only, no state or contents.
    /// </summary>
    [JSInvokable]
    public async Task OnCopySelection()
    {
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
            notice = "Select a component, connector or area before copying";
            SafeStateHasChanged();
            return;
        }

        await CancelPastePreview();

        var originX = positions.Min(position => position.X);
        var originY = positions.Min(position => position.Y);

        copiedComponents = new List<CopiedComponent>();
        foreach (var position in positions)
        {
            var component = GameState.Grid.GetAt(position.X, position.Y);
            if (component is null) continue;
            copiedComponents.Add(new CopiedComponent(
                ComponentCloner.CreateFreshCopy(component, (0, 0)),
                position.X - originX, position.Y - originY));
        }

        if (copiedComponents.Count == 0)
        {
            notice = "The selection no longer contains placed components";
            SafeStateHasChanged();
            return;
        }

        var positionSet = positions.ToHashSet();
        copiedConnectors = GameState.Connectors
            .Where(connector => positionSet.Contains(connector.From) && positionSet.Contains(connector.To))
            .Select(connector => new CopiedConnector(
                connector.From.X - originX, connector.From.Y - originY, connector.FromSide,
                connector.To.X - originX, connector.To.Y - originY, connector.ToSide,
                connector.Cells.Select(cell => (cell.X - originX, cell.Y - originY)).ToArray()))
            .ToList();

        notice = null;
        SafeStateHasChanged();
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

        pendingPort = null;
        pendingPortRole = null;
        selectedInstance = null;
        selectedConnector = null;
        selectedInstances.Clear();
        selectedConnectors.Clear();
        selectionMode = false;
        notice = null;
        pastePreviewActive = true;

        await PushPending();
        await PushInstance();
        await PushSelectedConnector();
        await PushSelectedInstances();
        await PushSelectedConnectors();
        await PushSelectionMode(false);
        await SelectedPositionChanged.InvokeAsync(null);
        await SelectionModeChanged.InvokeAsync(false);
        await SelectedTypeIdChanged.InvokeAsync(null);

        if (module is not null)
        {
            await module.InvokeVoidAsync("startPastePreview", BuildClipboardPayload());
        }

        SafeStateHasChanged();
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
        if (copiedComponents is null || copiedComponents.Count == 0) return false;

        var command = new PasteComponentsCommand(
            x, y,
            copiedComponents.Select(component =>
                new ClipboardComponent(component.Template, component.OffsetX, component.OffsetY)).ToArray(),
            (copiedConnectors ?? new List<CopiedConnector>())
                .Select(connector => new ClipboardConnector(
                    connector.FromOffsetX, connector.FromOffsetY, connector.FromSide,
                    connector.ToOffsetX, connector.ToOffsetY, connector.ToSide))
                .ToArray());

        var response = await Mediator.Send(command);
        if (response.Success)
        {
            notice = null;
            pastePreviewActive = false;
            if (module is not null) await module.InvokeVoidAsync("endPastePreview");
            await PushComponents();
            await PushConnectors();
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
        if (!pastePreviewActive) return;
        pastePreviewActive = false;
        if (module is not null) await module.InvokeVoidAsync("endPastePreview");
    }

    private object BuildClipboardPayload()
    {
        var components = (copiedComponents ?? new List<CopiedComponent>())
            .Select(component => new
            {
                dx = component.OffsetX,
                dy = component.OffsetY,
                typeId = component.Template.TypeId,
                icon = ComponentCatalog.Find(component.Template.TypeId)?.Icon ?? "?"
            })
            .ToArray();

        var connectors = (copiedConnectors ?? new List<CopiedConnector>())
            .Select(connector => new
            {
                from = new { dx = connector.FromOffsetX, dy = connector.FromOffsetY, side = (int)connector.FromSide },
                to = new { dx = connector.ToOffsetX, dy = connector.ToOffsetY, side = (int)connector.ToSide },
                cells = connector.Cells.Select(cell => new { dx = cell.X, dy = cell.Y }).ToArray()
            })
            .ToArray();

        return new { components, connectors };
    }

    private sealed record CopiedComponent(Component Template, int OffsetX, int OffsetY);

    private sealed record CopiedConnector(
        int FromOffsetX, int FromOffsetY, PortSide FromSide,
        int ToOffsetX, int ToOffsetY, PortSide ToSide,
        IReadOnlyList<(int X, int Y)> Cells);
}

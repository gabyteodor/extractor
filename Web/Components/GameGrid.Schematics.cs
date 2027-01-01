// File: GameGrid.Schematics.cs
// Purpose: Create-schematic dialog and market listing dispatch for the grid.
// Spec: Section 10.2 - Create Schematic
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Core;
using Microsoft.AspNetCore.Components.Web;

namespace ElementalSynthesis.Web.Components;

public partial class GameGrid
{
    private bool schematicDialogOpen;
    private string schematicName = string.Empty;
    private double schematicPrice;
    private string? schematicError;
    private List<CopiedComponent>? schematicComponents;
    private List<CopiedConnector>? schematicConnectors;
    private SchematicAnalysis? schematicPreview;
    private int schematicWidth;
    private int schematicHeight;

    /// <summary>
    /// Opens the create-schematic dialog for the current selection. The
    /// selection is analyzed once so the dialog can show its derived cost,
    /// footprint, input requirements and output description.
    /// </summary>
    private void OpenSchematicDialog()
    {
        if (!GameState.HasSchematixUnlocked || !HasSavableSelection) return;
        if (!TryCaptureSelection(out var components, out var connectors, out var error))
        {
            notice = error;
            SafeStateHasChanged();
            return;
        }

        if (!TryBuildSchematicParts(components, connectors,
                out var blueprintComponents, out var blueprintConnections))
        {
            notice = "The selection could not be analyzed as a schematic.";
            SafeStateHasChanged();
            return;
        }

        schematicComponents = components;
        schematicConnectors = connectors;
        schematicPreview = SchematicAnalyzer.Analyze(blueprintComponents, blueprintConnections);
        schematicWidth = blueprintComponents.Max(component => component.OffsetX) + 1;
        schematicHeight = blueprintComponents.Max(component => component.OffsetY) + 1;
        schematicName = string.Empty;
        schematicPrice = 0;
        schematicError = null;
        schematicDialogOpen = true;
        SafeStateHasChanged();
    }

    private void CancelSchematicDialog()
    {
        schematicDialogOpen = false;
        schematicName = string.Empty;
        schematicPrice = 0;
        schematicError = null;
        schematicComponents = null;
        schematicConnectors = null;
        schematicPreview = null;
        SafeStateHasChanged();
    }

    private async Task ConfirmSchematicCreate()
    {
        var name = schematicName.Trim();
        if (name.Length == 0)
        {
            schematicError = "Enter a name for the schematic.";
            return;
        }

        if (!double.IsFinite(schematicPrice) || schematicPrice < 0
            || schematicPrice > Schematic.MaximumPrice)
        {
            schematicError = $"Enter a price from 0 to {Schematic.MaximumPrice:F0}.";
            return;
        }

        if (schematicComponents is null || schematicConnectors is null)
        {
            schematicError = "The selection is no longer available.";
            return;
        }

        if (!TryBuildSchematicParts(schematicComponents, schematicConnectors,
                out var blueprintComponents, out var blueprintConnections))
        {
            schematicError = "The selection could not be analyzed as a schematic.";
            return;
        }

        var response = await Mediator.Send(new CreateSchematicCommand(
            name,
            schematicPrice,
            Player.UserId,
            blueprintComponents,
            blueprintConnections));

        if (!response.Success)
        {
            schematicError = response.Error ?? "The schematic could not be listed.";
            SafeStateHasChanged();
            return;
        }

        schematicDialogOpen = false;
        schematicName = string.Empty;
        schematicPrice = 0;
        schematicError = null;
        schematicComponents = null;
        schematicConnectors = null;
        schematicPreview = null;
        notice = $"Schematic '{name}' listed on the market for {response.Schematic?.SchematicPrice ?? 0:F0} money";
        SafeStateHasChanged();
    }

    private async Task OnSchematicNameKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Enter") await ConfirmSchematicCreate();
        else if (args.Key == "Escape") CancelSchematicDialog();
    }

    private static bool TryBuildSchematicParts(
        List<CopiedComponent> components,
        List<CopiedConnector> connectors,
        out BlueprintComponent[] blueprintComponents,
        out BlueprintConnector[] blueprintConnections)
    {
        blueprintComponents = components
            .Select(component => new BlueprintComponent(
                ComponentCloner.CreateFreshCopy(component.Template, (0, 0)),
                component.OffsetX,
                component.OffsetY))
            .ToArray();
        blueprintConnections = connectors
            .Select(connector => new BlueprintConnector(
                connector.FromOffsetX,
                connector.FromOffsetY,
                connector.FromSide,
                connector.ToOffsetX,
                connector.ToOffsetY,
                connector.ToSide,
                connector.Cells,
                connector.OutputIndex))
            .ToArray();
        return blueprintComponents.Length > 0;
    }
}

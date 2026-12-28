// File: PasteComponentsCommand.cs
// Purpose: MediatR request to paste copied components and connectors onto the grid.
// Spec: Section 14 - user actions dispatched as commands
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// A component copied to the clipboard: a fresh template plus its position
/// relative to the clipboard origin.
/// </summary>
/// <param name="Template">A clean component carrying the copied configuration.</param>
/// <param name="OffsetX">Column offset from the clipboard origin.</param>
/// <param name="OffsetY">Row offset from the clipboard origin.</param>
public record ClipboardComponent(Component Template, int OffsetX, int OffsetY);

/// <summary>
/// A connector copied to the clipboard, with both endpoints as component offsets.
/// </summary>
/// <param name="FromOffsetX">Source column offset.</param>
/// <param name="FromOffsetY">Source row offset.</param>
/// <param name="FromSide">Source port side.</param>
/// <param name="ToOffsetX">Target column offset.</param>
/// <param name="ToOffsetY">Target row offset.</param>
/// <param name="ToSide">Target port side.</param>
/// <param name="OutputIndex">Fixed output role slot, or -1 to allocate the lowest free slot.</param>
public record ClipboardConnector(
    int FromOffsetX, int FromOffsetY, PortSide FromSide,
    int ToOffsetX, int ToOffsetY, PortSide ToSide,
    int OutputIndex = Connector.UnspecifiedOutputIndex);

/// <summary>
/// Command to paste a clipboard at an anchor cell (the clipboard's top-left corner).
/// </summary>
public record PasteComponentsCommand(
    int AnchorX, int AnchorY,
    IReadOnlyList<ClipboardComponent> Components,
    IReadOnlyList<ClipboardConnector> Connectors) : IRequest<PasteComponentsResponse>;

/// <summary>
/// Response for pasting a clipboard.
/// </summary>
public record PasteComponentsResponse(
    bool Success,
    int PastedComponents = 0,
    int PastedConnectors = 0,
    string? Error = null,
    double Cost = 0,
    double RemainingMoney = 0);

/// <summary>
/// Handler for PasteComponentsCommand. Pastes all-or-nothing: every component
/// and connector is recreated, or the grid is left unchanged.
/// </summary>
public class PasteComponentsHandler : IRequestHandler<PasteComponentsCommand, PasteComponentsResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler with the game state it mutates.
    /// </summary>
    /// <param name="gameState">The central game state service.</param>
    public PasteComponentsHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    /// <summary>
    /// Validates every target cell, places fresh component copies, then
    /// re-routes the copied connectors between them. Successful pastes raise Changed once.
    /// </summary>
    /// <param name="request">The paste request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The paste result.</returns>
    public Task<PasteComponentsResponse> Handle(PasteComponentsCommand request, CancellationToken cancellationToken)
    {
        if (request.Components is null || request.Components.Count == 0)
        {
            return Failure("Nothing to paste");
        }

        var targets = new List<((int X, int Y) Position, ClipboardComponent Item)>();
        var seen = new HashSet<(int X, int Y)>();

        foreach (var item in request.Components)
        {
            var position = (X: request.AnchorX + item.OffsetX, Y: request.AnchorY + item.OffsetY);
            if (!seen.Add(position))
            {
                return Failure($"Paste target ({position.X}, {position.Y}) is listed more than once");
            }

            if (_gameState.Grid.IsOccupied(position.X, position.Y))
            {
                return Failure($"Cell ({position.X}, {position.Y}) is already occupied");
            }

            if (_gameState.IsConnectorCell(position.X, position.Y))
            {
                return Failure($"Cell ({position.X}, {position.Y}) is crossed by a connector");
            }

            targets.Add((position, item));
        }

        // Price every pasted instance in order so multiples of the same type
        // increase in cost just like placing them one by one.
        var plannedCosts = new Dictionary<(int X, int Y), double>();
        var instanceCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var totalCost = 0d;
        foreach (var (position, item) in targets)
        {
            var typeId = item.Template.TypeId;
            if (!instanceCounts.TryGetValue(typeId, out var existingCount))
            {
                existingCount = _gameState.GetComponentInstanceCount(typeId);
            }

            var unitCost = ComponentCostCalculator.CalculateCost(typeId, existingCount);
            instanceCounts[typeId] = existingCount + 1;
            plannedCosts[position] = unitCost;
            totalCost += unitCost;
        }

        if (_gameState.Money < totalCost)
        {
            return Failure(
                $"Not enough money. Need {totalCost:F0} to paste; balance is {_gameState.Money:F0}.");
        }

        var placed = new List<Component>();
        foreach (var (position, item) in targets)
        {
            var component = ComponentCloner.CreateFreshCopy(item.Template, position);
            component.PurchasePrice = plannedCosts[position];
            if (!_gameState.Grid.TryPlace(component))
            {
                Rollback(placed, new List<Connector>());
                return Failure($"Cell ({position.X}, {position.Y}) is already occupied");
            }

            placed.Add(component);
        }

        var added = new List<Connector>();
        foreach (var connector in request.Connectors)
        {
            var from = (X: request.AnchorX + connector.FromOffsetX, Y: request.AnchorY + connector.FromOffsetY);
            var to = (X: request.AnchorX + connector.ToOffsetX, Y: request.AnchorY + connector.ToOffsetY);

            if (!ConnectionRules.CanConnect(_gameState.Grid, _gameState.Connectors,
                    from, connector.FromSide, to, connector.ToSide, out var error))
            {
                Rollback(placed, added);
                return Failure(error ?? "The copied connector cannot be recreated");
            }

            var sourceComponent = _gameState.Grid.GetAt(from.X, from.Y);
            if (sourceComponent is null)
            {
                Rollback(placed, added);
                return Failure("The copied connector's source component is missing");
            }

            int outputIndex;
            if (connector.OutputIndex >= 0)
            {
                var slots = ConnectionRules.GetOutputSlots(from, sourceComponent.TypeId, _gameState.Connectors);
                if (connector.OutputIndex >= slots.Length || slots[connector.OutputIndex] is not null)
                {
                    Rollback(placed, added);
                    return Failure($"{sourceComponent.TypeId} output role {connector.OutputIndex} is invalid or already in use");
                }

                outputIndex = connector.OutputIndex;
            }
            else
            {
                outputIndex = ConnectionRules.FindFreeOutputIndex(from, sourceComponent.TypeId, _gameState.Connectors);
                if (outputIndex < 0)
                {
                    Rollback(placed, added);
                    return Failure($"{sourceComponent.TypeId} has no free output role");
                }
            }

            if (!ConnectorRouter.TryRoute(_gameState.Grid, _gameState.Connectors,
                    from, connector.FromSide, to, connector.ToSide, out var cells))
            {
                Rollback(placed, added);
                return Failure("No free route between the copied connector ports");
            }

            var routed = new Connector(from, connector.FromSide, to, connector.ToSide, cells, outputIndex);
            _gameState.AddConnector(routed);
            added.Add(routed);
        }

        // Restores tech-derived capacity and processing time on the new instances.
        _gameState.ApplyPurchasedTechEffects();
        _gameState.Money -= totalCost;
        _gameState.NotifyChanged();
        return Task.FromResult(new PasteComponentsResponse(
            true, placed.Count, added.Count, null, totalCost, _gameState.Money));
    }

    private void Rollback(List<Component> placed, List<Connector> connectors)
    {
        foreach (var connector in connectors)
        {
            _gameState.RemoveConnector(connector);
        }

        foreach (var component in placed)
        {
            _gameState.Grid.RemoveAt(component.Position.X, component.Position.Y);
        }
    }

    private static Task<PasteComponentsResponse> Failure(string error) =>
        Task.FromResult(new PasteComponentsResponse(false, Error: error));
}

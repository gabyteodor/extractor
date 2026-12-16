// File: PlaceComponentCommand.cs
// Purpose: MediatR request to place a component on the grid.
// Spec: Section 14 / M2 - user actions dispatched as commands
// Part of: Elemental Synthesis - Game Specification

using System.Threading;
using System.Threading.Tasks;
using MediatR;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to place a component type at a grid cell.
/// </summary>
public record PlaceComponentCommand(string TypeId, int X, int Y) : IRequest<PlaceComponentResponse>;

/// <summary>
/// Response for placing a component.
/// </summary>
public record PlaceComponentResponse(bool Success, string TypeId, int X, int Y, string? Error = null);

/// <summary>
/// Handler for PlaceComponentCommand.
/// </summary>
public class PlaceComponentHandler : IRequestHandler<PlaceComponentCommand, PlaceComponentResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler with the game state it mutates.
    /// </summary>
    /// <param name="gameState">The central game state service.</param>
    public PlaceComponentHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    /// <summary>
    /// Validates the component type and unlock state, then places it on the grid.
    /// </summary>
    /// <param name="request">The placement request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The placement result.</returns>
    public Task<PlaceComponentResponse> Handle(PlaceComponentCommand request, CancellationToken cancellationToken)
    {
        var entry = ComponentCatalog.Find(request.TypeId);
        if (entry is null)
        {
            return Task.FromResult(new PlaceComponentResponse(false, request.TypeId, request.X, request.Y,
                $"Unknown component type: {request.TypeId}"));
        }

        if (!ComponentCatalog.IsUnlocked(entry, _gameState.TechTree))
        {
            return Task.FromResult(new PlaceComponentResponse(false, request.TypeId, request.X, request.Y,
                $"Component locked: {entry.Name}"));
        }

        if (_gameState.IsConnectorCell(request.X, request.Y))
        {
            return Task.FromResult(new PlaceComponentResponse(false, request.TypeId, request.X, request.Y,
                $"Cell ({request.X}, {request.Y}) is crossed by a connector"));
        }

        var component = new Component(entry.TypeId, tier: 1, (request.X, request.Y), rotation: 0,
            inputs: (entry.Inputs.Top ? 1 : 0, entry.Inputs.Right ? 1 : 0, entry.Inputs.Bottom ? 1 : 0, entry.Inputs.Left ? 1 : 0),
            outputs: (entry.Outputs.Top ? 1 : 0, entry.Outputs.Right ? 1 : 0, entry.Outputs.Bottom ? 1 : 0, entry.Outputs.Left ? 1 : 0),
            maxConnectors: entry.MaxConnectors);

        if (!_gameState.Grid.TryPlace(component))
        {
            return Task.FromResult(new PlaceComponentResponse(false, request.TypeId, request.X, request.Y,
                $"Cell ({request.X}, {request.Y}) is already occupied"));
        }
        return Task.FromResult(new PlaceComponentResponse(true, request.TypeId, request.X, request.Y));
    }
}

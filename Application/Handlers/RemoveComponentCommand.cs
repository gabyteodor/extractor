// File: RemoveComponentCommand.cs
// Purpose: MediatR request to delete a placed component and its connectors.
// Spec: Section 14 - user actions dispatched as commands
// Part of: Elemental Synthesis - Game Specification

using System.Threading;
using System.Threading.Tasks;
using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to delete the component at a grid cell.
/// </summary>
public record RemoveComponentCommand(int X, int Y) : IRequest<RemoveComponentResponse>;

/// <summary>
/// Response for deleting a component.
/// </summary>
public record RemoveComponentResponse(bool Success, string? Error = null, int RemovedConnectors = 0);

/// <summary>
/// Handler for RemoveComponentCommand.
/// </summary>
public class RemoveComponentHandler : IRequestHandler<RemoveComponentCommand, RemoveComponentResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler with the game state it mutates.
    /// </summary>
    /// <param name="gameState">The central game state service.</param>
    public RemoveComponentHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    /// <summary>
    /// Removes the component and every connector attached to it, then raises Changed.
    /// </summary>
    /// <param name="request">The removal request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The removal result.</returns>
    public Task<RemoveComponentResponse> Handle(RemoveComponentCommand request, CancellationToken cancellationToken)
    {
        var component = _gameState.Grid.GetAt(request.X, request.Y);
        if (component is null)
        {
            return Task.FromResult(new RemoveComponentResponse(false, $"No component at ({request.X}, {request.Y})"));
        }

        if (component.IsLocked)
        {
            return Task.FromResult(new RemoveComponentResponse(false, $"Component at ({request.X}, {request.Y}) is locked"));
        }

        _gameState.Grid.RemoveAt(request.X, request.Y);
        _gameState.NotifyComponentRemoved(request.X, request.Y);
        var removed = _gameState.RemoveConnectorsTouching(request.X, request.Y);
        _gameState.NotifyChanged();

        return Task.FromResult(new RemoveComponentResponse(true, null, removed));
    }
}

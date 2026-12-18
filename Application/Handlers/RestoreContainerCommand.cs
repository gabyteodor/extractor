// File: RestoreContainerCommand.cs
// Purpose: Restores an inventory container to the first empty grid cell.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to restore a container from a zero-based inventory slot.
/// </summary>
public record RestoreContainerCommand(int SlotIndex) : IRequest<RestoreContainerResponse>;

/// <summary>
/// Result of restoring a container, including its new grid position.
/// </summary>
public record RestoreContainerResponse(bool Success, int X, int Y, string? Error = null);

/// <summary>
/// Handles inventory-container restoration.
/// </summary>
public class RestoreContainerHandler : IRequestHandler<RestoreContainerCommand, RestoreContainerResponse>
{
    private readonly GameStateService _gameState;

    public RestoreContainerHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    public Task<RestoreContainerResponse> Handle(RestoreContainerCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryRestoreContainer(request.SlotIndex, out var position, out var error);
        return Task.FromResult(new RestoreContainerResponse(success, position.X, position.Y, error));
    }
}

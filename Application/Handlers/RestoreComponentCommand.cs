// File: RestoreComponentCommand.cs
// Purpose: Restores a stored component from the inventory to the grid.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to restore a stored component from a zero-based inventory slot.
/// </summary>
/// <param name="SlotIndex">Zero-based inventory slot.</param>
public record RestoreComponentCommand(int SlotIndex) : IRequest<RestoreComponentResponse>;

/// <summary>
/// Result of restoring a component, including its new grid position and whether
/// its original location was reused.
/// </summary>
/// <param name="Success">Whether the component was restored.</param>
/// <param name="X">Column where the component was restored.</param>
/// <param name="Y">Row where the component was restored.</param>
/// <param name="UsedOriginalLocation">Whether the component returned to its original cell.</param>
/// <param name="OriginalX">Column the component occupied before it was stored.</param>
/// <param name="OriginalY">Row the component occupied before it was stored.</param>
/// <param name="Error">Failure reason, or null on success.</param>
public record RestoreComponentResponse(
    bool Success,
    int X,
    int Y,
    bool UsedOriginalLocation = false,
    int OriginalX = 0,
    int OriginalY = 0,
    string? Error = null);

/// <summary>
/// Handles restoring any stored component to the grid.
/// </summary>
public class RestoreComponentHandler : IRequestHandler<RestoreComponentCommand, RestoreComponentResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler with the game state it mutates.
    /// </summary>
    /// <param name="gameState">The central game state service.</param>
    public RestoreComponentHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    /// <summary>
    /// Restores the component stored in the requested slot.
    /// </summary>
    /// <param name="request">The restore request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The restore result, including the original and actual locations.</returns>
    public Task<RestoreComponentResponse> Handle(RestoreComponentCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryRestoreComponent(
            request.SlotIndex,
            out var position,
            out var originalPosition,
            out var usedOriginalLocation,
            out var error);

        return Task.FromResult(new RestoreComponentResponse(
            success, position.X, position.Y, usedOriginalLocation,
            originalPosition.X, originalPosition.Y, error));
    }
}

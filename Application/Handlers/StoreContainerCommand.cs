// File: StoreContainerCommand.cs
// Purpose: Moves a full grid container into the player's inventory.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to store the full container at a grid position.
/// </summary>
public record StoreContainerCommand(int X, int Y) : IRequest<StoreContainerResponse>;

/// <summary>
/// Result of storing a container, including its zero-based inventory slot.
/// </summary>
public record StoreContainerResponse(bool Success, int SlotIndex, string? Error = null);

/// <summary>
/// Handles full-container inventory storage.
/// </summary>
public class StoreContainerHandler : IRequestHandler<StoreContainerCommand, StoreContainerResponse>
{
    private readonly GameStateService _gameState;

    public StoreContainerHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    public Task<StoreContainerResponse> Handle(StoreContainerCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryStoreContainer((request.X, request.Y), out var slotIndex, out var error);
        return Task.FromResult(new StoreContainerResponse(success, slotIndex, error));
    }
}

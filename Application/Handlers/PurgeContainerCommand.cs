// File: PurgeContainerCommand.cs
// Purpose: Empties container contents without removing the container.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to empty a container stored in a zero-based inventory slot.
/// </summary>
public record PurgeInventoryContainerCommand(int SlotIndex) : IRequest<PurgeContainerResponse>;

/// <summary>
/// Command to empty a container placed on the grid.
/// </summary>
public record PurgeGridContainerCommand(int X, int Y) : IRequest<PurgeContainerResponse>;

/// <summary>
/// Result of a container purge.
/// </summary>
public record PurgeContainerResponse(bool Success, int PurgedCount, string? Error = null);

/// <summary>
/// Handles purging a container stored in inventory.
/// </summary>
public class PurgeInventoryContainerHandler : IRequestHandler<PurgeInventoryContainerCommand, PurgeContainerResponse>
{
    private readonly GameStateService _gameState;

    public PurgeInventoryContainerHandler(GameStateService gameState) => _gameState = gameState;

    public Task<PurgeContainerResponse> Handle(PurgeInventoryContainerCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryPurgeInventoryContainer(request.SlotIndex, out var purged, out var error);
        return Task.FromResult(new PurgeContainerResponse(success, purged, error));
    }
}

/// <summary>
/// Handles purging a container placed on the grid.
/// </summary>
public class PurgeGridContainerHandler : IRequestHandler<PurgeGridContainerCommand, PurgeContainerResponse>
{
    private readonly GameStateService _gameState;

    public PurgeGridContainerHandler(GameStateService gameState) => _gameState = gameState;

    public Task<PurgeContainerResponse> Handle(PurgeGridContainerCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryPurgeGridContainer((request.X, request.Y), out var purged, out var error);
        return Task.FromResult(new PurgeContainerResponse(success, purged, error));
    }
}

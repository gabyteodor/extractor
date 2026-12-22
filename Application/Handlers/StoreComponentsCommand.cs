// File: StoreComponentsCommand.cs
// Purpose: Moves selected grid components into the player's inventory.
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Generic;
using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to move one or more selected components from the grid into inventory.
/// </summary>
/// <param name="Positions">Grid positions of the selected components.</param>
public record StoreComponentsCommand(IReadOnlyList<(int X, int Y)> Positions) : IRequest<StoreComponentsResponse>;

/// <summary>
/// Result of storing selected components.
/// </summary>
/// <param name="Success">Whether at least one component was moved.</param>
/// <param name="MovedCount">Number of components moved to inventory.</param>
/// <param name="SkippedLocked">Number of selected components left on the grid because they are locked.</param>
/// <param name="RemovedConnectors">Number of connectors removed with the moved components.</param>
/// <param name="Error">Failure reason, or null on success.</param>
public record StoreComponentsResponse(
    bool Success, int MovedCount = 0, int SkippedLocked = 0, int RemovedConnectors = 0, string? Error = null);

/// <summary>
/// Handles moving selected components into inventory.
/// </summary>
public class StoreComponentsHandler : IRequestHandler<StoreComponentsCommand, StoreComponentsResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler with the game state it mutates.
    /// </summary>
    /// <param name="gameState">The central game state service.</param>
    public StoreComponentsHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    /// <summary>
    /// Moves the selected unlocked components and drops their connectors.
    /// </summary>
    /// <param name="request">The storage request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The storage result.</returns>
    public Task<StoreComponentsResponse> Handle(StoreComponentsCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryStoreComponents(
            request.Positions,
            out var movedCount,
            out var skippedLocked,
            out var removedConnectors,
            out var error);

        return Task.FromResult(new StoreComponentsResponse(
            success, movedCount, skippedLocked, removedConnectors, error));
    }
}

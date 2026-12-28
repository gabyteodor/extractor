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
/// Response for deleting/selling a component.
/// </summary>
public record RemoveComponentResponse(
    bool Success,
    string? Error = null,
    int RemovedConnectors = 0,
    double MoneyEarned = 0,
    double RemainingMoney = 0);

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
    /// Sells the component, refunding its purchase price and removing every
    /// connector attached to it, then raises Changed.
    /// </summary>
    /// <param name="request">The removal request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The removal result, including the refund.</returns>
    public Task<RemoveComponentResponse> Handle(RemoveComponentCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TrySellGridComponent(
            (request.X, request.Y), out var moneyEarned, out var removed, out var error);
        if (!success)
        {
            return Task.FromResult(new RemoveComponentResponse(false, error, 0, 0, _gameState.Money));
        }

        return Task.FromResult(new RemoveComponentResponse(
            true, null, removed, moneyEarned, _gameState.Money));
    }
}

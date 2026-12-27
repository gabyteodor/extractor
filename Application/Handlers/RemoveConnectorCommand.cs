// File: RemoveConnectorCommand.cs
// Purpose: MediatR request to delete a connector between two ports.
// Spec: Section 5 / Section 14 - connections and user actions
// Part of: Elemental Synthesis - Game Specification

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to delete the connector between two ports.
/// </summary>
public record RemoveConnectorCommand(
    int FromX, int FromY, PortSide FromSide,
    int ToX, int ToY, PortSide ToSide) : IRequest<RemoveConnectorResponse>;

/// <summary>
/// Response for deleting a connector.
/// </summary>
public record RemoveConnectorResponse(bool Success, string? Error = null);

/// <summary>
/// Handler for RemoveConnectorCommand.
/// </summary>
public class RemoveConnectorHandler : IRequestHandler<RemoveConnectorCommand, RemoveConnectorResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler with the game state it mutates.
    /// </summary>
    /// <param name="gameState">The central game state service.</param>
    public RemoveConnectorHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    /// <summary>
    /// Removes the connector matching both endpoints and raises Changed on success.
    /// </summary>
    /// <param name="request">The removal request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The removal result.</returns>
    public Task<RemoveConnectorResponse> Handle(RemoveConnectorCommand request, CancellationToken cancellationToken)
    {
        var from = (X: request.FromX, Y: request.FromY);
        var to = (X: request.ToX, Y: request.ToY);

        var connector = _gameState.Connectors.FirstOrDefault(c =>
            c.From == from && c.FromSide == request.FromSide && c.To == to && c.ToSide == request.ToSide);

        if (connector is null)
        {
            return Task.FromResult(new RemoveConnectorResponse(false, "No connector between the selected ports"));
        }

        _gameState.RemoveConnector(connector);
        _gameState.NotifyChanged();
        return Task.FromResult(new RemoveConnectorResponse(true));
    }
}

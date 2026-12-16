// File: ConnectComponentsCommand.cs
// Purpose: MediatR request to connect two component ports with a routed connector.
// Spec: Section 5 / Section 14 - connections dispatched as commands
// Part of: Elemental Synthesis - Game Specification

using System.Threading;
using System.Threading.Tasks;
using MediatR;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to connect a source port to a target port.
/// </summary>
public record ConnectComponentsCommand(
    int FromX, int FromY, PortSide FromSide,
    int ToX, int ToY, PortSide ToSide) : IRequest<ConnectComponentsResponse>;

/// <summary>
/// Response for connecting two ports.
/// </summary>
public record ConnectComponentsResponse(bool Success, string? Error = null);

/// <summary>
/// Handler for ConnectComponentsCommand.
/// </summary>
public class ConnectComponentsHandler : IRequestHandler<ConnectComponentsCommand, ConnectComponentsResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler with the game state it mutates.
    /// </summary>
    /// <param name="gameState">The central game state service.</param>
    public ConnectComponentsHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    /// <summary>
    /// Validates both endpoints, routes the connector and stores it.
    /// </summary>
    /// <param name="request">The connection request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The connection result.</returns>
    public Task<ConnectComponentsResponse> Handle(ConnectComponentsCommand request, CancellationToken cancellationToken)
    {
        var from = (X: request.FromX, Y: request.FromY);
        var to = (X: request.ToX, Y: request.ToY);

        if (from == to)
        {
            return Task.FromResult(new ConnectComponentsResponse(false, "Cannot connect a component to itself"));
        }

        if (_gameState.Grid.GetAt(from.X, from.Y) is null || _gameState.Grid.GetAt(to.X, to.Y) is null)
        {
            return Task.FromResult(new ConnectComponentsResponse(false, "Both connector endpoints must be placed components"));
        }

        if (!ConnectorRouter.TryRoute(_gameState.Grid, _gameState.Connectors, from, request.FromSide, to, request.ToSide, out var cells))
        {
            return Task.FromResult(new ConnectComponentsResponse(false, "No free route between the selected ports"));
        }

        _gameState.AddConnector(new Connector(from, request.FromSide, to, request.ToSide, cells));
        return Task.FromResult(new ConnectComponentsResponse(true));
    }
}

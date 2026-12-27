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
    /// Validates port direction, payload compatibility and connector limits,
    /// then routes and stores the connector. Successful connections raise Changed.
    /// </summary>
    /// <param name="request">The connection request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The connection result.</returns>
    public Task<ConnectComponentsResponse> Handle(ConnectComponentsCommand request, CancellationToken cancellationToken)
    {
        var from = (X: request.FromX, Y: request.FromY);
        var to = (X: request.ToX, Y: request.ToY);

        if (!ConnectionRules.CanConnect(_gameState.Grid, _gameState.Connectors,
                from, request.FromSide, to, request.ToSide, out var error))
        {
            return Task.FromResult(new ConnectComponentsResponse(false, error));
        }

        if (!ConnectorRouter.TryRoute(_gameState.Grid, _gameState.Connectors, from, request.FromSide, to, request.ToSide, out var cells))
        {
            return Task.FromResult(new ConnectComponentsResponse(false, "No free route between the selected ports"));
        }

        var sourceComponent = _gameState.Grid.GetAt(from.X, from.Y);
        if (sourceComponent is null)
        {
            return Task.FromResult(new ConnectComponentsResponse(false, "Source component is no longer placed"));
        }

        var outputIndex = ConnectionRules.FindFreeOutputIndex(from, sourceComponent.TypeId, _gameState.Connectors);
        if (outputIndex < 0)
        {
            return Task.FromResult(new ConnectComponentsResponse(false, $"{sourceComponent.TypeId} has no free output role"));
        }

        _gameState.AddConnector(new Connector(from, request.FromSide, to, request.ToSide, cells, outputIndex));
        _gameState.NotifyChanged();
        return Task.FromResult(new ConnectComponentsResponse(true));
    }
}

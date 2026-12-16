// File: ConnectComponentsCommand.cs
// Purpose: MediatR request to connect two component ports with a routed connector.
// Spec: Section 5 / Section 14 - connections dispatched as commands
// Part of: Elemental Synthesis - Game Specification

using System.Linq;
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
    /// Counts total connectors touching a component (either end).
    /// </summary>
    /// <param name="x">Component cell column.</param>
    /// <param name="y">Component cell row.</param>
    /// <returns>Number of existing connectors touching the component.</returns>
    private int CountTotalConnectors(int x, int y)
    {
        return _gameState.Connectors.Count(c => c.From == (x, y) || c.To == (x, y));
    }

    /// <summary>
    /// Validates both endpoints, checks connector limits, routes the connector and stores it.
    /// Connectors can attach to any side; the only restrictions are:
    /// no self-connection, both endpoints must exist, MaxConnectors per component,
    /// and routes cannot overlap.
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

        var fromComp = _gameState.Grid.GetAt(from.X, from.Y);
        var toComp = _gameState.Grid.GetAt(to.X, to.Y);

        if (fromComp is null || toComp is null)
        {
            return Task.FromResult(new ConnectComponentsResponse(false, "Both connector endpoints must be placed components"));
        }

        // Total connector limits on both components.
        if (CountTotalConnectors(from.X, from.Y) >= fromComp.MaxConnectors)
        {
            return Task.FromResult(new ConnectComponentsResponse(false,
                $"{fromComp.TypeId} is at its maximum connector limit ({fromComp.MaxConnectors})."));
        }

        if (CountTotalConnectors(to.X, to.Y) >= toComp.MaxConnectors)
        {
            return Task.FromResult(new ConnectComponentsResponse(false,
                $"{toComp.TypeId} is at its maximum connector limit ({toComp.MaxConnectors})."));
        }

        if (!ConnectorRouter.TryRoute(_gameState.Grid, _gameState.Connectors, from, request.FromSide, to, request.ToSide, out var cells))
        {
            return Task.FromResult(new ConnectComponentsResponse(false, "No free route between the selected ports"));
        }

        _gameState.AddConnector(new Connector(from, request.FromSide, to, request.ToSide, cells));
        return Task.FromResult(new ConnectComponentsResponse(true));
    }
}

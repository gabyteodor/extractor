// File: MoveComponentCommand.cs
// Purpose: MediatR request to move a placed component, re-routing its connectors.
// Spec: Section 5 / Section 14 - connections and user actions
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to move a component from one cell to another.
/// </summary>
public record MoveComponentCommand(int FromX, int FromY, int ToX, int ToY) : IRequest<MoveComponentResponse>;

/// <summary>
/// Response for moving a component.
/// </summary>
public record MoveComponentResponse(bool Success, string? Error = null);

/// <summary>
/// Handler for MoveComponentCommand.
/// </summary>
public class MoveComponentHandler : IRequestHandler<MoveComponentCommand, MoveComponentResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler with the game state it mutates.
    /// </summary>
    /// <param name="gameState">The central game state service.</param>
    public MoveComponentHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    /// <summary>
    /// Moves the component and re-routes attached connectors. A move that cannot
    /// preserve every attached connector is blocked instead of severing links.
    /// Successful moves raise Changed once; rejected moves leave the network unchanged.
    /// </summary>
    /// <param name="request">The move request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The move result.</returns>
    public Task<MoveComponentResponse> Handle(MoveComponentCommand request, CancellationToken cancellationToken)
    {
        var from = (X: request.FromX, Y: request.FromY);
        var to = (X: request.ToX, Y: request.ToY);

        var component = _gameState.Grid.GetAt(from.X, from.Y);
        if (component is null)
        {
            return Task.FromResult(new MoveComponentResponse(false, $"No component at ({from.X}, {from.Y})"));
        }

        if (component.IsLocked)
        {
            return Task.FromResult(new MoveComponentResponse(false, $"Component at ({from.X}, {from.Y}) is locked"));
        }

        if (from == to)
        {
            return Task.FromResult(new MoveComponentResponse(true));
        }

        if (_gameState.Grid.IsOccupied(to.X, to.Y))
        {
            return Task.FromResult(new MoveComponentResponse(false, $"Cell ({to.X}, {to.Y}) is already occupied"));
        }

        if (_gameState.IsConnectorCell(to.X, to.Y))
        {
            return Task.FromResult(new MoveComponentResponse(false, $"Cell ({to.X}, {to.Y}) is crossed by a connector"));
        }

        // Free the attached connectors first so their cells can be reused by the re-route.
        var attached = _gameState.Connectors
            .Select((connector, index) => (Connector: connector, Index: index))
            .Where(entry => entry.Connector.From == from || entry.Connector.To == from)
            .ToList();
        foreach (var entry in attached)
        {
            _gameState.RemoveConnector(entry.Connector);
        }

        _gameState.Grid.TryMove(from, to);

        // Greedy routing can fail on order alone; try every order (at most 4 ports).
        foreach (var order in RouteOrders(attached.Count))
        {
            var routed = new List<(int OriginalIndex, Connector Connector)>();
            var complete = true;

            foreach (var index in order)
            {
                var entry = attached[index];
                var connector = entry.Connector;
                var newFrom = connector.From == from ? to : connector.From;
                var newTo = connector.To == from ? to : connector.To;

                if (!ConnectorRouter.TryRoute(_gameState.Grid, _gameState.Connectors, newFrom, connector.FromSide, newTo, connector.ToSide, out var cells))
                {
                    complete = false;
                    break;
                }

                var rerouted = new Connector(newFrom, connector.FromSide, newTo, connector.ToSide, cells, connector.OutputIndex);
                _gameState.AddConnector(rerouted);
                routed.Add((entry.Index, rerouted));
            }

            if (complete)
            {
                // Reinsert rerouted connectors at their original list positions so
                // moving a component preserves connector creation order.
                foreach (var item in routed)
                {
                    _gameState.RemoveConnector(item.Connector);
                }

                foreach (var item in routed.OrderBy(item => item.OriginalIndex))
                {
                    _gameState.AddConnectorAt(item.OriginalIndex, item.Connector);
                }

                _gameState.NotifyComponentMoved(from, to);
                _gameState.NotifyChanged();
                return Task.FromResult(new MoveComponentResponse(true));
            }

            foreach (var item in routed)
            {
                _gameState.RemoveConnector(item.Connector);
            }
        }

        // No order preserves all links: revert the move and keep the connectors.
        _gameState.Grid.TryMove(to, from);
        foreach (var entry in attached.OrderBy(entry => entry.Index))
        {
            _gameState.AddConnectorAt(entry.Index, entry.Connector);
        }

        return Task.FromResult(new MoveComponentResponse(false,
            $"Move blocked: {attached.Count} connector(s) cannot be re-routed there. Right-click a connector to remove it first."));
    }

    /// <summary>
    /// Yields the natural order first, then every permutation of the indices.
    /// </summary>
    /// <param name="count">The number of attached connectors.</param>
    /// <returns>Index orders to attempt.</returns>
    private static IEnumerable<int[]> RouteOrders(int count)
    {
        var natural = Enumerable.Range(0, count).ToArray();
        yield return natural;

        foreach (var permutation in Permutations(natural))
        {
            if (!permutation.SequenceEqual(natural))
            {
                yield return permutation;
            }
        }
    }

    private static IEnumerable<int[]> Permutations(int[] items)
    {
        if (items.Length <= 1)
        {
            yield return items;
            yield break;
        }

        for (var i = 0; i < items.Length; i++)
        {
            var rest = items.Where((_, index) => index != i).ToArray();
            foreach (var tail in Permutations(rest))
            {
                yield return new[] { items[i] }.Concat(tail).ToArray();
            }
        }
    }
}

// File: ExploreAtlasNodeCommand.cs
// Purpose: MediatR request to explore one atlas node.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to explore the atlas node at a coordinate.
/// </summary>
public record ExploreAtlasNodeCommand(int X, int Y) : IRequest<ExploreAtlasNodeResponse>;

/// <summary>
/// Response for exploring an atlas node.
/// </summary>
public record ExploreAtlasNodeResponse(
    bool Success,
    int X,
    int Y,
    double Cost,
    string? Prize,
    double RemainingMoney,
    string? Error = null);

/// <summary>
/// Handler for ExploreAtlasNodeCommand.
/// </summary>
public class ExploreAtlasNodeHandler : IRequestHandler<ExploreAtlasNodeCommand, ExploreAtlasNodeResponse>
{
    private readonly GameStateService _gameState;

    public ExploreAtlasNodeHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    public Task<ExploreAtlasNodeResponse> Handle(
        ExploreAtlasNodeCommand request,
        CancellationToken cancellationToken)
    {
        var success = _gameState.TryExploreAtlasNode(
            (request.X, request.Y),
            out var cost,
            out var prize,
            out var error);

        return Task.FromResult(new ExploreAtlasNodeResponse(
            success,
            request.X,
            request.Y,
            cost,
            prize?.Describe(),
            _gameState.Money,
            error));
    }
}

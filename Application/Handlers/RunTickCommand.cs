// File: RunTickCommand.cs
// Purpose: MediatR request to advance the actual component network by one tick.
// Part of: Elemental Synthesis - Game Specification

using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to advance the game by one tick.
/// </summary>
public record RunTickCommand(double ElapsedSeconds) : IRequest<RunTickResponse>;

/// <summary>
/// Response for running a game tick.
/// </summary>
public record RunTickResponse(bool Success, int ComponentsProcessed, double ElapsedSeconds);

/// <summary>
/// Advances the current game state's production network.
/// </summary>
public class RunTickHandler : IRequestHandler<RunTickCommand, RunTickResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler.
    /// </summary>
    public RunTickHandler(GameStateService gameState) => _gameState = gameState;

    /// <summary>
    /// Runs a production tick.
    /// </summary>
    public Task<RunTickResponse> Handle(RunTickCommand request, CancellationToken cancellationToken)
    {
        var processed = _gameState.Advance(request.ElapsedSeconds);
        return Task.FromResult(new RunTickResponse(processed > 0, processed, request.ElapsedSeconds));
    }
}

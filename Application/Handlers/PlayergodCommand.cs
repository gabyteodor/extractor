// File: PlayergodCommand.cs
// Purpose: Development-only debug command that maxes the whole tech tree.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Debug command that unlocks and maxes every tech node for free. The Web UI
/// only exposes it in the Development environment.
/// </summary>
public record PlayergodCommand : IRequest<PlayergodResponse>;

/// <summary>
/// Result of the Playergod command.
/// </summary>
public record PlayergodResponse(bool Success, int ChangedNodes);

/// <summary>
/// Handles the Playergod debug command.
/// </summary>
public class PlayergodHandler : IRequestHandler<PlayergodCommand, PlayergodResponse>
{
    private readonly GameStateService _gameState;

    public PlayergodHandler(GameStateService gameState) => _gameState = gameState;

    public Task<PlayergodResponse> Handle(PlayergodCommand request, CancellationToken cancellationToken)
    {
        var changed = _gameState.TechTree.MaxOutAllNodes();
        _gameState.ApplyPurchasedTechEffects();
        return Task.FromResult(new PlayergodResponse(true, changed));
    }
}

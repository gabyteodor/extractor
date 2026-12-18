// File: UpgradeNucleusEnhancerCommand.cs
// Purpose: Upgrades the Nucleus Enhancer level through the application command pipeline.
// Part of: Elemental Synthesis - Game Specification

using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to upgrade the Nucleus Enhancer level.
/// </summary>
public record UpgradeNucleusEnhancerCommand : IRequest<UpgradeNucleusEnhancerResponse>;

/// <summary>
/// Result of upgrading the Nucleus Enhancer.
/// </summary>
public record UpgradeNucleusEnhancerResponse(bool Success, int NewLevel, double RemainingMoney, string? Error = null);

/// <summary>
/// Handles Nucleus Enhancer upgrades.
/// </summary>
public class UpgradeNucleusEnhancerHandler : IRequestHandler<UpgradeNucleusEnhancerCommand, UpgradeNucleusEnhancerResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler.
    /// </summary>
    public UpgradeNucleusEnhancerHandler(GameStateService gameState) => _gameState = gameState;

    /// <summary>
    /// Applies the Nucleus Enhancer upgrade.
    /// </summary>
    public Task<UpgradeNucleusEnhancerResponse> Handle(UpgradeNucleusEnhancerCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryUpgradeNucleusEnhancer(out var error);
        return Task.FromResult(new UpgradeNucleusEnhancerResponse(
            success,
            success ? _gameState.NucleusEnhancerLevel : 0,
            _gameState.Money,
            error));
    }
}

// File: UpgradeElectronEmitterCommand.cs
// Purpose: Upgrades an EE through the application command pipeline.
// Part of: Elemental Synthesis - Game Specification

using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Upgrades the electron emitter at a grid position.
/// </summary>
public record UpgradeElectronEmitterCommand(int X, int Y) : IRequest<UpgradeElectronEmitterResponse>;

/// <summary>
/// The result of an emitter upgrade.
/// </summary>
public record UpgradeElectronEmitterResponse(bool Success, string? Error = null);

/// <summary>
/// Handles electron emitter upgrades.
/// </summary>
public class UpgradeElectronEmitterHandler : IRequestHandler<UpgradeElectronEmitterCommand, UpgradeElectronEmitterResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler.
    /// </summary>
    public UpgradeElectronEmitterHandler(GameStateService gameState) => _gameState = gameState;

    /// <summary>
    /// Applies an emitter upgrade.
    /// </summary>
    public Task<UpgradeElectronEmitterResponse> Handle(UpgradeElectronEmitterCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.UpgradeElectronEmitter((request.X, request.Y));
        return Task.FromResult(new UpgradeElectronEmitterResponse(success,
            success ? null : "The Electron Emitter is missing or already at maximum level."));
    }
}

// File: ConfigureAtomProducerCommand.cs
// Purpose: Legacy command retained for compatibility; AP electron distribution is now automatic.
// Part of: Elemental Synthesis - Game Specification

using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Legacy command for configuring an atom producer's electron recipe.
/// </summary>
public record ConfigureAtomProducerCommand(int X, int Y, int ElectronCount) : IRequest<ConfigureAtomProducerResponse>;

/// <summary>
/// The result of configuring an atom producer.
/// </summary>
public record ConfigureAtomProducerResponse(bool Success, string? Error = null);

/// <summary>
/// Handles the legacy configuration command.
/// </summary>
public class ConfigureAtomProducerHandler : IRequestHandler<ConfigureAtomProducerCommand, ConfigureAtomProducerResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler.
    /// </summary>
    public ConfigureAtomProducerHandler(GameStateService gameState) => _gameState = gameState;

    /// <summary>
    /// Configuration is no longer supported because AP distribution is automatic.
    /// </summary>
    public Task<ConfigureAtomProducerResponse> Handle(ConfigureAtomProducerCommand request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ConfigureAtomProducerResponse(false,
            "Atom producer electron distribution is now automatic."));
    }
}

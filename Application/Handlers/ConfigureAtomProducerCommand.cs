// File: ConfigureAtomProducerCommand.cs
// Purpose: Changes an AP electron recipe through the application command pipeline.
// Part of: Elemental Synthesis - Game Specification

using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Configures the electron count used by an atom producer.
/// </summary>
public record ConfigureAtomProducerCommand(int X, int Y, int ElectronCount) : IRequest<ConfigureAtomProducerResponse>;

/// <summary>
/// The result of configuring an atom producer.
/// </summary>
public record ConfigureAtomProducerResponse(bool Success, string? Error = null);

/// <summary>
/// Handles atom producer recipe configuration.
/// </summary>
public class ConfigureAtomProducerHandler : IRequestHandler<ConfigureAtomProducerCommand, ConfigureAtomProducerResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler.
    /// </summary>
    public ConfigureAtomProducerHandler(GameStateService gameState) => _gameState = gameState;

    /// <summary>
    /// Applies the requested electron count.
    /// </summary>
    public Task<ConfigureAtomProducerResponse> Handle(ConfigureAtomProducerCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.ConfigureAtomProducer((request.X, request.Y), request.ElectronCount);
        return Task.FromResult(new ConfigureAtomProducerResponse(success,
            success ? null : "The connected Electron Emitter does not support that atom charge."));
    }
}

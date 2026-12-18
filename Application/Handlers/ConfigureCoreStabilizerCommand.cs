// File: ConfigureCoreStabilizerCommand.cs
// Purpose: Configures a Core Stabilizer's nucleus number through the application command pipeline.
// Part of: Elemental Synthesis - Game Specification

using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to configure a Core Stabilizer's nucleus number.
/// </summary>
public record ConfigureCoreStabilizerCommand(int X, int Y, int NucleusNumber) : IRequest<ConfigureCoreStabilizerResponse>;

/// <summary>
/// Result of configuring a Core Stabilizer.
/// </summary>
public record ConfigureCoreStabilizerResponse(bool Success, int NucleusNumber, string? Error = null);

/// <summary>
/// Handles Core Stabilizer configuration.
/// </summary>
public class ConfigureCoreStabilizerHandler : IRequestHandler<ConfigureCoreStabilizerCommand, ConfigureCoreStabilizerResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler.
    /// </summary>
    public ConfigureCoreStabilizerHandler(GameStateService gameState) => _gameState = gameState;

    /// <summary>
    /// Applies the nucleus number configuration.
    /// </summary>
    public Task<ConfigureCoreStabilizerResponse> Handle(ConfigureCoreStabilizerCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryConfigureCoreStabilizer((request.X, request.Y), request.NucleusNumber, out var error);
        return Task.FromResult(new ConfigureCoreStabilizerResponse(
            success,
            success ? request.NucleusNumber : 0,
            error));
    }
}

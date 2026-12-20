// File: ConfigureCoreStabilizerOutputSideCommand.cs
// Purpose: Moves a Core Stabilizer's single output port through the application command pipeline.
// Part of: Elemental Synthesis - Game Specification

using MediatR;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to move a Core Stabilizer's output to a different side.
/// </summary>
public record ConfigureCoreStabilizerOutputSideCommand(int X, int Y, PortSide Side) : IRequest<ConfigureCoreStabilizerOutputSideResponse>;

/// <summary>
/// Result of moving a Core Stabilizer output.
/// </summary>
public record ConfigureCoreStabilizerOutputSideResponse(bool Success, PortSide Side, string? Error = null);

/// <summary>
/// Handles Core Stabilizer output-side configuration.
/// </summary>
public class ConfigureCoreStabilizerOutputSideHandler
    : IRequestHandler<ConfigureCoreStabilizerOutputSideCommand, ConfigureCoreStabilizerOutputSideResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler.
    /// </summary>
    public ConfigureCoreStabilizerOutputSideHandler(GameStateService gameState) => _gameState = gameState;

    /// <summary>
    /// Applies the output-side configuration.
    /// </summary>
    public Task<ConfigureCoreStabilizerOutputSideResponse> Handle(
        ConfigureCoreStabilizerOutputSideCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryConfigureCoreStabilizerOutputSide(
            (request.X, request.Y), request.Side, out var error);

        return Task.FromResult(new ConfigureCoreStabilizerOutputSideResponse(
            success,
            request.Side,
            error));
    }
}

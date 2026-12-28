// File: PowerUpCommands.cs
// Purpose: MediatR commands for activating and targeting power-ups.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>Command to activate an owned power-up by its index in the owned list.</summary>
public record ActivatePowerUpCommand(int OwnedIndex) : IRequest<ActivatePowerUpResponse>;

/// <summary>Result of activating a power-up; targeted ones need a grid target first.</summary>
public record ActivatePowerUpResponse(bool Success, bool RequiresTarget, string? Error = null);

/// <summary>Handles owned power-up activation.</summary>
public class ActivatePowerUpHandler : IRequestHandler<ActivatePowerUpCommand, ActivatePowerUpResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>Creates the handler.</summary>
    public ActivatePowerUpHandler(GameStateService gameState) => _gameState = gameState;

    /// <inheritdoc />
    public Task<ActivatePowerUpResponse> Handle(ActivatePowerUpCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryActivatePowerUp(
            request.OwnedIndex, out var requiresTarget, out var error);
        return Task.FromResult(new ActivatePowerUpResponse(success, requiresTarget, error));
    }
}

/// <summary>Command to click a component as the target of a pending power-up.</summary>
public record SelectPowerUpTargetCommand(int X, int Y) : IRequest<SelectPowerUpTargetResponse>;

/// <summary>Result of selecting a power-up target.</summary>
public record SelectPowerUpTargetResponse(bool Success, string? Error = null);

/// <summary>Handles power-up target selection.</summary>
public class SelectPowerUpTargetHandler : IRequestHandler<SelectPowerUpTargetCommand, SelectPowerUpTargetResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>Creates the handler.</summary>
    public SelectPowerUpTargetHandler(GameStateService gameState) => _gameState = gameState;

    /// <inheritdoc />
    public Task<SelectPowerUpTargetResponse> Handle(SelectPowerUpTargetCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TrySelectPowerUpTarget(request.X, request.Y, out var error);
        return Task.FromResult(new SelectPowerUpTargetResponse(success, error));
    }
}

/// <summary>Command to cancel a pending targeted power-up activation.</summary>
public record CancelPowerUpTargetingCommand : IRequest<CancelPowerUpTargetingResponse>;

/// <summary>Result of cancelling power-up targeting.</summary>
public record CancelPowerUpTargetingResponse(bool Success);

/// <summary>Handles cancelling power-up target selection.</summary>
public class CancelPowerUpTargetingHandler
    : IRequestHandler<CancelPowerUpTargetingCommand, CancelPowerUpTargetingResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>Creates the handler.</summary>
    public CancelPowerUpTargetingHandler(GameStateService gameState) => _gameState = gameState;

    /// <inheritdoc />
    public Task<CancelPowerUpTargetingResponse> Handle(
        CancelPowerUpTargetingCommand request, CancellationToken cancellationToken)
    {
        _gameState.CancelPendingPowerUpActivation();
        return Task.FromResult(new CancelPowerUpTargetingResponse(true));
    }
}

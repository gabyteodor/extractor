// File: ClaimAchievementCommand.cs
// Purpose: MediatR request to claim an unlocked achievement reward.
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ElementalSynthesis.Application.Services;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to claim the one-time reward of an unlocked achievement.
/// </summary>
/// <param name="AchievementId">Stable achievement identifier.</param>
public record ClaimAchievementCommand(string AchievementId) : IRequest<ClaimAchievementResponse>;

/// <summary>Result of claiming an achievement reward.</summary>
/// <param name="Success">Whether the reward was claimed.</param>
/// <param name="AchievementId">Achievement identifier from the request.</param>
/// <param name="MoneyAwarded">Money credited to the balance.</param>
/// <param name="ComponentsGranted">Component type ids delivered to inventory.</param>
/// <param name="ComponentsQueued">Component type ids queued for a later free inventory slot.</param>
/// <param name="Error">Failure reason, or null on success.</param>
public record ClaimAchievementResponse(
    bool Success,
    string AchievementId,
    double MoneyAwarded = 0,
    IReadOnlyList<string>? ComponentsGranted = null,
    IReadOnlyList<string>? ComponentsQueued = null,
    string? Error = null);

/// <summary>
/// Handles claiming an achievement reward against the player's game state.
/// </summary>
public class ClaimAchievementHandler : IRequestHandler<ClaimAchievementCommand, ClaimAchievementResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>Creates the handler.</summary>
    /// <param name="gameState">The player's game state.</param>
    public ClaimAchievementHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    /// <inheritdoc />
    public Task<ClaimAchievementResponse> Handle(
        ClaimAchievementCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.AchievementId))
        {
            return Task.FromResult(new ClaimAchievementResponse(
                false, request.AchievementId ?? string.Empty, Error: "An achievement is required."));
        }

        if (!_gameState.TryClaimAchievement(
                request.AchievementId,
                out var moneyAwarded,
                out var componentsGranted,
                out var componentsQueued,
                out var error))
        {
            return Task.FromResult(new ClaimAchievementResponse(
                false, request.AchievementId, Error: error));
        }

        return Task.FromResult(new ClaimAchievementResponse(
            true, request.AchievementId, moneyAwarded, componentsGranted, componentsQueued));
    }
}

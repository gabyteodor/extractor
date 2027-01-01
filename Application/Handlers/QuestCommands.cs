// File: QuestCommands.cs
// Purpose: MediatR commands for activating and abandoning quests.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Threading;
using System.Threading.Tasks;
using ElementalSynthesis.Application.Services;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>Command to activate a stored quest.</summary>
/// <param name="QuestId">Stable quest identifier.</param>
public record ActivateQuestCommand(Guid QuestId) : IRequest<ActivateQuestResponse>;

/// <summary>Result of activating a quest.</summary>
/// <param name="Success">Whether the quest is active.</param>
/// <param name="QuestId">Quest identifier from the request.</param>
/// <param name="Error">Failure reason, or null on success.</param>
public record ActivateQuestResponse(bool Success, Guid QuestId, string? Error = null);

/// <summary>Handles activating a stored quest.</summary>
public class ActivateQuestHandler : IRequestHandler<ActivateQuestCommand, ActivateQuestResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>Creates the handler.</summary>
    /// <param name="gameState">The player's game state.</param>
    public ActivateQuestHandler(GameStateService gameState) => _gameState = gameState;

    /// <inheritdoc />
    public Task<ActivateQuestResponse> Handle(
        ActivateQuestCommand request,
        CancellationToken cancellationToken)
    {
        var success = _gameState.TryActivateQuest(request.QuestId, out var error);
        return Task.FromResult(new ActivateQuestResponse(success, request.QuestId, error));
    }
}

/// <summary>Command to abandon a stored or active quest.</summary>
/// <param name="QuestId">Stable quest identifier.</param>
public record AbandonQuestCommand(Guid QuestId) : IRequest<AbandonQuestResponse>;

/// <summary>Result of abandoning a quest.</summary>
/// <param name="Success">Whether the quest was removed.</param>
/// <param name="QuestId">Quest identifier from the request.</param>
/// <param name="Error">Failure reason, or null on success.</param>
public record AbandonQuestResponse(bool Success, Guid QuestId, string? Error = null);

/// <summary>Handles abandoning a quest without reward.</summary>
public class AbandonQuestHandler : IRequestHandler<AbandonQuestCommand, AbandonQuestResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>Creates the handler.</summary>
    /// <param name="gameState">The player's game state.</param>
    public AbandonQuestHandler(GameStateService gameState) => _gameState = gameState;

    /// <inheritdoc />
    public Task<AbandonQuestResponse> Handle(
        AbandonQuestCommand request,
        CancellationToken cancellationToken)
    {
        var success = _gameState.TryAbandonQuest(request.QuestId, out var error);
        return Task.FromResult(new AbandonQuestResponse(success, request.QuestId, error));
    }
}

// File: SellContainerCommand.cs
// Purpose: Sells all matter in an inventory container.
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to sell a container from a zero-based inventory slot.
/// </summary>
public record SellContainerCommand(int SlotIndex) : IRequest<SellContainerResponse>;

/// <summary>
/// Result of selling a container's contents.
/// </summary>
public record SellContainerResponse(
    bool Success,
    double MoneyEarned,
    double RemainingMoney,
    string? Error = null,
    IReadOnlyList<string>? GrantedPowerUps = null);

/// <summary>
/// Handles container-content sales.
/// </summary>
public class SellContainerHandler : IRequestHandler<SellContainerCommand, SellContainerResponse>
{
    private readonly GameStateService _gameState;

    public SellContainerHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    public Task<SellContainerResponse> Handle(SellContainerCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TrySellContainer(
            request.SlotIndex, out var moneyEarned, out var rewards, out var error);
        var granted = rewards.Select(item => item.DisplayName).ToArray();
        return Task.FromResult(new SellContainerResponse(
            success, moneyEarned, _gameState.Money, error, granted.Length == 0 ? null : granted));
    }
}

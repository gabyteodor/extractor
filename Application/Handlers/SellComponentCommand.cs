// File: SellComponentCommand.cs
// Purpose: MediatR request to sell a component stored in inventory for a full refund.
// Spec: Section 9 - Money & Economy
// Part of: Elemental Synthesis - Game Specification

using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to sell the component stored in a zero-based inventory slot.
/// </summary>
/// <param name="SlotIndex">Zero-based inventory slot.</param>
public record SellComponentCommand(int SlotIndex) : IRequest<SellComponentResponse>;

/// <summary>
/// Result of selling a stored component.
/// </summary>
/// <param name="Success">Whether the component was sold.</param>
/// <param name="MoneyEarned">Money credited to the balance.</param>
/// <param name="RemainingMoney">Balance after the sale.</param>
/// <param name="Error">Failure reason, or null on success.</param>
public record SellComponentResponse(
    bool Success,
    double MoneyEarned,
    double RemainingMoney,
    string? Error = null);

/// <summary>
/// Handles selling stored components for a 100% refund.
/// </summary>
public class SellComponentHandler : IRequestHandler<SellComponentCommand, SellComponentResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>
    /// Creates the handler with the game state it mutates.
    /// </summary>
    /// <param name="gameState">The central game state service.</param>
    public SellComponentHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    /// <inheritdoc />
    public Task<SellComponentResponse> Handle(SellComponentCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TrySellInventoryComponent(
            request.SlotIndex, out var moneyEarned, out var error);
        return Task.FromResult(new SellComponentResponse(
            success, moneyEarned, _gameState.Money, error));
    }
}

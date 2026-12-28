// File: SellItemCommand.cs
// Purpose: MediatR request to sell an atom or compound for money.
// Part of: Elemental Synthesis - Game Specification

using System;
using MediatR;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to sell an atom for money.
/// </summary>
public record SellAtomCommand(int NucleusNumber, int Top, int Right, int Bottom, int Left) : IRequest<SellItemResponse>;

/// <summary>
/// Command to sell a compound for money.
/// </summary>
public record SellCompoundCommand(Atom AtomA, Atom AtomB, int BondMultiplier) : IRequest<SellItemResponse>;

/// <summary>
/// Response for selling an item.
/// </summary>
public record SellItemResponse(bool Success, double MoneyEarned, double RemainingMoney, string? Error = null);

/// <summary>
/// Handler for SellAtomCommand.
/// </summary>
public class SellAtomHandler : IRequestHandler<SellAtomCommand, SellItemResponse>
{
    private readonly GameStateService _gameState;

    public SellAtomHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    public async Task<SellItemResponse> Handle(SellAtomCommand request, CancellationToken cancellationToken)
    {
        var atom = new Atom(request.Top, request.Right, request.Bottom, request.Left, request.NucleusNumber);
        var baseMoney = AtomMoneyCalculator.CalculateMoney(atom);
        var moneyEarned = _gameState.CreditSaleProceeds(baseMoney);

        return new SellItemResponse(true, moneyEarned, _gameState.Money);
    }
}

/// <summary>
/// Handler for SellCompoundCommand.
/// </summary>
public class SellCompoundHandler : IRequestHandler<SellCompoundCommand, SellItemResponse>
{
    private readonly GameStateService _gameState;

    public SellCompoundHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    public async Task<SellItemResponse> Handle(SellCompoundCommand request, CancellationToken cancellationToken)
    {
        var baseMoney = AtomMoneyCalculator.CalculateCompoundMoney(request.AtomA, request.AtomB, request.BondMultiplier);
        var moneyEarned = _gameState.CreditSaleProceeds(baseMoney);

        return new SellItemResponse(true, moneyEarned, _gameState.Money);
    }
}

// File: ResearchTechCommand.cs
// Purpose: MediatR request to purchase/unlock a tech tree node.
// Part of: Elemental Synthesis - Game Specification

using System;
using MediatR;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to purchase a tech tree node.
/// </summary>
public record ResearchTechCommand(string NodeId) : IRequest<ResearchTechResponse>;

/// <summary>
/// Response for purchasing a tech node.
/// </summary>
public record ResearchTechResponse(bool Success, string NodeId, double RemainingAtoms, double RemainingMoney, string? Error = null);

/// <summary>
/// Handler for ResearchTechCommand.
/// </summary>
public class ResearchTechHandler : IRequestHandler<ResearchTechCommand, ResearchTechResponse>
{
    private readonly GameStateService _gameState;

    public ResearchTechHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    public async Task<ResearchTechResponse> Handle(ResearchTechCommand request, CancellationToken cancellationToken)
    {
        // Sync game state resources to tech tree before purchase
        _gameState.TechTree.Atoms = _gameState.Atoms;
        _gameState.TechTree.Money = _gameState.Money;

        var node = _gameState.TechTree.GetNode(request.NodeId);
        if (node == null)
        {
            return new ResearchTechResponse(false, request.NodeId, _gameState.TechTree.Atoms, _gameState.TechTree.Money, $"Tech node not found: {request.NodeId}");
        }

        bool purchased = _gameState.TechTree.PurchaseNode(request.NodeId);

        // Sync back the updated resources
        _gameState.Atoms = _gameState.TechTree.Atoms;
        _gameState.Money = _gameState.TechTree.Money;
        if (!purchased)
        {
            if (node.MaxLevel > 0 && node.CurrentLevel >= node.MaxLevel)
            {
                return new ResearchTechResponse(false, request.NodeId, _gameState.TechTree.Atoms, _gameState.TechTree.Money, $"{node.Name} is already at maximum level ({node.MaxLevel})");
            }

            var prereqs = node.Prerequisites;
            foreach (var prereqId in prereqs)
            {
                var prereq = _gameState.TechTree.GetNode(prereqId);
                if (prereq == null || !prereq.IsPurchased)
                {
                    return new ResearchTechResponse(false, request.NodeId, _gameState.TechTree.Atoms, _gameState.TechTree.Money, $"Prerequisite not met: {prereqId}");
                }
            }

            var (costAtoms, costMoney) = TechTree.GetNextPurchaseCost(node);
            if (_gameState.TechTree.Atoms < costAtoms)
            {
                return new ResearchTechResponse(false, request.NodeId, _gameState.TechTree.Atoms, _gameState.TechTree.Money, $"Not enough atoms: {costAtoms:F0} required");
            }

            if (_gameState.TechTree.Money < costMoney)
            {
                return new ResearchTechResponse(false, request.NodeId, _gameState.TechTree.Atoms, _gameState.TechTree.Money, $"Not enough money: {costMoney:F0} required");
            }

            return new ResearchTechResponse(false, request.NodeId, _gameState.TechTree.Atoms, _gameState.TechTree.Money, "Purchase failed for unknown reason");
        }

        _gameState.ApplyPurchasedTechEffects();

        return new ResearchTechResponse(true, request.NodeId, _gameState.TechTree.Atoms, _gameState.TechTree.Money);
    }
}

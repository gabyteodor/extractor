// File: UseSchematicCommand.cs
// Purpose: MediatR request to use an owned schematic.
// Spec: Section 10.2/10.5 - Usage
// Part of: Elemental Synthesis - Game Specification

using System.Threading;
using System.Threading.Tasks;
using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>Command to deploy an owned schematic using components and money.</summary>
public record UseSchematicCommand(string SchematicId) : IRequest<UseSchematicResponse>;

/// <summary>Result of using a schematic.</summary>
public record UseSchematicResponse(
    bool Success,
    string SchematicId,
    int AnchorX = 0,
    int AnchorY = 0,
    int FromInventory = 0,
    int FromGrid = 0,
    double Cost = 0,
    double RemainingMoney = 0,
    string? Error = null);

/// <summary>Handles owned schematic usage.</summary>
public class UseSchematicHandler : IRequestHandler<UseSchematicCommand, UseSchematicResponse>
{
    private readonly GameStateService _gameState;

    /// <summary>Creates the handler.</summary>
    public UseSchematicHandler(GameStateService gameState)
    {
        _gameState = gameState;
    }

    /// <inheritdoc />
    public Task<UseSchematicResponse> Handle(
        UseSchematicCommand request,
        CancellationToken cancellationToken)
    {
        var success = _gameState.TryUseSchematic(
            request.SchematicId,
            out var anchor,
            out var fromInventory,
            out var fromGrid,
            out var cost,
            out var error);

        return Task.FromResult(new UseSchematicResponse(
            success,
            request.SchematicId,
            success ? anchor.X : 0,
            success ? anchor.Y : 0,
            fromInventory,
            fromGrid,
            cost,
            _gameState.Money,
            error));
    }
}

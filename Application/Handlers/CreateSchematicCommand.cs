// File: CreateSchematicCommand.cs
// Purpose: MediatR request to analyze a grid selection and list it on the market.
// Spec: Section 10.2 - Create Schematic / Place on Market
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to create a schematic from a configured selection and list it on the
/// server-wide Schematix market. Listing itself is free; the seller only sets
/// the one-time schematic price.
/// </summary>
public record CreateSchematicCommand(
    string Name,
    double SchematicPrice,
    string SellerId,
    IReadOnlyList<BlueprintComponent> Components,
    IReadOnlyList<BlueprintConnector> Connectors) : IRequest<CreateSchematicResponse>;

/// <summary>Result of creating and listing a schematic.</summary>
public record CreateSchematicResponse(bool Success, Schematic? Schematic = null, string? Error = null);

/// <summary>Handles schematic creation and market listing.</summary>
public class CreateSchematicHandler : IRequestHandler<CreateSchematicCommand, CreateSchematicResponse>
{
    private readonly GameStateService _gameState;
    private readonly SchematicMarket _market;

    /// <summary>Creates the handler.</summary>
    /// <param name="gameState">The seller's game state, used to check the tech unlock.</param>
    /// <param name="market">The shared market.</param>
    public CreateSchematicHandler(GameStateService gameState, SchematicMarket market)
    {
        _gameState = gameState;
        _market = market;
    }

    /// <inheritdoc />
    public Task<CreateSchematicResponse> Handle(
        CreateSchematicCommand request,
        CancellationToken cancellationToken)
    {
        if (!_gameState.HasSchematixUnlocked)
        {
            return Failure("Schematix is locked. Purchase the Schematix Market tech node first.");
        }

        if (request.Components is null || request.Components.Count == 0)
            return Failure("Select at least one placed component first.");

        Schematic schematic;
        try
        {
            schematic = new Schematic(
                request.Name,
                request.Components,
                request.Connectors ?? Array.Empty<BlueprintConnector>(),
                request.SellerId,
                request.SchematicPrice,
                isListed: true);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return Failure(exception.Message);
        }

        if (!_market.TryList(schematic, out var marketError))
            return Failure(marketError ?? "The schematic could not be listed.");

        _gameState.RecordSchematicCreated();
        return Task.FromResult(new CreateSchematicResponse(true, schematic));
    }

    private static Task<CreateSchematicResponse> Failure(string error) =>
        Task.FromResult(new CreateSchematicResponse(false, Error: error));
}

// File: DelistSchematicCommand.cs
// Purpose: MediatR request for a seller to remove a schematic from the market.
// Spec: Section 10.4 - Market flow
// Part of: Elemental Synthesis - Game Specification

using System.Threading;
using System.Threading.Tasks;
using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>Command to remove one of the seller's market listings.</summary>
public record DelistSchematicCommand(string SchematicId, string SellerId) : IRequest<DelistSchematicResponse>;

/// <summary>Result of delisting a schematic.</summary>
public record DelistSchematicResponse(bool Success, string SchematicId, string? Error = null);

/// <summary>Handles market delisting.</summary>
public class DelistSchematicHandler : IRequestHandler<DelistSchematicCommand, DelistSchematicResponse>
{
    private readonly SchematicMarket _market;

    /// <summary>Creates the handler.</summary>
    public DelistSchematicHandler(SchematicMarket market)
    {
        _market = market;
    }

    /// <inheritdoc />
    public Task<DelistSchematicResponse> Handle(
        DelistSchematicCommand request,
        CancellationToken cancellationToken)
    {
        if (!_market.TryDelist(request.SchematicId, request.SellerId, out var error))
            return Task.FromResult(new DelistSchematicResponse(
                false, request.SchematicId, error ?? "The listing could not be removed."));

        return Task.FromResult(new DelistSchematicResponse(true, request.SchematicId));
    }
}

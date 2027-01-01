// File: PurchaseSchematicCommand.cs
// Purpose: MediatR request to purchase a schematic license from the market.
// Spec: Section 10.2/10.4 - Purchase
// Part of: Elemental Synthesis - Game Specification

using System.Threading;
using System.Threading.Tasks;
using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>Command to buy one schematic license for the authenticated buyer.</summary>
public record PurchaseSchematicCommand(string SchematicId, string BuyerId) : IRequest<PurchaseSchematicResponse>;

/// <summary>Result of purchasing a schematic.</summary>
public record PurchaseSchematicResponse(
    bool Success,
    string SchematicId,
    string? SchematicName = null,
    double PricePaid = 0,
    double RemainingMoney = 0,
    string? Error = null);

/// <summary>
/// Charges the buyer once, stores a full copy of the schematic in their save,
/// and queues the seller's payout. No component cost is charged at purchase.
/// </summary>
public class PurchaseSchematicHandler : IRequestHandler<PurchaseSchematicCommand, PurchaseSchematicResponse>
{
    private readonly GameStateService _gameState;
    private readonly SchematicMarket _market;

    /// <summary>Creates the handler.</summary>
    public PurchaseSchematicHandler(GameStateService gameState, SchematicMarket market)
    {
        _gameState = gameState;
        _market = market;
    }

    /// <inheritdoc />
    public Task<PurchaseSchematicResponse> Handle(
        PurchaseSchematicCommand request,
        CancellationToken cancellationToken)
    {
        if (!_gameState.HasSchematixUnlocked)
        {
            return Failure(request.SchematicId,
                "Schematix is locked. Purchase the Schematix Market tech node first.");
        }

        if (!_market.TryPurchase(request.SchematicId, request.BuyerId,
                out var schematic, out var price, out var error) || schematic is null)
        {
            return Failure(request.SchematicId, error ?? "Schematic listing not found.");
        }

        if (!_gameState.TryPurchaseSchematic(schematic, out var purchaseError))
            return Failure(request.SchematicId, purchaseError ?? "The schematic could not be purchased.");

        _market.RecordSale(schematic.SellerId, price);
        return Task.FromResult(new PurchaseSchematicResponse(
            true, schematic.Id, schematic.Name, price, _gameState.Money));
    }

    private static Task<PurchaseSchematicResponse> Failure(string schematicId, string error) =>
        Task.FromResult(new PurchaseSchematicResponse(false, schematicId, Error: error));
}

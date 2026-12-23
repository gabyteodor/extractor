using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

public record UpgradeCompoundEnricherSuccessCommand() : IRequest<UpgradeCompoundEnricherSuccessResponse>;

public record UpgradeCompoundEnricherSuccessResponse(bool Success, int NewLevel, double RemainingMoney, string? Error = null);

public class UpgradeCompoundEnricherSuccessHandler : IRequestHandler<UpgradeCompoundEnricherSuccessCommand, UpgradeCompoundEnricherSuccessResponse>
{
    private readonly GameStateService _gameState;

    public UpgradeCompoundEnricherSuccessHandler(GameStateService gameState) => _gameState = gameState;

    public Task<UpgradeCompoundEnricherSuccessResponse> Handle(UpgradeCompoundEnricherSuccessCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryUpgradeCompoundEnricherSuccess(out var error);
        var newLevel = success ? _gameState.TechTree.GetNode("ce_success")?.CurrentLevel ?? 0 : 0;
        return Task.FromResult(new UpgradeCompoundEnricherSuccessResponse(success, newLevel, _gameState.Money, error));
    }
}

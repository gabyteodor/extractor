using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

public record UpgradeCompoundFilterTimeCommand() : IRequest<UpgradeCompoundFilterTimeResponse>;

public record UpgradeCompoundFilterTimeResponse(bool Success, int NewLevel, double RemainingMoney, string? Error = null);

public class UpgradeCompoundFilterTimeHandler
    : IRequestHandler<UpgradeCompoundFilterTimeCommand, UpgradeCompoundFilterTimeResponse>
{
    private readonly GameStateService _gameState;

    public UpgradeCompoundFilterTimeHandler(GameStateService gameState) => _gameState = gameState;

    public Task<UpgradeCompoundFilterTimeResponse> Handle(
        UpgradeCompoundFilterTimeCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryUpgradeCompoundFilterTime(out var error);
        var newLevel = success ? _gameState.TechTree.GetNode("cf_time_reduction")?.CurrentLevel ?? 0 : 0;
        return Task.FromResult(new UpgradeCompoundFilterTimeResponse(success, newLevel, _gameState.Money, error));
    }
}

using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

public record UpgradeElectronFilterTimeCommand() : IRequest<UpgradeElectronFilterTimeResponse>;

public record UpgradeElectronFilterTimeResponse(bool Success, int NewLevel, double RemainingMoney, string? Error = null);

public class UpgradeElectronFilterTimeHandler : IRequestHandler<UpgradeElectronFilterTimeCommand, UpgradeElectronFilterTimeResponse>
{
    private readonly GameStateService _gameState;

    public UpgradeElectronFilterTimeHandler(GameStateService gameState) => _gameState = gameState;

    public Task<UpgradeElectronFilterTimeResponse> Handle(UpgradeElectronFilterTimeCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryUpgradeElectronFilterTime(out var error);
        var newLevel = success ? _gameState.TechTree.GetNode("ef_time_reduction")?.CurrentLevel ?? 0 : 0;
        return Task.FromResult(new UpgradeElectronFilterTimeResponse(success, newLevel, _gameState.Money, error));
    }
}
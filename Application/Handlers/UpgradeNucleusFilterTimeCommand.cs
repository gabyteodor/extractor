using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

public record UpgradeNucleusFilterTimeCommand() : IRequest<UpgradeNucleusFilterTimeResponse>;

public record UpgradeNucleusFilterTimeResponse(bool Success, int NewLevel, double RemainingMoney, string? Error = null);

public class UpgradeNucleusFilterTimeHandler : IRequestHandler<UpgradeNucleusFilterTimeCommand, UpgradeNucleusFilterTimeResponse>
{
    private readonly GameStateService _gameState;

    public UpgradeNucleusFilterTimeHandler(GameStateService gameState) => _gameState = gameState;

    public Task<UpgradeNucleusFilterTimeResponse> Handle(UpgradeNucleusFilterTimeCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryUpgradeNucleusFilterTime(out var error);
        var newLevel = success ? _gameState.TechTree.GetNode("nf_time_reduction")?.CurrentLevel ?? 0 : 0;
        return Task.FromResult(new UpgradeNucleusFilterTimeResponse(success, newLevel, _gameState.Money, error));
    }
}
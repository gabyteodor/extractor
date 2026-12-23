using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

public record UpgradeAtomColliderTimeCommand() : IRequest<UpgradeAtomColliderTimeResponse>;

public record UpgradeAtomColliderTimeResponse(bool Success, int NewLevel, double RemainingMoney, string? Error = null);

public class UpgradeAtomColliderTimeHandler : IRequestHandler<UpgradeAtomColliderTimeCommand, UpgradeAtomColliderTimeResponse>
{
    private readonly GameStateService _gameState;

    public UpgradeAtomColliderTimeHandler(GameStateService gameState) => _gameState = gameState;

    public Task<UpgradeAtomColliderTimeResponse> Handle(UpgradeAtomColliderTimeCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryUpgradeAtomColliderTime(out var error);
        var newLevel = success ? _gameState.TechTree.GetNode("ac_time_reduction")?.CurrentLevel ?? 0 : 0;
        return Task.FromResult(new UpgradeAtomColliderTimeResponse(success, newLevel, _gameState.Money, error));
    }
}

using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

public record UpgradeAtomAcceleratorTimeCommand() : IRequest<UpgradeAtomAcceleratorTimeResponse>;

public record UpgradeAtomAcceleratorTimeResponse(bool Success, int NewLevel, double RemainingMoney, string? Error = null);

public class UpgradeAtomAcceleratorTimeHandler : IRequestHandler<UpgradeAtomAcceleratorTimeCommand, UpgradeAtomAcceleratorTimeResponse>
{
    private readonly GameStateService _gameState;

    public UpgradeAtomAcceleratorTimeHandler(GameStateService gameState) => _gameState = gameState;

    public Task<UpgradeAtomAcceleratorTimeResponse> Handle(UpgradeAtomAcceleratorTimeCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryUpgradeAtomAcceleratorTime(out var error);
        var newLevel = success ? _gameState.TechTree.GetNode("aa_time_reduction")?.CurrentLevel ?? 0 : 0;
        return Task.FromResult(new UpgradeAtomAcceleratorTimeResponse(success, newLevel, _gameState.Money, error));
    }
}
using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

public record ConfigureElectronFilterCommand(
    int X, int Y,
    string TopMode, int TopValue,
    string RightMode, int RightValue,
    string BottomMode, int BottomValue,
    string LeftMode, int LeftValue) : IRequest<ConfigureElectronFilterResponse>;

public record ConfigureElectronFilterResponse(bool Success, string? Error = null);

public class ConfigureElectronFilterHandler : IRequestHandler<ConfigureElectronFilterCommand, ConfigureElectronFilterResponse>
{
    private readonly GameStateService _gameState;

    public ConfigureElectronFilterHandler(GameStateService gameState) => _gameState = gameState;

    public Task<ConfigureElectronFilterResponse> Handle(ConfigureElectronFilterCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryConfigureElectronFilter(
            (request.X, request.Y),
            request.TopMode, request.TopValue,
            request.RightMode, request.RightValue,
            request.BottomMode, request.BottomValue,
            request.LeftMode, request.LeftValue,
            out var error);
        return Task.FromResult(new ConfigureElectronFilterResponse(success, error));
    }
}
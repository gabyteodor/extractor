using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

public record ConfigureCompoundFilterCommand(int X, int Y, string Mode, int Value)
    : IRequest<ConfigureCompoundFilterResponse>;

public record ConfigureCompoundFilterResponse(bool Success, string? Error = null);

public class ConfigureCompoundFilterHandler
    : IRequestHandler<ConfigureCompoundFilterCommand, ConfigureCompoundFilterResponse>
{
    private readonly GameStateService _gameState;

    public ConfigureCompoundFilterHandler(GameStateService gameState) => _gameState = gameState;

    public Task<ConfigureCompoundFilterResponse> Handle(
        ConfigureCompoundFilterCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryConfigureCompoundFilter(
            (request.X, request.Y), request.Mode, request.Value, out var error);
        return Task.FromResult(new ConfigureCompoundFilterResponse(success, error));
    }
}

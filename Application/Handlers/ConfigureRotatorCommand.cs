using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

public record ConfigureRotatorCommand(int X, int Y, string Direction) : IRequest<ConfigureRotatorResponse>;

public record ConfigureRotatorResponse(bool Success, string? Error = null);

public class ConfigureRotatorHandler : IRequestHandler<ConfigureRotatorCommand, ConfigureRotatorResponse>
{
    private readonly GameStateService _gameState;

    public ConfigureRotatorHandler(GameStateService gameState) => _gameState = gameState;

    public Task<ConfigureRotatorResponse> Handle(ConfigureRotatorCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryConfigureRotator((request.X, request.Y), request.Direction, out var error);
        return Task.FromResult(new ConfigureRotatorResponse(success, error));
    }
}
using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

public record ConfigureCompoundShapeFilterCommand(int X, int Y, int Width, int Height)
    : IRequest<ConfigureCompoundShapeFilterResponse>;

public record ConfigureCompoundShapeFilterResponse(bool Success, string? Error = null);

public class ConfigureCompoundShapeFilterHandler
    : IRequestHandler<ConfigureCompoundShapeFilterCommand, ConfigureCompoundShapeFilterResponse>
{
    private readonly GameStateService _gameState;

    public ConfigureCompoundShapeFilterHandler(GameStateService gameState) => _gameState = gameState;

    public Task<ConfigureCompoundShapeFilterResponse> Handle(
        ConfigureCompoundShapeFilterCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryConfigureCompoundShapeFilter(
            (request.X, request.Y), request.Width, request.Height, out var error);
        return Task.FromResult(new ConfigureCompoundShapeFilterResponse(success, error));
    }
}

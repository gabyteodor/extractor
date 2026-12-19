using MediatR;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Handlers;

public record ConfigureNucleusFilterCommand(int X, int Y, string Mode, int Value) : IRequest<ConfigureNucleusFilterResponse>;

public record ConfigureNucleusFilterResponse(bool Success, string? Error = null);

public class ConfigureNucleusFilterHandler : IRequestHandler<ConfigureNucleusFilterCommand, ConfigureNucleusFilterResponse>
{
    private readonly GameStateService _gameState;

    public ConfigureNucleusFilterHandler(GameStateService gameState) => _gameState = gameState;

    public Task<ConfigureNucleusFilterResponse> Handle(ConfigureNucleusFilterCommand request, CancellationToken cancellationToken)
    {
        var success = _gameState.TryConfigureNucleusFilter((request.X, request.Y), request.Mode, request.Value, out var error);
        return Task.FromResult(new ConfigureNucleusFilterResponse(success, error));
    }
}
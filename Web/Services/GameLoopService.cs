// File: GameLoopService.cs
// Purpose: Advances the shared production network while the web application is running.
// Part of: Elemental Synthesis - Game Specification

using System.Diagnostics;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Hosted five-hertz production loop.
/// </summary>
public class GameLoopService : BackgroundService
{
    private readonly GameStateService _gameState;
    private readonly ILogger<GameLoopService> _logger;

    /// <summary>
    /// Creates the production loop.
    /// </summary>
    public GameLoopService(GameStateService gameState, ILogger<GameLoopService> logger)
    {
        _gameState = gameState;
        _logger = logger;
    }

    /// <summary>
    /// Advances production using real elapsed time.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(200));
        var previous = Stopwatch.GetTimestamp();

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                var current = Stopwatch.GetTimestamp();
                var elapsed = Math.Min(1.0, Stopwatch.GetElapsedTime(previous, current).TotalSeconds);
                previous = current;

                try
                {
                    _gameState.Advance(elapsed);
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Production tick failed.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown.
        }
    }
}

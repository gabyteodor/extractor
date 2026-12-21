// File: GameLoopService.cs
// Purpose: Advances every player's production network while the web application is running.
// Part of: Elemental Synthesis - Game Specification

using System.Diagnostics;

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Hosted five-hertz production loop shared by all per-user game sessions.
/// </summary>
public class GameLoopService : BackgroundService
{
    private readonly GameSessionManager _sessions;
    private readonly ILogger<GameLoopService> _logger;

    /// <summary>
    /// Creates the production loop.
    /// </summary>
    public GameLoopService(GameSessionManager sessions, ILogger<GameLoopService> logger)
    {
        _sessions = sessions;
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

                foreach (var session in _sessions.Snapshot())
                {
                    try
                    {
                        session.State.Advance(elapsed);
                    }
                    catch (Exception exception)
                    {
                        _logger.LogError(exception, "Production tick failed for user {UserId}.", session.UserId);
                    }
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown.
        }
    }
}

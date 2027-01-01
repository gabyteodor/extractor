// File: GamePersistenceService.cs
// Purpose: Autosaves every player's game and flushes on shutdown.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Periodically writes every per-user game session to the save store and
/// flushes a final time when the server stops gracefully.
/// </summary>
public sealed class GamePersistenceService : BackgroundService
{
    /// <summary>How often sessions are autosaved.</summary>
    public static readonly TimeSpan SaveInterval = TimeSpan.FromSeconds(10);

    private readonly GameSessionManager _sessions;
    private readonly IGameSaveStore _saveStore;
    private readonly GamePersistenceStatus _status;
    private readonly ILogger<GamePersistenceService> _logger;
    private readonly SchematicMarket? _market;

    /// <summary>
    /// Creates the autosave loop.
    /// </summary>
    public GamePersistenceService(
        GameSessionManager sessions,
        IGameSaveStore saveStore,
        GamePersistenceStatus status,
        ILogger<GamePersistenceService> logger,
        SchematicMarket? market = null)
    {
        _sessions = sessions;
        _saveStore = saveStore;
        _status = status;
        _logger = logger;
        _market = market;
    }

    /// <summary>
    /// Saves every session at a fixed interval until the host stops.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(SaveInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                SaveAll();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown; StopAsync does the final flush.
        }
    }

    /// <summary>
    /// Flushes all sessions before the host finishes stopping.
    /// </summary>
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        SaveAll();
        await base.StopAsync(cancellationToken);
    }

    /// <summary>
    /// Saves one session's current snapshot.
    /// </summary>
    /// <returns>true when the snapshot was written.</returns>
    public bool SaveSession(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        var succeeded = false;
        _status.BeginSave(session.UserId);
        try
        {
            if (_market is not null)
            {
                var earnings = _market.ClaimEarnings(session.UserId);
                if (earnings > 0) session.State.CreditSchematicEarnings(earnings);
            }

            var data = session.State.CaptureSave();
            succeeded = _saveStore.Save(session.UserId, data);
            if (!succeeded)
            {
                _logger.LogWarning("The game save for user {UserId} was not written.", session.UserId);
            }

            return succeeded;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Could not capture the game save for user {UserId}.", session.UserId);
            return false;
        }
        finally
        {
            _status.EndSave(session.UserId, succeeded);
        }
    }

    private void SaveAll()
    {
        foreach (var session in _sessions.Snapshot())
        {
            SaveSession(session);
        }
    }
}

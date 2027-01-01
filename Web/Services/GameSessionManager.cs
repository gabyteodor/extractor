// File: GameSessionManager.cs
// Purpose: Keeps one isolated game state per player on this server.
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Concurrent;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Owns the per-user game states. Every account gets its own
/// <see cref="GameStateService"/>; the shared production loop advances all of them.
/// A session is restored from the player's save the first time it is requested.
/// </summary>
public sealed class GameSessionManager
{
    /// <summary>
    /// Money a brand-new player starts with.
    /// </summary>
    public const double StartingMoney = 10000;

    private readonly ConcurrentDictionary<string, GameStateService> _sessions =
        new(StringComparer.Ordinal);
    private readonly IGameSaveStore _saveStore;
    private readonly GamePersistenceStatus _status;
    private readonly WinCondition? _winCondition;
    private readonly SchematicMarket? _market;

    /// <summary>
    /// Creates the manager.
    /// </summary>
    public GameSessionManager(IGameSaveStore saveStore, GamePersistenceStatus status,
        WinCondition? winCondition = null, SchematicMarket? market = null)
    {
        _saveStore = saveStore;
        _status = status;
        _winCondition = winCondition;
        _market = market;
    }

    /// <summary>
    /// Gets the game state for a user, restoring their save or creating a new
    /// starter game on first access.
    /// </summary>
    public GameStateService GetOrCreate(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var state = _sessions.GetOrAdd(userId, id =>
        {
            _status.BeginLoad(id);
            try
            {
                var created = new GameStateService(winCondition: _winCondition);
                var save = _saveStore.Load(id);
                if (save is not null && created.TryRestoreSave(save))
                {
                    _status.EndLoad(id, save.SavedAt);
                    return created;
                }

                created.InitializeStarterNetwork();
                created.Money = StartingMoney;
                _status.EndLoad(id, null);
                return created;
            }
            catch
            {
                _status.EndLoad(id, null);
                throw;
            }
        });

        CreditPendingMarketEarnings(userId, state);
        return state;
    }

    /// <summary>
    /// Credits any Schematix sale proceeds that arrived while the seller was
    /// offline or not yet loaded.
    /// </summary>
    /// <param name="userId">Seller identity.</param>
    /// <param name="state">The seller's live game state.</param>
    public void CreditPendingMarketEarnings(string userId, GameStateService state)
    {
        if (_market is null) return;
        var amount = _market.ClaimEarnings(userId);
        if (amount > 0) state.CreditSchematicEarnings(amount);
    }

    /// <summary>
    /// Gets a user's game state if it has already been created.
    /// </summary>
    public bool TryGet(string userId, out GameStateService? state) =>
        _sessions.TryGetValue(userId, out state);

    /// <summary>
    /// A point-in-time snapshot of every game session, for the production loop.
    /// </summary>
    public IReadOnlyList<GameSession> Snapshot() =>
        _sessions.Select(entry => new GameSession(entry.Key, entry.Value)).ToArray();

    /// <summary>
    /// The number of game states currently held in memory.
    /// </summary>
    public int Count => _sessions.Count;
}

/// <summary>
/// One player's game state, tagged with its owner.
/// </summary>
public sealed record GameSession(string UserId, GameStateService State);

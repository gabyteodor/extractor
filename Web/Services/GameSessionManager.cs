// File: GameSessionManager.cs
// Purpose: Keeps one isolated game state per player on this server.
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Concurrent;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Owns the per-user game states. Every account gets its own
/// <see cref="GameStateService"/>; the shared production loop advances all of them.
/// </summary>
public sealed class GameSessionManager
{
    /// <summary>
    /// Money a newly created player starts with.
    /// </summary>
    public const double StartingMoney = 10000;

    private readonly ConcurrentDictionary<string, GameStateService> _sessions =
        new(StringComparer.Ordinal);

    /// <summary>
    /// Gets the game state for a user, creating it on first access.
    /// </summary>
    public GameStateService GetOrCreate(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return _sessions.GetOrAdd(userId, _ =>
            new GameStateService(includeStarterNetwork: true) { Money = StartingMoney });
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

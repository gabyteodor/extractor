// File: UserSessionRegistry.cs
// Purpose: Enforces one active game instance per user across all circuits.
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Tracks which circuit is currently active for each user. When a user opens a
/// second connection, the newest circuit wins and the previous one is notified
/// so it can leave the game.
/// </summary>
public sealed class UserSessionRegistry
{
    private readonly object _gate = new();
    private readonly Dictionary<string, ActiveSession> _sessions = new(StringComparer.Ordinal);
    private readonly ILogger<UserSessionRegistry> _logger;

    /// <summary>
    /// Creates the registry.
    /// </summary>
    public UserSessionRegistry(ILogger<UserSessionRegistry> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Registers a circuit as the user's active instance. Any previous circuit
    /// for the same user is superseded.
    /// </summary>
    /// <param name="userId">The Identity user id.</param>
    /// <param name="circuitId">The Blazor circuit id.</param>
    /// <param name="onSuperseded">Called when a newer circuit takes over.</param>
    /// <returns>true when an older circuit was superseded.</returns>
    public async Task<bool> RegisterAsync(string userId, string circuitId, Func<Task> onSuperseded)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(circuitId);
        ArgumentNullException.ThrowIfNull(onSuperseded);

        ActiveSession? previous;
        lock (_gate)
        {
            _sessions.TryGetValue(userId, out previous);
            _sessions[userId] = new ActiveSession(circuitId, onSuperseded);
        }

        if (previous is null || string.Equals(previous.CircuitId, circuitId, StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            await previous.OnSuperseded();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception,
                "Could not notify superseded circuit {CircuitId} for user {UserId}.",
                previous.CircuitId, userId);
        }

        return true;
    }

    /// <summary>
    /// Removes a circuit from the registry, but only when it is still the
    /// active one for that user. Closing a superseded circuit must not remove
    /// the newer session.
    /// </summary>
    /// <returns>true when the circuit was the active session and was removed.</returns>
    public bool Unregister(string userId, string circuitId)
    {
        lock (_gate)
        {
            if (_sessions.TryGetValue(userId, out var current) &&
                string.Equals(current.CircuitId, circuitId, StringComparison.Ordinal))
            {
                return _sessions.Remove(userId);
            }

            return false;
        }
    }

    /// <summary>
    /// Whether the given circuit is the active instance for the user.
    /// </summary>
    public bool IsActive(string userId, string circuitId)
    {
        lock (_gate)
        {
            return _sessions.TryGetValue(userId, out var current) &&
                   string.Equals(current.CircuitId, circuitId, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The number of users with an active instance.
    /// </summary>
    public int ActiveCount
    {
        get
        {
            lock (_gate) return _sessions.Count;
        }
    }

    private sealed record ActiveSession(string CircuitId, Func<Task> OnSuperseded);
}

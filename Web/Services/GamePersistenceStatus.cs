// File: GamePersistenceStatus.cs
// Purpose: Tracks saving and loading progress per user for the UI.
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// A point-in-time persistence status for one player.
/// </summary>
public sealed record PlayerSaveStatus(
    DateTimeOffset? LastSavedAt,
    DateTimeOffset? LastLoadedAt,
    bool IsSaving,
    bool IsLoading)
{
    /// <summary>Whether a save or load is currently running.</summary>
    public bool IsBusy => IsSaving || IsLoading;
}

/// <summary>
/// Shared, thread-safe save/load status for every player. Background work
/// updates it; Blazor components subscribe to <see cref="Changed"/>.
/// </summary>
public sealed class GamePersistenceStatus
{
    private readonly object _gate = new();
    private readonly Dictionary<string, PlayerSaveStatus> _statuses = new(StringComparer.Ordinal);

    /// <summary>
    /// Raised with the user id after that user's status changes.
    /// </summary>
    public event EventHandler<string>? Changed;

    /// <summary>
    /// Gets the current status for a user.
    /// </summary>
    public PlayerSaveStatus Get(string userId)
    {
        lock (_gate)
        {
            return _statuses.TryGetValue(userId, out var status)
                ? status
                : new PlayerSaveStatus(null, null, false, false);
        }
    }

    /// <summary>Marks that a load started for a user.</summary>
    public void BeginLoad(string userId) =>
        Update(userId, status => status with { IsLoading = true });

    /// <summary>
    /// Marks that a load finished. The last save time is taken from the loaded
    /// save when one was restored.
    /// </summary>
    public void EndLoad(string userId, DateTimeOffset? lastSavedAt) =>
        Update(userId, status => status with
        {
            IsLoading = false,
            LastLoadedAt = DateTimeOffset.UtcNow,
            LastSavedAt = lastSavedAt ?? status.LastSavedAt
        });

    /// <summary>Marks that a save started for a user.</summary>
    public void BeginSave(string userId) =>
        Update(userId, status => status with { IsSaving = true });

    /// <summary>Marks that a save finished, recording the time on success.</summary>
    public void EndSave(string userId, bool succeeded) =>
        Update(userId, status => status with
        {
            IsSaving = false,
            LastSavedAt = succeeded ? DateTimeOffset.UtcNow : status.LastSavedAt
        });

    private void Update(string userId, Func<PlayerSaveStatus, PlayerSaveStatus> change)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        lock (_gate)
        {
            var current = _statuses.TryGetValue(userId, out var status)
                ? status
                : new PlayerSaveStatus(null, null, false, false);
            _statuses[userId] = change(current);
        }

        Changed?.Invoke(this, userId);
    }
}

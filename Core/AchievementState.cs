// File: AchievementState.cs
// Purpose: Stores unlocked, claimed and in-progress achievement state for one player.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Durable achievement progress for one player. Achievements unlock when their
/// condition is met, stay unlocked, and can be claimed once for their reward.
/// </summary>
public sealed class AchievementState
{
    private readonly HashSet<string> _unlocked = new(StringComparer.Ordinal);
    private readonly HashSet<string> _claimed = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _progress = new(StringComparer.Ordinal);

    /// <summary>Ids of unlocked achievements.</summary>
    public IReadOnlyCollection<string> UnlockedIds => _unlocked.ToArray();

    /// <summary>Ids of claimed achievements.</summary>
    public IReadOnlyCollection<string> ClaimedIds => _claimed.ToArray();

    /// <summary>Whether an achievement is unlocked.</summary>
    /// <param name="id">Achievement identifier.</param>
    public bool IsUnlocked(string? id) =>
        !string.IsNullOrWhiteSpace(id) && _unlocked.Contains(id.Trim());

    /// <summary>Whether an achievement reward has been claimed.</summary>
    /// <param name="id">Achievement identifier.</param>
    public bool IsClaimed(string? id) =>
        !string.IsNullOrWhiteSpace(id) && _claimed.Contains(id.Trim());

    /// <summary>Gets the stored progress toward an achievement.</summary>
    /// <param name="id">Achievement identifier.</param>
    public int GetProgress(string? id) =>
        !string.IsNullOrWhiteSpace(id) && _progress.TryGetValue(id.Trim(), out var progress)
            ? progress
            : 0;

    /// <summary>
    /// Unlocks an achievement without claiming its reward.
    /// </summary>
    /// <param name="id">Achievement identifier.</param>
    /// <returns>true when the achievement transitioned from locked to unlocked.</returns>
    public bool Unlock(string? id)
    {
        var definition = AchievementCatalog.Find(id);
        if (definition is null || _unlocked.Contains(definition.Id)) return false;

        _unlocked.Add(definition.Id);
        _progress[definition.Id] = definition.Target;
        return true;
    }

    /// <summary>
    /// Advances progress toward a multi-event achievement, unlocking it when the
    /// target is reached.
    /// </summary>
    /// <param name="id">Achievement identifier.</param>
    /// <param name="amount">Progress increment.</param>
    /// <returns>true when this call unlocked the achievement.</returns>
    public bool RecordProgress(string? id, int amount = 1)
    {
        var definition = AchievementCatalog.Find(id);
        if (definition is null || _unlocked.Contains(definition.Id)) return false;

        var progress = Math.Max(0, GetProgress(definition.Id)) + Math.Max(0, amount);
        if (progress >= definition.Target)
            return Unlock(definition.Id);

        _progress[definition.Id] = progress;
        return false;
    }

    /// <summary>
    /// Marks a reward as claimed. Only unlocked achievements can be claimed.
    /// </summary>
    /// <param name="id">Achievement identifier.</param>
    /// <returns>true when the reward was not previously claimed.</returns>
    public bool MarkClaimed(string? id)
    {
        var definition = AchievementCatalog.Find(id);
        if (definition is null || !_unlocked.Contains(definition.Id)) return false;
        return _claimed.Add(definition.Id);
    }

    /// <summary>Clears all unlocked, claimed and progress state.</summary>
    public void Clear()
    {
        _unlocked.Clear();
        _claimed.Clear();
        _progress.Clear();
    }

    /// <summary>Captures achievement state for saving.</summary>
    public GameSaveData.AchievementData CaptureData()
    {
        return new GameSaveData.AchievementData
        {
            Unlocked = _unlocked.OrderBy(id => id, StringComparer.Ordinal).ToList(),
            Claimed = _claimed.OrderBy(id => id, StringComparer.Ordinal).ToList(),
            Progress = _progress.ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal)
        };
    }

    /// <summary>
    /// Restores achievement state from a save. Unknown or malformed entries are
    /// skipped; an old save without achievement data starts with everything locked.
    /// </summary>
    /// <param name="data">Saved achievement data, or null for an empty state.</param>
    public void Restore(GameSaveData.AchievementData? data)
    {
        Clear();
        if (data is null) return;

        foreach (var savedId in data.Unlocked ?? new List<string>())
        {
            var definition = AchievementCatalog.Find(savedId);
            if (definition is null) continue;
            _unlocked.Add(definition.Id);
            _progress[definition.Id] = definition.Target;
        }

        foreach (var savedId in data.Claimed ?? new List<string>())
        {
            var definition = AchievementCatalog.Find(savedId);
            if (definition is null || !_unlocked.Contains(definition.Id)) continue;
            _claimed.Add(definition.Id);
        }

        if (data.Progress is null) return;
        foreach (var entry in data.Progress)
        {
            var definition = AchievementCatalog.Find(entry.Key);
            if (definition is null || _unlocked.Contains(definition.Id)) continue;
            _progress[definition.Id] = Math.Clamp(entry.Value, 0, definition.Target - 1);
        }
    }
}

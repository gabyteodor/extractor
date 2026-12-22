// File: IGameSaveStore.cs
// Purpose: Persistence boundary for per-user game saves.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

/// <summary>
/// Stores and retrieves one durable game snapshot per user.
/// </summary>
public interface IGameSaveStore
{
    /// <summary>
    /// Loads the latest snapshot for a user, or null when none exists or it cannot be read.
    /// </summary>
    GameSaveData? Load(string userId);

    /// <summary>
    /// Writes a snapshot for a user.
    /// </summary>
    /// <returns>true when the snapshot was written.</returns>
    bool Save(string userId, GameSaveData data);
}

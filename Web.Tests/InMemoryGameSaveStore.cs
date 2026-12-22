// File: InMemoryGameSaveStore.cs
// Purpose: Test double for the per-user game save store.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Web.Tests;

internal sealed class InMemoryGameSaveStore : IGameSaveStore
{
    public Dictionary<string, GameSaveData> Saves { get; } = new(StringComparer.Ordinal);

    public int SaveCalls { get; private set; }

    public GameSaveData? Load(string userId) => Saves.GetValueOrDefault(userId);

    public bool Save(string userId, GameSaveData data)
    {
        Saves[userId] = data;
        SaveCalls++;
        return true;
    }
}

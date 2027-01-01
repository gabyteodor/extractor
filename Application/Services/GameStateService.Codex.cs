// File: GameStateService.Codex.cs
// Purpose: Per-player Codex of compounds that partially match the win compound.
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

public partial class GameStateService
{
    /// <summary>The player's Codex of partially matching compounds.</summary>
    public Codex Codex { get; } = new();

    /// <summary>Snapshot of the Codex entries for display.</summary>
    public IReadOnlyList<CodexEntry> GetCodexEntries()
    {
        lock (_syncRoot) return Codex.Entries.ToArray();
    }
}

// File: QuestInventory.cs
// Purpose: Stores unactivated quests and up to three active quests for one player.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// The player's quest inventory. Unactivated quests are stored without a limit;
/// at most <see cref="MaxActiveQuests"/> can be active at a time.
/// </summary>
public sealed class QuestInventory
{
    /// <summary>Maximum number of quests that can be active simultaneously.</summary>
    public const int MaxActiveQuests = 3;

    private readonly List<Quest> _quests = new();

    /// <summary>All stored and active quests in acquisition order.</summary>
    public IReadOnlyList<Quest> Quests => _quests.ToArray();

    /// <summary>Unactivated quests in acquisition order.</summary>
    public IReadOnlyList<Quest> StoredQuests => _quests.Where(quest => !quest.IsActive).ToArray();

    /// <summary>Active (in-progress) quests in activation/acquisition order.</summary>
    public IReadOnlyList<Quest> ActiveQuests => _quests.Where(quest => quest.IsActive).ToArray();

    /// <summary>Number of active quests.</summary>
    public int ActiveCount => _quests.Count(quest => quest.IsActive);

    /// <summary>Number of stored, unactivated quests.</summary>
    public int StoredCount => _quests.Count(quest => !quest.IsActive);

    /// <summary>Finds a quest by its stable identifier.</summary>
    public Quest? Find(Guid questId) => _quests.FirstOrDefault(quest => quest.Id == questId);

    /// <summary>Adds a quest to the stored inventory.</summary>
    /// <param name="quest">The quest to add.</param>
    /// <returns>true when added; false when a quest with the same id already exists.</returns>
    public bool Add(Quest quest)
    {
        ArgumentNullException.ThrowIfNull(quest);
        if (_quests.Any(existing => existing.Id == quest.Id)) return false;

        quest.IsActive = false;
        _quests.Add(quest);
        return true;
    }

    /// <summary>Activates a stored quest when an active slot is free.</summary>
    /// <param name="questId">Quest identifier.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the quest is active.</returns>
    public bool TryActivate(Guid questId, out string? error)
    {
        error = null;
        var quest = Find(questId);
        if (quest is null)
        {
            error = "Quest not found.";
            return false;
        }

        if (quest.IsActive) return true;

        if (ActiveCount >= MaxActiveQuests)
        {
            error = $"At most {MaxActiveQuests} quests can be active at a time.";
            return false;
        }

        quest.IsActive = true;
        return true;
    }

    /// <summary>Removes a stored or active quest without granting a reward.</summary>
    /// <param name="questId">Quest identifier.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the quest was removed.</returns>
    public bool TryAbandon(Guid questId, out string? error)
    {
        error = null;
        var quest = Find(questId);
        if (quest is null)
        {
            error = "Quest not found.";
            return false;
        }

        _quests.Remove(quest);
        return true;
    }

    /// <summary>Removes and returns a quest by identifier, used when completed.</summary>
    public Quest? Remove(Guid questId)
    {
        var quest = Find(questId);
        if (quest is null) return null;
        _quests.Remove(quest);
        return quest;
    }

    /// <summary>Removes every stored and active quest.</summary>
    public void Clear() => _quests.Clear();

    /// <summary>Captures every quest and its active state for saving.</summary>
    public GameSaveData.QuestData CaptureData() => new()
    {
        Quests = _quests.Select(quest => quest.CaptureData()).ToList()
    };

    /// <summary>
    /// Restores saved quests. Malformed entries and duplicate ids are skipped;
    /// excess active quests are demoted to stored so saved progress is not lost.
    /// </summary>
    public void Restore(GameSaveData.QuestData? data)
    {
        Clear();
        if (data?.Quests is null) return;

        var ids = new HashSet<Guid>();
        var activeCount = 0;
        foreach (var saved in data.Quests)
        {
            if (!Quest.TryRestore(saved, out var quest) || quest is null) continue;
            if (!ids.Add(quest.Id)) continue;

            if (quest.IsActive)
            {
                if (activeCount >= MaxActiveQuests)
                    quest.IsActive = false;
                else
                    activeCount++;
            }

            _quests.Add(quest);
        }
    }
}

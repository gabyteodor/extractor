// File: GameStateService.Quests.cs
// Purpose: Synchronized quest inventory, activation and automatic completion detection.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

public partial class GameStateService
{
    /// <summary>The player's stored and active quests.</summary>
    public QuestInventory Quests { get; } = new();

    /// <summary>Snapshot of unactivated quests for display.</summary>
    public IReadOnlyList<Quest> GetStoredQuests()
    {
        lock (_syncRoot) return Quests.StoredQuests;
    }

    /// <summary>Snapshot of active (in-progress) quests for display.</summary>
    public IReadOnlyList<Quest> GetActiveQuests()
    {
        lock (_syncRoot) return Quests.ActiveQuests;
    }

    /// <summary>Number of currently active quests.</summary>
    public int ActiveQuestCount
    {
        get
        {
            lock (_syncRoot) return Quests.ActiveCount;
        }
    }

    /// <summary>Activates a stored quest when fewer than three quests are active.</summary>
    public bool TryActivateQuest(Guid questId, out string? error)
    {
        bool success;
        lock (_syncRoot)
        {
            success = Quests.TryActivate(questId, out error);
        }

        if (success) Changed?.Invoke(this, EventArgs.Empty);
        return success;
    }

    /// <summary>Removes a stored or active quest without granting a reward.</summary>
    public bool TryAbandonQuest(Guid questId, out string? error)
    {
        bool success;
        lock (_syncRoot)
        {
            success = Quests.TryAbandon(questId, out error);
        }

        if (success) Changed?.Invoke(this, EventArgs.Empty);
        return success;
    }

    /// <summary>
    /// Checks newly produced or obtained matter against active quests. Matching
    /// quests grant their reward and are removed; the item is not consumed.
    /// Callers must hold <see cref="_syncRoot"/>.
    /// </summary>
    internal void EvaluateActiveQuestsForMatterLocked(Compound? matter)
    {
        if (matter is null || matter.Atoms.Count == 0 || Quests.ActiveCount == 0) return;

        var singleAtom = matter.Atoms.Count == 1 ? matter.Atoms[0].Atom : null;
        var completed = new List<(Quest Quest, double Reward)>();
        foreach (var quest in Quests.ActiveQuests)
        {
            var matches = singleAtom is not null
                ? quest.MatchesAtom(singleAtom)
                : quest.MatchesCompound(matter);
            if (!matches) continue;

            completed.Add((quest, quest.CalculateReward(singleAtom)));
        }

        foreach (var (quest, reward) in completed)
        {
            if (Quests.Remove(quest.Id) is null) continue;
            Money += reward;
        }
    }

    /// <summary>
    /// Evaluates production log entries recorded during the current tick.
    /// Callers must hold <see cref="_syncRoot"/>.
    /// </summary>
    internal void EvaluateTickQuestsLocked(IEnumerable<(Component Component, int LogCount)> logStarts)
    {
        foreach (var (component, logCount) in logStarts)
        {
            for (var index = logCount; index < component.Log.Count; index++)
            {
                var entry = component.Log[index];
                if (entry.Matter is null) continue;
                if (!string.Equals(entry.Action, Component.ProducedAtomAction, StringComparison.Ordinal)
                    && !string.Equals(entry.Action, Component.ProducedCompoundAction, StringComparison.Ordinal))
                {
                    continue;
                }

                EvaluateActiveQuestsForMatterLocked(entry.Matter);
            }
        }
    }
}

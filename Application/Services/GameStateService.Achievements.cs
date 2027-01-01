// File: GameStateService.Achievements.cs
// Purpose: Achievement tracking, reward claiming and condition evaluation.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

public partial class GameStateService
{
    /// <summary>The player's unlocked, claimed and in-progress achievements.</summary>
    public AchievementState Achievements { get; } = new();

    private double _lastObservedMoney;
    private int _lastObservedStoredItems;

    /// <summary>Whether an achievement condition has been met.</summary>
    /// <param name="achievementId">Achievement identifier.</param>
    public bool IsAchievementUnlocked(string achievementId)
    {
        lock (_syncRoot) return Achievements.IsUnlocked(achievementId);
    }

    /// <summary>Whether an achievement reward has been claimed.</summary>
    /// <param name="achievementId">Achievement identifier.</param>
    public bool IsAchievementClaimed(string achievementId)
    {
        lock (_syncRoot) return Achievements.IsClaimed(achievementId);
    }

    /// <summary>
    /// Current progress toward an achievement target for display. Multi-event
    /// achievements use stored counters; wealth and storage use live values.
    /// </summary>
    /// <param name="achievementId">Achievement identifier.</param>
    public int GetAchievementProgress(string achievementId)
    {
        var definition = AchievementCatalog.Find(achievementId);
        if (definition is null) return 0;

        lock (_syncRoot)
        {
            if (Achievements.IsUnlocked(definition.Id)) return definition.Target;

            return definition.Id switch
            {
                AchievementIds.Wealthy => (int)Math.Clamp(
                    Math.Floor(Math.Max(0, Money)), 0d, definition.Target),
                AchievementIds.Stockpile => Math.Clamp(
                    GetStoredItemCountLocked(), 0, definition.Target),
                _ => Math.Clamp(Achievements.GetProgress(definition.Id), 0, definition.Target)
            };
        }
    }

    /// <summary>
    /// Claims an unlocked achievement reward once. Money is credited immediately;
    /// free components go to inventory and are queued when inventory is full.
    /// </summary>
    /// <param name="achievementId">Achievement identifier.</param>
    /// <param name="moneyAwarded">Money credited by the claim.</param>
    /// <param name="componentsGranted">Component type ids delivered to inventory.</param>
    /// <param name="componentsQueued">Component type ids queued for a later free inventory slot.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the reward was claimed.</returns>
    public bool TryClaimAchievement(
        string achievementId,
        out double moneyAwarded,
        out IReadOnlyList<string> componentsGranted,
        out IReadOnlyList<string> componentsQueued,
        out string? error)
    {
        moneyAwarded = 0;
        componentsGranted = Array.Empty<string>();
        componentsQueued = Array.Empty<string>();
        error = null;

        var definition = AchievementCatalog.Find(achievementId);
        if (definition is null)
        {
            error = "Achievement not found.";
            return false;
        }

        lock (_syncRoot)
        {
            if (!Achievements.IsUnlocked(definition.Id))
            {
                error = "Achievement is not unlocked yet.";
                return false;
            }

            if (Achievements.IsClaimed(definition.Id))
            {
                error = "Achievement reward has already been claimed.";
                return false;
            }

            if (definition.Reward.Money > 0)
            {
                Money += definition.Reward.Money;
                moneyAwarded = definition.Reward.Money;
            }

            var granted = new List<string>();
            var queued = new List<string>();
            foreach (var typeId in definition.Reward.ComponentTypeIds)
            {
                var prize = new AtlasPrize { Type = AtlasPrizeType.Component, Detail = typeId };
                if (TryDeliverAtlasRewardLocked(prize))
                {
                    granted.Add(typeId);
                }
                else
                {
                    _pendingAtlasRewards.Add(CloneAtlasPrize(prize));
                    queued.Add(typeId);
                }
            }

            Achievements.MarkClaimed(definition.Id);
            componentsGranted = granted.ToArray();
            componentsQueued = queued.ToArray();
            EvaluateThresholdAchievementsLocked();
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Records that the player created and listed a schematic. Called by the
    /// schematic creation handler after the market listing succeeds.
    /// </summary>
    /// <returns>true when this unlocked the schematic achievement.</returns>
    public bool RecordSchematicCreated()
    {
        bool unlocked;
        lock (_syncRoot) unlocked = UnlockAchievementLocked(AchievementIds.FirstSchematic);
        if (unlocked) Changed?.Invoke(this, EventArgs.Empty);
        return unlocked;
    }

    private bool UnlockAchievementLocked(string achievementId) => Achievements.Unlock(achievementId);

    private bool RecordAchievementProgressLocked(string achievementId, int amount = 1) =>
        Achievements.RecordProgress(achievementId, amount);

    internal void EvaluateTickAchievementsLocked(
        bool containerFilled,
        IEnumerable<Compound> producedCompounds,
        bool codexDiscovered)
    {
        if (containerFilled) UnlockAchievementLocked(AchievementIds.FillContainer);

        foreach (var compound in producedCompounds)
            EvaluateProducedCompoundLocked(compound);

        if (codexDiscovered) UnlockAchievementLocked(AchievementIds.FirstCodex);

        EvaluateThresholdAchievementsLocked();
    }

    private void EvaluateProducedCompoundLocked(Compound? compound)
    {
        if (compound is null || compound.Atoms.Count < 2) return;

        UnlockAchievementLocked(AchievementIds.CreateCompound);
        if (compound.Atoms.Count >= 5) UnlockAchievementLocked(AchievementIds.LargeCompound);

        if (CompoundCyclicFilter.HasCycle(compound))
        {
            UnlockAchievementLocked(AchievementIds.CreateCycle);
            if (compound.Atoms.Count == 4) UnlockAchievementLocked(AchievementIds.SquareCompound);
        }

        if (CompoundInertFilter.CountOpenLinks(compound) == 0)
            UnlockAchievementLocked(AchievementIds.InertCompound);
    }

    private void EvaluateThresholdAchievementsLocked()
    {
        if (_lastObservedMoney < 100_000 && Money >= 100_000)
            UnlockAchievementLocked(AchievementIds.Wealthy);
        _lastObservedMoney = Money;

        var storedItems = GetStoredItemCountLocked();
        if (_lastObservedStoredItems < 100 && storedItems >= 100)
            UnlockAchievementLocked(AchievementIds.Stockpile);
        _lastObservedStoredItems = storedItems;
    }

    private void ResetAchievementBaselinesLocked()
    {
        _lastObservedMoney = Money;
        _lastObservedStoredItems = GetStoredItemCountLocked();
    }

    private int GetStoredItemCountLocked() =>
        Grid.Components.OfType<MatterContainer>()
            .Concat(Inventory.Slots.Select(slot => slot.Component).OfType<MatterContainer>())
            .Sum(container => container.Count);
}

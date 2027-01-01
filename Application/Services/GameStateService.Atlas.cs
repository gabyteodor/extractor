// File: GameStateService.Atlas.cs
// Purpose: Synchronized atlas exploration that charges money and claims prizes.
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

public partial class GameStateService
{
    private readonly List<AtlasPrize> _pendingAtlasRewards = new();

    /// <summary>
    /// Number of atlas component or compound rewards waiting for an inventory slot.
    /// </summary>
    public int PendingAtlasRewardCount
    {
        get
        {
            lock (_syncRoot) return _pendingAtlasRewards.Count;
        }
    }

    /// <summary>
    /// Explores a revealed atlas node adjacent to an explored node. The distance
    /// cost is deducted and the node's prize is granted. Component and compound
    /// prizes are queued when the inventory is full and delivered automatically
    /// once a slot becomes free.
    /// </summary>
    /// <param name="position">The node coordinate.</param>
    /// <param name="cost">Money charged for the exploration.</param>
    /// <param name="prize">The claimed prize, or null for the origin.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the node was explored.</returns>
    public bool TryExploreAtlasNode(
        (int X, int Y) position,
        out double cost,
        out AtlasPrize? prize,
        out string? error)
    {
        cost = 0;
        prize = null;
        error = null;

        lock (_syncRoot)
        {
            if (!Atlas.CanExplore(position.X, position.Y, out error))
            {
                return false;
            }

            var surveyor = PowerUps.FindActive(PowerUpType.SurveyorsCharter);
            var baseCost = Atlas.GetExploreCost(position.X, position.Y);
            cost = surveyor is not null ? baseCost * 0.5 : baseCost;
            if (Money < cost)
            {
                error = $"Not enough money: {cost:F0} required to explore ({position.X}, {position.Y}).";
                return false;
            }

            var node = Atlas.Explore(position.X, position.Y);
            if (node.Rarity == AtlasRarity.Mythic)
                UnlockAchievementLocked(AchievementIds.MythicExplorer);
            RecordAchievementProgressLocked(AchievementIds.AtlasExplorer);
            Money -= cost;
            prize = node.Prize;
            if (prize is { Type: AtlasPrizeType.Money })
            {
                Money += prize.Money;
            }
            else if (prize is { Type: AtlasPrizeType.PowerUp }
                && PowerUpPayloads.TryDecodeDetail(prize.Detail, out var item))
            {
                PowerUps.Owned.Add(item);
            }
            else if (prize is { Type: AtlasPrizeType.Upgrade })
            {
                if (TryGrantAtlasUpgradeLocked(prize))
                {
                    ApplyPurchasedTechEffects();
                }
            }
            else if (prize is { Type: AtlasPrizeType.Quest }
                && QuestFactory.TryDecodeDetail(prize.Detail, out var quest)
                && quest is not null)
            {
                Quests.Add(quest);
            }
            else if (prize is { Type: AtlasPrizeType.Component or AtlasPrizeType.Compound })
            {
                if (!TryDeliverAtlasRewardLocked(prize))
                {
                    _pendingAtlasRewards.Add(CloneAtlasPrize(prize));
                }
            }

            if (surveyor is not null)
            {
                PowerUps.ConsumeCharge(surveyor);
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private bool TryGrantAtlasUpgradeLocked(AtlasPrize prize)
    {
        if (!string.IsNullOrWhiteSpace(prize.Detail)
            && TechTree.TryGrantFreeLevel(prize.Detail, out _))
        {
            return true;
        }

        foreach (var node in TechTree.GetAllNodes().Where(node => node.IsRepeatable))
        {
            if (node.Id == prize.Detail) continue;
            if (TechTree.TryGrantFreeLevel(node.Id, out _))
            {
                prize.Detail = node.Id;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Delivers queued atlas rewards in order until the queue is empty or the
    /// inventory has no free slot left. Callers must hold <see cref="_syncRoot"/>.
    /// </summary>
    private void DeliverPendingAtlasRewardsLocked()
    {
        while (_pendingAtlasRewards.Count > 0)
        {
            var reward = _pendingAtlasRewards[0];
            if (!TryDeliverAtlasRewardLocked(reward))
            {
                break;
            }

            _pendingAtlasRewards.RemoveAt(0);
        }
    }

    /// <summary>
    /// Attempts to place one atlas reward in the inventory. Invalid payloads are
    /// discarded and treated as delivered; returns false only when the inventory
    /// is full. Callers must hold <see cref="_syncRoot"/>.
    /// </summary>
    private bool TryDeliverAtlasRewardLocked(AtlasPrize prize)
    {
        switch (prize.Type)
        {
            case AtlasPrizeType.Component:
            {
                if (string.IsNullOrWhiteSpace(prize.Detail)) return true;
                var entry = ComponentCatalog.Find(prize.Detail.Trim());
                if (entry is null) return true;

                var component = ComponentFactory.Create(entry, (0, 0));
                if (component is MatterContainer container)
                {
                    container.SetCapacity(GetContainerCapacityLocked());
                    container.SetAlarmsEnabled(false);
                }

                return Inventory.AddComponent(component);
            }
            case AtlasPrizeType.Compound:
            {
                if (!prize.TryDecodeCompound(out var compound) || compound is null) return true;

                var container = new MatterContainer((0, 0), capacity: GetContainerCapacityLocked());
                container.SetAlarmsEnabled(false);
                if (!container.TryAdd(compound)) return true;

                var added = Inventory.AddComponent(container);
                if (added) EvaluateActiveQuestsForMatterLocked(compound);
                return added;
            }
            default:
                return true;
        }
    }

    private static AtlasPrize CloneAtlasPrize(AtlasPrize prize) => new()
    {
        Type = prize.Type,
        Money = prize.Money,
        Detail = prize.Detail
    };
}

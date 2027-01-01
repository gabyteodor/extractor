// File: GameStateService.PowerUps.cs
// Purpose: Power-up activation, targeting, effects helpers and state queries.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

public partial class GameStateService
{
    /// <summary>The player's owned and active power-ups and lifetime move counter.</summary>
    public PowerUpState PowerUps { get; } = new();

    /// <summary>
    /// A targeted power-up waiting for a component click, or null when none is pending.
    /// </summary>
    public PendingPowerUpActivation? PendingPowerUpActivation { get; private set; }

    /// <summary>Whether a targeted power-up is waiting for a target selection.</summary>
    public bool HasPendingPowerUpActivation => PendingPowerUpActivation is not null;

    /// <summary>Whether the given power-up type currently has an active effect.</summary>
    public bool IsPowerUpActive(PowerUpType type)
    {
        lock (_syncRoot) return PowerUps.HasActive(type);
    }

    /// <summary>Whether Elemental Vision is active.</summary>
    public bool IsElementalVisionActive => IsPowerUpActive(PowerUpType.ElementalVision);

    /// <summary>Whether Surveyor's Charter is active.</summary>
    public bool IsSurveyorsCharterActive => IsPowerUpActive(PowerUpType.SurveyorsCharter);

    /// <summary>The current maximum nucleus number selectable on a Core Stabilizer.</summary>
    public int MaximumSelectableNucleus
    {
        get
        {
            lock (_syncRoot)
            {
                return PowerUps.HasActive(PowerUpType.ElementalVision) ? 99 : NucleusEnhancerLevel;
            }
        }
    }

    /// <summary>Current additive sale bonus multiplier (1.0, 1.25 or 1.5).</summary>
    public double SaleBonusMultiplier
    {
        get
        {
            lock (_syncRoot) return GetSaleBonusMultiplierLocked();
        }
    }

    /// <summary>Calculates sale proceeds including active Useless / Market Boom bonuses.</summary>
    public double CalculateSaleProceeds(double baseMoney)
    {
        if (!double.IsFinite(baseMoney) || baseMoney < 0) baseMoney = 0;
        lock (_syncRoot) return baseMoney * GetSaleBonusMultiplierLocked();
    }

    /// <summary>Adds sale proceeds to the balance and returns the credited amount.</summary>
    public double CreditSaleProceeds(double baseMoney)
    {
        if (!double.IsFinite(baseMoney) || baseMoney < 0) baseMoney = 0;
        double earned;
        lock (_syncRoot)
        {
            earned = baseMoney * GetSaleBonusMultiplierLocked();
            Money += earned;
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return earned;
    }

    /// <summary>Effective money cost to explore an atlas node, including Surveyor's Charter.</summary>
    public double GetAtlasExploreCost(int x, int y)
    {
        lock (_syncRoot)
        {
            var baseCost = Atlas.GetExploreCost(x, y);
            return PowerUps.HasActive(PowerUpType.SurveyorsCharter) ? baseCost * 0.5 : baseCost;
        }
    }

    /// <summary>Snapshot of owned power-up items for display.</summary>
    public IReadOnlyList<PowerUpItem> GetOwnedPowerUps()
    {
        lock (_syncRoot) return PowerUps.Owned.ToArray();
    }

    /// <summary>Snapshot of active power-up effects for display.</summary>
    public IReadOnlyList<ActivePowerUpEffect> GetActivePowerUps()
    {
        lock (_syncRoot)
        {
            return PowerUps.Active.Select(effect => new ActivePowerUpEffect
            {
                Type = effect.Type,
                Tier = effect.Tier,
                Payload = effect.Payload,
                RemainingSeconds = effect.RemainingSeconds,
                ChargesRemaining = effect.ChargesRemaining,
                Target = effect.Target
            }).ToArray();
        }
    }

    /// <summary>
    /// Activates an owned power-up. Targeted power-ups begin waiting for a grid
    /// target and do not consume the item until a valid target is selected.
    /// </summary>
    public bool TryActivatePowerUp(int ownedIndex, out bool requiresTarget, out string? error)
    {
        requiresTarget = false;
        error = null;
        bool changed = false;

        lock (_syncRoot)
        {
            if (PendingPowerUpActivation is not null)
            {
                error = "Finish or cancel the current target selection first";
                return false;
            }

            if (ownedIndex < 0 || ownedIndex >= PowerUps.Owned.Count)
            {
                error = "Power-up not found";
                return false;
            }

            var item = PowerUps.Owned[ownedIndex];
            var definition = item.Definition;
            if (PowerUps.HasActive(definition.Type))
            {
                error = $"{definition.Name} is already active";
                return false;
            }

            if (definition.IsTargeted)
            {
                PendingPowerUpActivation = new PendingPowerUpActivation(ownedIndex, item);
                requiresTarget = true;
                changed = true;
            }
            else
            {
                PowerUps.Owned.RemoveAt(ownedIndex);
                PowerUps.AddActive(item, target: null);
                UnlockAchievementLocked(AchievementIds.FirstPowerUp);
                changed = true;
            }
        }

        if (changed) Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Completes a pending targeted power-up activation by clicking a valid component.
    /// Invalid clicks keep the target selection active and consume nothing.
    /// </summary>
    public bool TrySelectPowerUpTarget(int x, int y, out string? error)
    {
        error = null;
        bool changed = false;

        lock (_syncRoot)
        {
            var pending = PendingPowerUpActivation;
            if (pending is null)
            {
                error = "No power-up target selection is active";
                return false;
            }

            var definition = pending.Item.Definition;
            if (Grid.GetAt(x, y) is not { } component)
            {
                error = $"Select a placed {ComponentDisplayName(definition.TargetComponentTypeId)} to target";
                return false;
            }

            if (!string.Equals(component.TypeId, definition.TargetComponentTypeId, StringComparison.Ordinal))
            {
                error = $"{definition.Name} must target a {ComponentDisplayName(definition.TargetComponentTypeId)}";
                return false;
            }

            if (PowerUps.HasActive(definition.Type))
            {
                error = $"{definition.Name} is already active";
                return false;
            }

            if (PowerUps.Active.Any(effect => effect.Definition.IsTargeted
                && effect.Target is PowerUpTarget target
                && target.Kind == PowerUpTargetKind.Grid
                && target.X == x && target.Y == y))
            {
                error = "That component already has a targeted power-up active";
                return false;
            }

            if (!PowerUps.Owned.Remove(pending.Item))
            {
                PendingPowerUpActivation = null;
                error = "Power-up is no longer owned";
                changed = true;
            }
            else
            {
                PowerUps.AddActive(pending.Item, PowerUpTarget.OnGrid(x, y));
                PendingPowerUpActivation = null;
                UnlockAchievementLocked(AchievementIds.FirstPowerUp);
                changed = true;
            }
        }

        if (changed) Changed?.Invoke(this, EventArgs.Empty);
        return error is null;
    }

    /// <summary>Cancels a pending targeted activation without consuming the item.</summary>
    public void CancelPendingPowerUpActivation()
    {
        bool changed;
        lock (_syncRoot)
        {
            changed = PendingPowerUpActivation is not null;
            PendingPowerUpActivation = null;
        }

        if (changed) Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Updates a targeted effect when its component is moved on the grid.</summary>
    public void NotifyComponentMoved((int X, int Y) from, (int X, int Y) to)
    {
        lock (_syncRoot)
        {
            foreach (var effect in PowerUps.Active)
            {
                if (effect.Target is PowerUpTarget target
                    && target.Kind == PowerUpTargetKind.Grid
                    && target.X == from.X && target.Y == from.Y)
                {
                    effect.Target = PowerUpTarget.OnGrid(to.X, to.Y);
                }
            }
        }
    }

    /// <summary>Cancels targeted effects whose component was removed from the grid.</summary>
    public void NotifyComponentRemoved(int x, int y)
    {
        lock (_syncRoot)
        {
            PowerUps.Active.RemoveAll(effect => effect.Target is PowerUpTarget target
                && target.Kind == PowerUpTargetKind.Grid
                && target.X == x && target.Y == y);
        }
    }

    /// <summary>Cancels targeted effects whose stored component was sold from inventory.</summary>
    public void NotifyInventoryComponentRemoved(int slotIndex)
    {
        lock (_syncRoot)
        {
            PowerUps.Active.RemoveAll(effect => effect.Target is PowerUpTarget target
                && target.Kind == PowerUpTargetKind.InventorySlot
                && target.SlotIndex == slotIndex);
        }
    }

    internal void UpdatePowerUpTargetOnStore(Component component, int slotIndex)
    {
        var position = component.Position;
        foreach (var effect in PowerUps.Active)
        {
            if (effect.Target is PowerUpTarget target
                && target.Kind == PowerUpTargetKind.Grid
                && target.X == position.X && target.Y == position.Y)
            {
                effect.Target = PowerUpTarget.InInventory(slotIndex);
            }
        }
    }

    internal void UpdatePowerUpTargetOnRestore(int slotIndex, (int X, int Y) position)
    {
        foreach (var effect in PowerUps.Active)
        {
            if (effect.Target is PowerUpTarget target
                && target.Kind == PowerUpTargetKind.InventorySlot
                && target.SlotIndex == slotIndex)
            {
                effect.Target = PowerUpTarget.OnGrid(position.X, position.Y);
            }
        }
    }

    internal void RecordFullContainerMoveLocked()
    {
        PowerUps.RecordFullContainerMove();
    }

    private double GetSaleBonusMultiplierLocked()
    {
        var multiplier = 1.0;
        if (PowerUps.HasActive(PowerUpType.Useless)) multiplier += 0.25;
        if (PowerUps.HasActive(PowerUpType.MarketBoom)) multiplier += 0.25;
        return multiplier;
    }

    private bool IsValidPowerUpTarget(PowerUpType type, PowerUpTarget target)
    {
        var definition = PowerUpCatalog.Find(type);
        if (!definition.IsTargeted || string.IsNullOrEmpty(definition.TargetComponentTypeId)) return false;

        if (target.Kind == PowerUpTargetKind.Grid)
        {
            var component = Grid.GetAt(target.X, target.Y);
            return component is not null && component.TypeId == definition.TargetComponentTypeId;
        }

        if (target.Kind == PowerUpTargetKind.InventorySlot)
        {
            if (target.SlotIndex < 0 || target.SlotIndex >= Inventory.Slots.Length) return false;
            var component = Inventory.GetComponent(target.SlotIndex);
            return component is not null && component.TypeId == definition.TargetComponentTypeId;
        }

        return false;
    }

    private void ProcessMagicGnomesLocked()
    {
        while (PowerUps.FindActive(PowerUpType.MagicGnomes) is { } gnomes)
        {
            if (gnomes.ChargesRemaining <= 0) break;
            if (Inventory.Slots.All(slot => slot.State == InventorySlotState.Occupied)) break;

            var container = Grid.Components.OfType<MatterContainer>().FirstOrDefault(candidate => candidate.IsFull);
            if (container is null) break;

            if (!TryStoreContainerCore(container.Position, ignoreLock: true, out _, out _, out _)) break;
            PowerUps.ConsumeCharge(gnomes);
        }
    }

    private static string ComponentDisplayName(string? typeId)
    {
        if (string.IsNullOrEmpty(typeId)) return "component";
        return ComponentCatalog.Find(typeId)?.Name ?? typeId;
    }
}

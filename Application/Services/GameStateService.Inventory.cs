// File: GameStateService.Inventory.cs
// Purpose: Synchronized container storage, restoration, and selling operations.
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

public partial class GameStateService
{
    /// <summary>
    /// Moves a full container from the grid into the first empty inventory slot.
    /// The container instance and all of its stored matter are preserved. Locked
    /// containers remain on the grid. Efficient Handling leaves a connected empty
    /// replacement; otherwise connectors are removed.
    /// </summary>
    public bool TryStoreContainer((int X, int Y) position, out int slotIndex, out string? error)
    {
        bool success;
        lock (_syncRoot)
        {
            success = TryStoreContainerCore(position, ignoreLock: false, out slotIndex, out error, out _);
        }

        if (success) Changed?.Invoke(this, EventArgs.Empty);
        return success;
    }

    private bool TryStoreContainerCore(
        (int X, int Y) position,
        bool ignoreLock,
        out int slotIndex,
        out string? error,
        out MatterContainer? storedContainer)
    {
        slotIndex = -1;
        storedContainer = null;
        error = null;

        if (Grid.GetAt(position.X, position.Y) is not MatterContainer container)
        {
            error = $"No container at ({position.X}, {position.Y})";
            return false;
        }

        if (!ignoreLock && container.IsLocked)
        {
            error = $"Container at ({position.X}, {position.Y}) is locked";
            return false;
        }

        if (!container.IsFull)
        {
            error = "Only a full container can be moved to inventory";
            return false;
        }

        if (Inventory.Slots.All(slot => slot.State == InventorySlotState.Occupied))
        {
            error = "Inventory is full";
            return false;
        }

        var replacement = TechTree.GetNode(TechTree.EfficientHandlingId)?.IsPurchased == true
            ? new MatterContainer(position, container.Rotation, container.Capacity)
            : null;

        if (!Grid.RemoveAt(position.X, position.Y))
        {
            error = $"No container at ({position.X}, {position.Y})";
            return false;
        }

        if (!Inventory.AddComponent(container, out slotIndex))
        {
            Grid.TryPlace(container);
            error = "Inventory is full";
            return false;
        }

        if (replacement is not null)
        {
            if (!Grid.TryPlace(replacement))
            {
                Inventory.TryRemoveAt(slotIndex, out _);
                Grid.TryPlace(container);
                slotIndex = -1;
                error = "The grid cell changed before an empty replacement could be placed";
                return false;
            }
        }
        else
        {
            RemoveConnectorsTouching(position.X, position.Y);
        }

        container.SetAlarmsEnabled(false);
        UpdatePowerUpTargetOnStore(container, slotIndex);
        RecordFullContainerMoveLocked();
        storedContainer = container;
        return true;
    }

    /// <summary>
    /// Moves the selected components from the grid into inventory, one slot each.
    /// Locked components are skipped. Connectors attached to moved components are
    /// removed permanently and are not stored. The move is all-or-nothing for the
    /// unlocked components: nothing moves when the inventory cannot hold them all.
    /// </summary>
    /// <param name="positions">Grid positions of the selected components.</param>
    /// <param name="movedCount">Number of components moved to inventory.</param>
    /// <param name="skippedLocked">Number of selected components left on the grid because they are locked.</param>
    /// <param name="removedConnectors">Number of connectors removed with the moved components.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when at least one component was moved.</returns>
    public bool TryStoreComponents(
        IReadOnlyList<(int X, int Y)> positions,
        out int movedCount,
        out int skippedLocked,
        out int removedConnectors,
        out string? error)
    {
        movedCount = 0;
        skippedLocked = 0;
        removedConnectors = 0;
        error = null;

        if (positions is null || positions.Count == 0)
        {
            error = "No components selected";
            return false;
        }

        lock (_syncRoot)
        {
            var components = new List<Component>();
            var seen = new HashSet<(int X, int Y)>();
            foreach (var position in positions)
            {
                if (!seen.Add(position)) continue;

                var component = Grid.GetAt(position.X, position.Y);
                if (component is null) continue;
                if (component.IsLocked)
                {
                    skippedLocked++;
                    continue;
                }

                components.Add(component);
            }

            if (components.Count == 0)
            {
                error = skippedLocked > 0
                    ? "All selected components are locked"
                    : "The selection no longer contains placed components";
                return false;
            }

            var freeSlots = Inventory.Slots.Count(slot => slot.State == InventorySlotState.Empty);
            if (components.Count > freeSlots)
            {
                error = $"Inventory has {freeSlots} free slot(s), but {components.Count} component(s) are selected";
                return false;
            }

            var storedSlots = new List<int>(components.Count);
            foreach (var component in components)
            {
                if (!Inventory.AddComponent(component, out var slotIndex))
                {
                    foreach (var storedSlot in storedSlots) Inventory.TryRemoveAt(storedSlot, out _);
                    error = "Inventory is full";
                    return false;
                }

                storedSlots.Add(slotIndex);
            }

            for (var index = 0; index < components.Count; index++)
            {
                var component = components[index];
                UpdatePowerUpTargetOnStore(component, storedSlots[index]);
                if (component is MatterContainer { IsFull: true })
                    RecordFullContainerMoveLocked();
            }

            foreach (var component in components)
            {
                Grid.RemoveAt(component.Position.X, component.Position.Y);
                removedConnectors += RemoveConnectorsTouching(component.Position.X, component.Position.Y);
            }
            foreach (var container in components.OfType<MatterContainer>())
                container.SetAlarmsEnabled(false);

            movedCount = components.Count;
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Restores an inventory component to its original grid cell when that cell is
    /// still free, otherwise to the first unoccupied cell in successive square rings
    /// around the origin. Cells crossed by connectors are not buildable. The component
    /// instance, its configuration and any stored contents are preserved. Any atlas
    /// rewards queued for a free inventory slot are delivered immediately.
    /// </summary>
    /// <param name="slotIndex">Zero-based inventory slot.</param>
    /// <param name="position">The cell the component was restored to.</param>
    /// <param name="originalPosition">The cell the component occupied when it was stored.</param>
    /// <param name="usedOriginalLocation">Whether the original cell was free and reused.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    public bool TryRestoreComponent(
        int slotIndex,
        out (int X, int Y) position,
        out (int X, int Y) originalPosition,
        out bool usedOriginalLocation,
        out string? error)
    {
        position = default;
        originalPosition = default;
        usedOriginalLocation = false;
        error = null;

        lock (_syncRoot)
        {
            if (Inventory.GetComponent(slotIndex) is not Component component)
            {
                error = $"No component in inventory slot {slotIndex + 1}";
                return false;
            }

            originalPosition = component.Position;
            if (IsCellAvailable(originalPosition))
            {
                position = originalPosition;
                usedOriginalLocation = true;
            }
            else
            {
                position = FindFirstEmptyCell();
            }

            component.Position = position;

            if (!Grid.TryPlace(component))
            {
                component.Position = originalPosition;
                error = "No empty grid cell is available";
                return false;
            }

            if (!Inventory.TryRemoveAt(slotIndex, out var removed) || !ReferenceEquals(removed, component))
            {
                Grid.RemoveAt(position.X, position.Y);
                component.Position = originalPosition;
                error = "The inventory slot changed before the component could be restored";
                return false;
            }

            if (component is MatterContainer container) container.SetAlarmsEnabled(true);
            UpdatePowerUpTargetOnRestore(slotIndex, position);
            DeliverPendingAtlasRewardsLocked();
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Sells every atom and compound in an inventory container, consuming the
    /// container and its contents and refunding the container's full purchase price.
    /// Queued atlas rewards are delivered immediately when the slot is freed.
    /// </summary>
    public bool TrySellContainer(int slotIndex, out double moneyEarned, out string? error)
    {
        return TrySellContainer(slotIndex, out moneyEarned, out _, out error);
    }

    /// <summary>
    /// Sells every atom and compound in an inventory container, applying active
    /// sale bonuses and granting every matching power-up recipe reward. Queued
    /// atlas rewards are delivered immediately when the slot is freed.
    /// </summary>
    public bool TrySellContainer(
        int slotIndex,
        out double moneyEarned,
        out IReadOnlyList<PowerUpItem> grantedPowerUps,
        out string? error)
    {
        moneyEarned = 0;
        grantedPowerUps = System.Array.Empty<PowerUpItem>();
        error = null;

        lock (_syncRoot)
        {
            if (Inventory.GetComponent(slotIndex) is not MatterContainer container)
            {
                error = $"No container in inventory slot {slotIndex + 1}";
                return false;
            }

            var baseMoney = AtomMoneyCalculator.CalculateMoney(container);
            var rewards = PowerUpRecipes.Evaluate(container);
            var refund = ComponentCostCalculator.GetRefund(container);
            var saleMoney = baseMoney * GetSaleBonusMultiplierLocked() + refund;
            if (!Inventory.TryRemoveAt(slotIndex, out _))
            {
                error = "The inventory slot changed before the container could be sold";
                return false;
            }

            NotifyInventoryComponentRemoved(slotIndex);
            Money += saleMoney;
            moneyEarned = saleMoney;
            grantedPowerUps = rewards;
            PowerUps.Owned.AddRange(rewards);
            DeliverPendingAtlasRewardsLocked();
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Empties a container stored in an inventory slot without removing the
    /// container itself.
    /// </summary>
    /// <param name="slotIndex">Zero-based inventory slot.</param>
    /// <param name="purgedCount">Number of atoms or compounds removed.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the container was found and purged.</returns>
    public bool TryPurgeInventoryContainer(int slotIndex, out int purgedCount, out string? error)
    {
        purgedCount = 0;
        error = null;

        lock (_syncRoot)
        {
            if (Inventory.GetComponent(slotIndex) is not MatterContainer container)
            {
                error = $"No container in inventory slot {slotIndex + 1}";
                return false;
            }

            purgedCount = container.Clear();
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Empties a container placed on the grid without removing the container itself.
    /// </summary>
    /// <param name="position">Grid position of the container.</param>
    /// <param name="purgedCount">Number of atoms or compounds removed.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the container was found and purged.</returns>
    public bool TryPurgeGridContainer((int X, int Y) position, out int purgedCount, out string? error)
    {
        purgedCount = 0;
        error = null;

        lock (_syncRoot)
        {
            if (Grid.GetAt(position.X, position.Y) is not MatterContainer container)
            {
                error = $"No container at ({position.X}, {position.Y})";
                return false;
            }

            purgedCount = container.Clear();
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Gets the current Nucleus Enhancer level (starts at 1). This is the maximum
    /// nucleus number a Core Stabilizer can be configured to produce.
    /// </summary>
    public int NucleusEnhancerLevel
    {
        get
        {
            lock (_syncRoot)
            {
                var node = TechTree.GetNode("nucleus_enhancer");
                return node is null ? 1 : node.CurrentLevel + 1;
            }
        }
    }

    /// <summary>
    /// Upgrades the Nucleus Enhancer level by one. Costs 50 × current level money.
    /// </summary>
    public bool TryUpgradeNucleusEnhancer(out string? error)
    {
        error = null;

        lock (_syncRoot)
        {
            var node = TechTree.GetNode("nucleus_enhancer");
            if (node is null)
            {
                error = "Nucleus Enhancer tech node not found.";
                return false;
            }

            var currentLevel = NucleusEnhancerLevel;
            if (currentLevel >= 99)
            {
                error = "Nucleus Enhancer is already at the maximum level (99).";
                return false;
            }

            var costMoney = (10 * currentLevel) * (10 * currentLevel);

            if (Money < costMoney)
            {
                error = $"Not enough money. Need {costMoney:F0} to upgrade to level {currentLevel + 1}.";
                return false;
            }

            // Directly upgrade: deduct money and increment the enhancer level.
            Money -= costMoney;
            node.CurrentLevel++;
            node.IsPurchased = true;
            node.IsUnlocked = true;
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Configures a Core Stabilizer to produce a specific nucleus number.
    /// The nucleus number must be between 1 and the current Nucleus Enhancer level.
    /// </summary>
    public bool TryConfigureCoreStabilizer((int X, int Y) position, int nucleusNumber, out string? error)
    {
        error = null;

        lock (_syncRoot)
        {
            if (Grid.GetAt(position.X, position.Y) is not CoreStabilizer stabilizer)
            {
                error = $"No Core Stabilizer at ({position.X}, {position.Y})";
                return false;
            }

            var visionActive = PowerUps.HasActive(PowerUpType.ElementalVision);
            var maxLevel = visionActive ? 99 : NucleusEnhancerLevel;
            if (nucleusNumber < 1 || nucleusNumber > maxLevel)
            {
                error = visionActive
                    ? $"Nucleus number {nucleusNumber} is not available. Maximum is 99 (Elemental Vision active)."
                    : $"Nucleus number {nucleusNumber} is not available. Maximum is {maxLevel} (Nucleus Enhancer level {maxLevel}).";
                return false;
            }

            stabilizer.ElementType = nucleusNumber;
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Moves a Core Stabilizer's single nucleus output to another side. The change
    /// is rejected while a connector is attached to the stabilizer.
    /// </summary>
    public bool TryConfigureCoreStabilizerOutputSide((int X, int Y) position, PortSide side, out string? error)
    {
        error = null;

        lock (_syncRoot)
        {
            if (Grid.GetAt(position.X, position.Y) is not CoreStabilizer stabilizer)
            {
                error = $"No Core Stabilizer at ({position.X}, {position.Y})";
                return false;
            }

            if (stabilizer.OutputSide == side) return true;

            if (_connectors.Any(connector =>
                    connector.From == position || connector.To == position))
            {
                error = "Remove the connector from the Core Stabilizer first.";
                return false;
            }

            stabilizer.SetOutputSide(side);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Reconciles runtime components, inventory capacity and queued atlas
    /// rewards with the purchased tech nodes. Idempotent: safe to call after
    /// every purchase or placement.
    /// </summary>
    public void ApplyPurchasedTechEffects()
    {
        lock (_syncRoot)
        {
            var efLevel = TechTree.GetNode("ef_time_reduction")?.CurrentLevel ?? 0;
            var nfLevel = TechTree.GetNode("nf_time_reduction")?.CurrentLevel ?? 0;
            var aaLevel = TechTree.GetNode("aa_time_reduction")?.CurrentLevel ?? 0;
            var acLevel = TechTree.GetNode("ac_time_reduction")?.CurrentLevel ?? 0;
            var cfLevel = TechTree.GetNode("cf_time_reduction")?.CurrentLevel ?? 0;
            var ceLevel = TechTree.GetNode("ce_success")?.CurrentLevel ?? 0;

            foreach (var filter in Grid.Components.OfType<ElectronFilterComponent>())
                filter.TimeReductionLevel = efLevel;
            foreach (var filter in Grid.Components.OfType<NucleusFilterComponent>())
                filter.TimeReductionLevel = nfLevel;
            foreach (var filter in Grid.Components.OfType<CompoundFilterComponent>())
                filter.TimeReductionLevel = cfLevel;
            foreach (var enhancer in Grid.Components.OfType<LinkEnhancer>())
                enhancer.TimeReductionLevel = cfLevel;
            foreach (var enricher in Grid.Components.OfType<CompoundEnricher>())
            {
                enricher.TimeReductionLevel = cfLevel;
                enricher.SuccessChanceLevel = ceLevel;
            }
            foreach (var accelerator in Grid.Components.OfType<AtomAcceleratorComponent>())
                accelerator.TimeReductionLevel = aaLevel;
            foreach (var collider in Grid.Components.OfType<AtomColliderComponent>())
                collider.TimeReductionLevel = acLevel;

            var targetSlots = 10
                + (TechTree.GetNode("inventory11")?.IsPurchased == true ? 1 : 0)
                + (TechTree.GetNode("inventory12")?.IsPurchased == true ? 1 : 0);
            if (Inventory.Slots.Length < targetSlots)
                Inventory.UpgradeSlots(targetSlots - Inventory.Slots.Length);

            var containerCapacity = GetContainerCapacityLocked();
            foreach (var container in Grid.Components.OfType<MatterContainer>()
                .Concat(Inventory.Slots.Select(slot => slot.Component).OfType<MatterContainer>()))
            {
                container.SetCapacity(containerCapacity);
            }

            DeliverPendingAtlasRewardsLocked();
        }
    }

    private int GetContainerCapacityLocked() =>
        50 + 10 * (TechTree.GetNode("container_capacity")?.CurrentLevel ?? 0);

    private (int X, int Y) FindFirstEmptyCell()
    {
        for (var radius = 0; ; radius++)
        {
            for (var y = -radius; y <= radius; y++)
            {
                for (var x = -radius; x <= radius; x++)
                {
                    if (Math.Max(Math.Abs(x), Math.Abs(y)) != radius) continue;
                    if (!IsCellAvailable((x, y))) continue;
                    return (x, y);
                }
            }
        }
    }

    /// <summary>
    /// A cell is available when no component occupies it and no connector path crosses it.
    /// </summary>
    private bool IsCellAvailable((int X, int Y) cell) =>
        !Grid.IsOccupied(cell.X, cell.Y) && !_connectors.Any(connector => connector.Cells.Contains(cell));
}

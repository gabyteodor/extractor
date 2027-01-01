// File: GameStateService.Components.cs
// Purpose: Component purchase costs, owned-instance counting, and component selling.
// Spec: Section 9 - Money & Economy
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

public partial class GameStateService
{
    /// <summary>
    /// Counts owned instances of a component type across the grid and inventory.
    /// </summary>
    /// <param name="typeId">Component catalog type id.</param>
    /// <returns>The total number of owned instances of that type.</returns>
    public int GetComponentInstanceCount(string typeId)
    {
        if (string.IsNullOrWhiteSpace(typeId)) return 0;

        lock (_syncRoot)
        {
            var gridCount = Grid.Components.Count(component =>
                string.Equals(component.TypeId, typeId, StringComparison.OrdinalIgnoreCase));
            var inventoryCount = Inventory.Slots.Count(slot =>
                slot.Component is not null &&
                string.Equals(slot.Component.TypeId, typeId, StringComparison.OrdinalIgnoreCase));
            return gridCount + inventoryCount;
        }
    }

    /// <summary>
    /// Gets the purchase cost of the next instance of a component type, including
    /// the per-instance price increase for all instances currently owned.
    /// </summary>
    /// <param name="typeId">Component catalog type id.</param>
    /// <returns>The purchase cost in money.</returns>
    public double GetComponentPurchaseCost(string typeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(typeId);
        lock (_syncRoot)
        {
            return ComponentCostCalculator.CalculateCost(typeId, GetComponentInstanceCount(typeId));
        }
    }

    /// <summary>
    /// Validates the target cell and balance, then creates and places a purchased
    /// component and charges its full cost. Purchase price is recorded on the
    /// component so selling it later refunds 100%.
    /// </summary>
    /// <param name="entry">The catalog entry to buy.</param>
    /// <param name="position">Target grid cell.</param>
    /// <param name="component">The placed component on success.</param>
    /// <param name="cost">The charged purchase cost.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the component was placed and paid for.</returns>
    public bool TryPlacePurchasedComponent(
        ComponentCatalogEntry entry,
        (int X, int Y) position,
        out Component? component,
        out double cost,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(entry);
        component = null;
        cost = 0;
        error = null;

        lock (_syncRoot)
        {
            if (Grid.IsOccupied(position.X, position.Y))
            {
                error = $"Cell ({position.X}, {position.Y}) is already occupied";
                return false;
            }

            if (IsConnectorCell(position.X, position.Y))
            {
                error = $"Cell ({position.X}, {position.Y}) is crossed by a connector";
                return false;
            }

            cost = GetComponentPurchaseCost(entry.TypeId);
            if (Money < cost)
            {
                error = $"Not enough money. Need {cost:F0} to buy {entry.Name}; balance is {Money:F0}.";
                return false;
            }

            var candidate = ComponentFactory.Create(entry, position);
            candidate.PurchasePrice = cost;
            if (!Grid.TryPlace(candidate))
            {
                error = $"Cell ({position.X}, {position.Y}) is already occupied";
                return false;
            }

            Money -= cost;
            component = candidate;
            return true;
        }
    }

    /// <summary>
    /// Sells (removes) a placed component, refunding 100% of its recorded purchase
    /// price and removing every connector attached to it. Locked components cannot
    /// be sold.
    /// </summary>
    /// <param name="position">Grid cell of the component to sell.</param>
    /// <param name="moneyEarned">Refund credited to the player's balance.</param>
    /// <param name="removedConnectors">Number of connectors removed with the component.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the component was sold.</returns>
    public bool TrySellGridComponent(
        (int X, int Y) position,
        out double moneyEarned,
        out int removedConnectors,
        out string? error)
    {
        moneyEarned = 0;
        removedConnectors = 0;
        error = null;

        lock (_syncRoot)
        {
            var component = Grid.GetAt(position.X, position.Y);
            if (component is null)
            {
                error = $"No component at ({position.X}, {position.Y})";
                return false;
            }

            if (component.IsLocked)
            {
                error = $"Component at ({position.X}, {position.Y}) is locked";
                return false;
            }

            moneyEarned = GetSellRefundLocked(component, includeFallback: true);
            Grid.RemoveAt(position.X, position.Y);
            NotifyComponentRemoved(position.X, position.Y);
            removedConnectors = RemoveConnectorsTouching(position.X, position.Y);
            Money += moneyEarned;
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Sells every unlocked component at the supplied grid positions, refunding
    /// their full purchase prices and removing attached connectors. Missing and
    /// locked cells are skipped.
    /// </summary>
    /// <param name="positions">Grid cells to sell.</param>
    /// <param name="soldCount">Number of components sold.</param>
    /// <param name="moneyEarned">Total refund credited to the player's balance.</param>
    /// <param name="removedConnectors">Number of connectors removed with the components.</param>
    /// <returns>true when at least one component was sold.</returns>
    public bool TrySellGridComponents(
        IReadOnlyList<(int X, int Y)> positions,
        out int soldCount,
        out double moneyEarned,
        out int removedConnectors)
    {
        soldCount = 0;
        moneyEarned = 0;
        removedConnectors = 0;

        if (positions is null || positions.Count == 0) return false;

        lock (_syncRoot)
        {
            var seen = new HashSet<(int X, int Y)>();
            foreach (var position in positions)
            {
                if (!seen.Add(position)) continue;

                var component = Grid.GetAt(position.X, position.Y);
                if (component is null || component.IsLocked) continue;

                var refund = GetSellRefundLocked(component, includeFallback: true);
                Grid.RemoveAt(position.X, position.Y);
                NotifyComponentRemoved(position.X, position.Y);
                removedConnectors += RemoveConnectorsTouching(position.X, position.Y);
                Money += refund;
                moneyEarned += refund;
                soldCount++;
            }
        }

        if (soldCount == 0) return false;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Sells a component stored in an inventory slot, refunding 100% of its
    /// purchase price. A stored container is delegated to container sale so its
    /// contents value, sale bonuses, recipe rewards and container refund apply.
    /// Selling frees a slot, so queued atlas rewards are delivered immediately.
    /// </summary>
    /// <param name="slotIndex">Zero-based inventory slot.</param>
    /// <param name="moneyEarned">Refund or sale proceeds credited to the balance.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the stored component was sold.</returns>
    public bool TrySellInventoryComponent(int slotIndex, out double moneyEarned, out string? error)
    {
        moneyEarned = 0;
        error = null;

        if (Inventory.GetComponent(slotIndex) is MatterContainer)
        {
            return TrySellContainer(slotIndex, out moneyEarned, out _, out error);
        }

        lock (_syncRoot)
        {
            if (Inventory.GetComponent(slotIndex) is not Component component)
            {
                error = $"No component in inventory slot {slotIndex + 1}";
                return false;
            }

            var refund = GetSellRefundLocked(component, includeFallback: true);
            if (!Inventory.TryRemoveAt(slotIndex, out var removed) || !ReferenceEquals(removed, component))
            {
                error = "The inventory slot changed before the component could be sold";
                return false;
            }

            NotifyInventoryComponentRemoved(slotIndex);
            moneyEarned = refund;
            Money += moneyEarned;
            DeliverPendingAtlasRewardsLocked();
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Gets the full money returned when selling a stored container: boosted
    /// contents value plus 100% of the container's purchase price.
    /// </summary>
    /// <param name="container">The container to value for sale.</param>
    /// <returns>Total sale value in money.</returns>
    public double CalculateContainerSaleValue(MatterContainer container)
    {
        ArgumentNullException.ThrowIfNull(container);
        return CalculateSaleProceeds(AtomMoneyCalculator.CalculateMoney(container))
            + ComponentCostCalculator.GetRefund(container);
    }

    /// <summary>
    /// Gets the money returned when selling a component, using its recorded
    /// purchase price or the first-instance fallback price when no price was recorded.
    /// </summary>
    /// <param name="component">The component to value.</param>
    /// <returns>The refund amount in money.</returns>
    public double CalculateComponentRefund(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);
        lock (_syncRoot) return GetSellRefundLocked(component, includeFallback: true);
    }

    /// <summary>
    /// Resolves the refund for a component. Recorded purchase prices are always
    /// used first. Components without a recorded price (for example legacy saves
    /// or manually created instances) fall back to the first-instance price for
    /// their type when fallback is allowed; invalid negative prices refund zero.
    /// </summary>
    private double GetSellRefundLocked(Component component, bool includeFallback)
    {
        var recorded = ComponentCostCalculator.GetRefund(component);
        if (recorded > 0) return recorded;
        if (!includeFallback) return 0;
        if (component.PurchasePrice < 0 || double.IsNaN(component.PurchasePrice)
            || double.IsInfinity(component.PurchasePrice))
        {
            return 0;
        }

        var ownedCount = GetComponentInstanceCount(component.TypeId);
        return ComponentCostCalculator.CalculateCost(component.TypeId, Math.Max(0, ownedCount - 1));
    }
}

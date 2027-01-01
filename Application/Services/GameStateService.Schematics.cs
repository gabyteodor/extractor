// File: GameStateService.Schematics.cs
// Purpose: Owned schematic licenses, purchases and finite-cost schematic usage.
// Spec: Section 10 - Schematix feature
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

public partial class GameStateService
{
    private readonly List<Schematic> _ownedSchematics = new();

    /// <summary>Whether the player has purchased the Schematix market tech node.</summary>
    public bool HasSchematixUnlocked =>
        TechTree.GetNode(TechTree.SchematixId)?.IsPurchased == true;

    /// <summary>A snapshot of every schematic license the player owns.</summary>
    public IReadOnlyList<Schematic> OwnedSchematics
    {
        get
        {
            lock (_syncRoot) return _ownedSchematics.ToArray();
        }
    }

    /// <summary>
    /// Purchases a schematic license. The schematic price is paid once; usage
    /// later charges the derived component cost and consumes matching components.
    /// </summary>
    /// <param name="schematic">The market listing being purchased.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the license was added and the price paid.</returns>
    public bool TryPurchaseSchematic(Schematic schematic, out string? error)
    {
        ArgumentNullException.ThrowIfNull(schematic);
        error = null;

        lock (_syncRoot)
        {
            if (_ownedSchematics.Any(owned =>
                    string.Equals(owned.Id, schematic.Id, StringComparison.Ordinal)))
            {
                error = "You already own this schematic.";
                return false;
            }

            if (Money < schematic.SchematicPrice)
            {
                error = $"Not enough money. Need {schematic.SchematicPrice:F0} to buy '{schematic.Name}'; balance is {Money:F0}.";
                return false;
            }

            Money -= schematic.SchematicPrice;
            _ownedSchematics.Add(schematic);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Credits delayed market earnings to this player's balance. Used when a
    /// seller was offline (or not loaded) when a buyer purchased their listing.
    /// </summary>
    /// <param name="amount">The amount to add.</param>
    public void CreditSchematicEarnings(double amount)
    {
        if (!double.IsFinite(amount) || amount <= 0) return;

        lock (_syncRoot)
        {
            Money += amount;
            UnlockAchievementLocked(AchievementIds.FirstMarketSale);
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Uses an owned schematic. Matching components are consumed from inventory
    /// first and from unlocked grid placements for any shortfall. The schematic's
    /// component cost is charged, then a fresh copy of the arrangement is placed
    /// on the first free footprint. The arrangement then produces output through
    /// the normal production loop. Nothing is changed on failure.
    /// </summary>
    /// <param name="schematicId">Identity of an owned schematic.</param>
    /// <param name="anchor">Top-left cell of the deployed arrangement.</param>
    /// <param name="fromInventory">Components consumed from inventory.</param>
    /// <param name="fromGrid">Components consumed from the grid.</param>
    /// <param name="cost">Component cost charged for this use.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the arrangement was deployed.</returns>
    public bool TryUseSchematic(
        string schematicId,
        out (int X, int Y) anchor,
        out int fromInventory,
        out int fromGrid,
        out double cost,
        out string? error)
    {
        anchor = default;
        fromInventory = 0;
        fromGrid = 0;
        cost = 0;
        error = null;

        if (string.IsNullOrWhiteSpace(schematicId))
        {
            error = "A schematic is required.";
            return false;
        }

        bool success;
        lock (_syncRoot)
        {
            var schematic = _ownedSchematics.FirstOrDefault(owned =>
                string.Equals(owned.Id, schematicId.Trim(), StringComparison.Ordinal));
            if (schematic is null)
            {
                error = "You do not own this schematic.";
                return false;
            }

            cost = schematic.ComponentCost;
            if (Money < cost)
            {
                error = $"Not enough money. Need {cost:F0} to use '{schematic.Name}'; balance is {Money:F0}.";
                return false;
            }

            var remaining = schematic.Components
                .GroupBy(component => component.Template.TypeId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

            var inventorySources = new List<(int Slot, Component Component)>();
            for (var slot = 0; slot < Inventory.Slots.Length; slot++)
            {
                var component = Inventory.GetComponent(slot);
                if (component is null) continue;
                if (!remaining.TryGetValue(component.TypeId, out var needed) || needed <= 0) continue;

                inventorySources.Add((slot, component));
                remaining[component.TypeId] = needed - 1;
            }

            var gridSources = new List<Component>();
            foreach (var component in Grid.Components
                .Where(component => !component.IsLocked)
                .OrderByDescending(component =>
                    Math.Abs(component.Position.X) + Math.Abs(component.Position.Y)))
            {
                if (!remaining.TryGetValue(component.TypeId, out var needed) || needed <= 0) continue;

                gridSources.Add(component);
                remaining[component.TypeId] = needed - 1;
            }

            var missing = remaining
                .Where(entry => entry.Value > 0)
                .Select(entry => $"{entry.Value}x {entry.Key}")
                .ToArray();
            if (missing.Length > 0)
            {
                error = $"Missing components: {string.Join(", ", missing)}.";
                return false;
            }

            var originalConnectors = _connectors.ToArray();
            var originalActivity = new Dictionary<Connector, double>(_connectionActivity);

            foreach (var (slot, component) in inventorySources)
            {
                if (!Inventory.TryRemoveAt(slot, out var removed) || !ReferenceEquals(removed, component))
                {
                    RestoreUseSourcesLocked(inventorySources, gridSources, originalConnectors, originalActivity);
                    error = "The inventory changed while the schematic was being used.";
                    return false;
                }
            }

            foreach (var component in gridSources)
            {
                Grid.RemoveAt(component.Position.X, component.Position.Y);
                RemoveConnectorsTouching(component.Position.X, component.Position.Y);
            }

            if (!TryFindSchematicAnchor(schematic.GridWidth, schematic.GridHeight, out anchor))
            {
                RestoreUseSourcesLocked(inventorySources, gridSources, originalConnectors, originalActivity);
                error = $"No free {schematic.GridWidth}x{schematic.GridHeight} area is available near the grid origin.";
                return false;
            }

            var placed = new List<Component>();
            var added = new List<Connector>();
            foreach (var component in schematic.Components)
            {
                var position = (X: anchor.X + component.OffsetX, Y: anchor.Y + component.OffsetY);
                var copy = ComponentCloner.CreateFreshCopy(component.Template, position);
                if (!Grid.TryPlace(copy))
                {
                    RollbackUseLocked(placed, added, inventorySources, gridSources,
                        originalConnectors, originalActivity);
                    error = $"Cell ({position.X}, {position.Y}) is already occupied.";
                    return false;
                }

                placed.Add(copy);
            }

            foreach (var connection in schematic.Connections)
            {
                var from = (X: anchor.X + connection.FromOffsetX, Y: anchor.Y + connection.FromOffsetY);
                var to = (X: anchor.X + connection.ToOffsetX, Y: anchor.Y + connection.ToOffsetY);
                if (!ConnectionRules.CanConnect(Grid, _connectors,
                        from, connection.FromSide, to, connection.ToSide, out var connectionError))
                {
                    RollbackUseLocked(placed, added, inventorySources, gridSources,
                        originalConnectors, originalActivity);
                    error = connectionError ?? "The schematic connection could not be recreated.";
                    return false;
                }

                var source = Grid.GetAt(from.X, from.Y);
                if (source is null)
                {
                    RollbackUseLocked(placed, added, inventorySources, gridSources,
                        originalConnectors, originalActivity);
                    error = "The schematic's source component is missing.";
                    return false;
                }

                var outputIndex = connection.OutputIndex;
                if (outputIndex >= 0)
                {
                    var slots = ConnectionRules.GetOutputSlots(from, source.TypeId, _connectors);
                    if (outputIndex >= slots.Length || slots[outputIndex] is not null)
                    {
                        RollbackUseLocked(placed, added, inventorySources, gridSources,
                            originalConnectors, originalActivity);
                        error = $"{source.TypeId} output role {outputIndex} is invalid or already in use.";
                        return false;
                    }
                }
                else
                {
                    outputIndex = ConnectionRules.FindFreeOutputIndex(from, source.TypeId, _connectors);
                    if (outputIndex < 0)
                    {
                        RollbackUseLocked(placed, added, inventorySources, gridSources,
                            originalConnectors, originalActivity);
                        error = $"{source.TypeId} has no free output role.";
                        return false;
                    }
                }

                if (!ConnectorRouter.TryRoute(Grid, _connectors,
                        from, connection.FromSide, to, connection.ToSide, out var cells))
                {
                    RollbackUseLocked(placed, added, inventorySources, gridSources,
                        originalConnectors, originalActivity);
                    error = "No free route between the schematic's connector ports.";
                    return false;
                }

                var routed = new Connector(
                    from, connection.FromSide, to, connection.ToSide, cells, outputIndex);
                AddConnector(routed);
                added.Add(routed);
            }

            foreach (var component in gridSources)
                NotifyComponentRemoved(component.Position.X, component.Position.Y);
            foreach (var (slot, _) in inventorySources)
                NotifyInventoryComponentRemoved(slot);

            Money -= cost;
            ApplyPurchasedTechEffects();
            DeliverPendingAtlasRewardsLocked();

            fromInventory = inventorySources.Count;
            fromGrid = gridSources.Count;
            success = true;
        }

        if (success) Changed?.Invoke(this, EventArgs.Empty);
        return success;
    }

    private void RollbackUseLocked(
        List<Component> placed,
        List<Connector> added,
        List<(int Slot, Component Component)> inventorySources,
        List<Component> gridSources,
        IReadOnlyList<Connector> originalConnectors,
        IReadOnlyDictionary<Connector, double> originalActivity)
    {
        foreach (var connector in added)
            RemoveConnector(connector);
        foreach (var component in placed)
            Grid.RemoveAt(component.Position.X, component.Position.Y);

        RestoreUseSourcesLocked(inventorySources, gridSources, originalConnectors, originalActivity);
    }

    private void RestoreUseSourcesLocked(
        IReadOnlyList<(int Slot, Component Component)> inventorySources,
        IReadOnlyList<Component> gridSources,
        IReadOnlyList<Connector> originalConnectors,
        IReadOnlyDictionary<Connector, double> originalActivity)
    {
        _connectors.Clear();
        _connectors.AddRange(originalConnectors);
        _connectionActivity.Clear();
        foreach (var entry in originalActivity)
            _connectionActivity[entry.Key] = entry.Value;

        foreach (var component in gridSources)
            Grid.TryPlace(component);

        foreach (var (slot, component) in inventorySources)
        {
            if (Inventory.Slots[slot].Component is not null) continue;
            Inventory.Slots[slot] = new InventorySlot(component);
            Inventory.CurrentSlots++;
        }
    }

    private bool TryFindSchematicAnchor(int width, int height, out (int X, int Y) anchor)
    {
        anchor = default;
        if (width <= 0 || height <= 0) return false;

        // Snapshot occupied and routed cells once. A candidate footprint is
        // blocked only when one of these cells falls inside its rectangle.
        var blocked = new HashSet<(int X, int Y)>();
        foreach (var component in Grid.Components)
            blocked.Add(component.Position);
        foreach (var connector in _connectors)
        {
            foreach (var cell in connector.Cells)
                blocked.Add(cell);
        }
        var blockedCells = blocked.ToArray();

        // Search rings around the origin. The grid is infinite, but this keeps
        // one-click deployment close to the player's existing factory.
        for (var radius = 0; radius <= 512; radius++)
        {
            for (var y = -radius; y <= radius; y++)
            {
                if (y == -radius || y == radius)
                {
                    for (var x = -radius; x <= radius; x++)
                    {
                        if (IsFootprintFree((x, y), width, height, blockedCells))
                        {
                            anchor = (x, y);
                            return true;
                        }
                    }
                }
                else
                {
                    if (IsFootprintFree((-radius, y), width, height, blockedCells))
                    {
                        anchor = (-radius, y);
                        return true;
                    }

                    if (IsFootprintFree((radius, y), width, height, blockedCells))
                    {
                        anchor = (radius, y);
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool IsFootprintFree(
        (int X, int Y) anchor,
        int width,
        int height,
        IReadOnlyList<(int X, int Y)> blockedCells)
    {
        var left = (long)anchor.X;
        var top = (long)anchor.Y;
        var right = left + width - 1;
        var bottom = top + height - 1;
        foreach (var cell in blockedCells)
        {
            if (cell.X >= left && cell.X <= right && cell.Y >= top && cell.Y <= bottom)
                return false;
        }

        return true;
    }
}

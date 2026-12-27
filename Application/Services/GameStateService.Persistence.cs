// File: GameStateService.Persistence.cs
// Purpose: Captures and restores the durable state of one player's game.
// Part of: Elemental Synthesis - Game Specification

using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

public partial class GameStateService
{
    /// <summary>
    /// Captures money, research atoms, the grid, connectors, inventory and tech
    /// tree as a consistent snapshot. In-flight production buffers are not included.
    /// </summary>
    public GameSaveData CaptureSave()
    {
        lock (_syncRoot)
        {
            return new GameSaveData
            {
                SavedAt = DateTimeOffset.UtcNow,
                Money = Money,
                Atoms = Atoms,
                GridComponents = Grid.Components
                    .Select(GameSaveSerializer.CaptureComponent)
                    .ToList(),
                Connectors = _connectors
                    .Select(GameSaveSerializer.CaptureConnector)
                    .ToList(),
                InventorySlots = Inventory.Slots
                    .Select(slot => slot.Component is null
                        ? null
                        : GameSaveSerializer.CaptureComponent(slot.Component))
                    .ToList(),
                TechNodes = TechTree.GetAllNodes()
                    .Select(GameSaveSerializer.CaptureTechNode)
                    .ToList(),
                Atlas = Atlas.CaptureData()
            };
        }
    }

    /// <summary>
    /// Replaces the current state with a saved snapshot. The snapshot is fully
    /// validated and rebuilt before the live state is touched, so a corrupt save
    /// leaves the game unchanged.
    /// </summary>
    /// <param name="data">The snapshot to restore, or null.</param>
    /// <returns>true when the snapshot was restored.</returns>
    public bool TryRestoreSave(GameSaveData? data)
    {
        if (data is null) return false;

        List<Component> gridComponents;
        List<Connector> connectors;
        List<Component?> inventoryComponents;
        try
        {
            gridComponents = data.GridComponents
                .Select(GameSaveSerializer.RestoreComponent)
                .ToList();
            if (gridComponents.Select(component => component.Position).Distinct().Count() != gridComponents.Count)
            {
                return false;
            }

            connectors = data.Connectors
                .Select(GameSaveSerializer.RestoreConnector)
                .ToList();
            var gridByPosition = gridComponents.ToDictionary(component => component.Position);
            var assigned = connectors.Where(connector => connector.OutputIndex >= 0).ToList();
            for (var index = 0; index < connectors.Count; index++)
            {
                var connector = connectors[index];
                if (connector.OutputIndex >= 0) continue;
                if (!gridByPosition.TryGetValue(connector.From, out var source)) continue;

                var outputIndex = ConnectionRules.FindFreeOutputIndex(
                    connector.From, source.TypeId, assigned);
                if (outputIndex >= 0)
                {
                    connectors[index] = connector with { OutputIndex = outputIndex };
                    assigned.Add(connectors[index]);
                }
            }

            inventoryComponents = data.InventorySlots
                .Select(slot => slot is null ? null : GameSaveSerializer.RestoreComponent(slot))
                .ToList();
            if (inventoryComponents.Count(component => component is not null) > 20)
            {
                // Inventory can never hold more than its maximum number of slots.
                return false;
            }
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return false;
        }

        lock (_syncRoot)
        {
            Grid.Clear();
            _connectors.Clear();
            _connectionActivity.Clear();

            foreach (var savedNode in data.TechNodes)
            {
                var node = TechTree.GetNode(savedNode.Id);
                if (node is null) continue;
                node.IsUnlocked = savedNode.IsUnlocked;
                node.IsPurchased = savedNode.IsPurchased;
                node.CurrentLevel = savedNode.CurrentLevel;
            }

            Money = data.Money;
            Atoms = data.Atoms;

            Atlas.Restore(data.Atlas);

            // Reset the inventory, then resize it to what the restored tech allows.
            for (var index = 0; index < Inventory.Slots.Length; index++)
            {
                Inventory.Slots[index] = new InventorySlot();
            }

            Inventory.CurrentSlots = 0;
            ApplyPurchasedTechEffects();

            for (var index = 0; index < inventoryComponents.Count; index++)
            {
                var component = inventoryComponents[index];
                if (component is null) continue;

                if (index >= Inventory.Slots.Length)
                {
                    Inventory.UpgradeSlots(index + 1 - Inventory.Slots.Length);
                }

                Inventory.Slots[index] = new InventorySlot(component);
                Inventory.CurrentSlots++;
            }

            foreach (var component in gridComponents)
            {
                Grid.TryPlace(component);
            }

            foreach (var connector in connectors)
            {
                _connectors.Add(connector);
            }

            // Reconcile container capacities and timed-component levels with the tech tree.
            ApplyPurchasedTechEffects();
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}

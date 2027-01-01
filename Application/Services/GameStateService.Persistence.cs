// File: GameStateService.Persistence.cs
// Purpose: Captures and restores the durable state of one player's game.
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

public partial class GameStateService
{
    /// <summary>
    /// Captures money, research atoms, the grid, connectors, inventory, tech
    /// tree, atlas state (including queued inventory rewards), power-ups,
    /// Codex discoveries and owned schematics as a consistent snapshot.
    /// In-flight production buffers are not included.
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
                Atlas = Atlas.CaptureData(),
                PendingAtlasRewards = _pendingAtlasRewards
                    .Select(reward => new GameSaveData.PendingAtlasRewardData
                    {
                        Type = (int)reward.Type,
                        Money = reward.Money,
                        Detail = reward.Detail
                    })
                    .ToList(),
                PowerUps = PowerUps.CaptureData(),
                Codex = Codex.CaptureData(),
                Achievements = Achievements.CaptureData(),
                Quests = Quests.CaptureData(),
                OwnedSchematics = _ownedSchematics
                    .Select(SchematicSerializer.Capture)
                    .ToList()
            };
        }
    }

    /// <summary>
    /// Replaces the current state with a saved snapshot. Canonical component metadata
    /// and the complete connector network are validated and rebuilt before the live
    /// state is touched, so a corrupt save leaves the game unchanged.
    /// </summary>
    /// <param name="data">The snapshot to restore, or null.</param>
    /// <returns>true when the snapshot was restored.</returns>
    public bool TryRestoreSave(GameSaveData? data)
    {
        if (data is null) return false;

        List<Component> gridComponents;
        List<Connector> connectors;
        List<Component?> inventoryComponents;
        var ownedSchematics = new List<Schematic>();
        var pendingRewards = new List<AtlasPrize>();
        try
        {
            foreach (var savedSchematic in data.OwnedSchematics ?? new List<SchematicData>())
            {
                if (savedSchematic is null) continue;
                var schematic = SchematicSerializer.Restore(savedSchematic);
                if (ownedSchematics.All(existing =>
                        !string.Equals(existing.Id, schematic.Id, StringComparison.Ordinal)))
                {
                    ownedSchematics.Add(schematic);
                }
            }

            foreach (var savedReward in data.PendingAtlasRewards
                ?? new List<GameSaveData.PendingAtlasRewardData>())
            {
                if (savedReward is null) continue;
                if (!Enum.IsDefined(typeof(AtlasPrizeType), savedReward.Type)) continue;
                pendingRewards.Add(new AtlasPrize
                {
                    Type = (AtlasPrizeType)savedReward.Type,
                    Money = savedReward.Money,
                    Detail = savedReward.Detail ?? string.Empty
                });
            }

            gridComponents = data.GridComponents
                .Select(GameSaveSerializer.RestoreComponent)
                .ToList();
            if (gridComponents.Select(component => component.Position).Distinct().Count() != gridComponents.Count)
            {
                return false;
            }

            var candidateGrid = new ComponentGrid();
            foreach (var component in gridComponents)
            {
                if (!candidateGrid.TryPlace(component)) return false;
            }

            connectors = data.Connectors
                .Select(GameSaveSerializer.RestoreConnector)
                .ToList();
            if (!ConnectorNetworkValidator.TryValidate(candidateGrid, connectors, out var validatedConnectors))
            {
                return false;
            }
            connectors = validatedConnectors.ToList();

            inventoryComponents = data.InventorySlots
                .Select(slot =>
                {
                    var component = slot is null ? null : GameSaveSerializer.RestoreComponent(slot);
                    if (component is MatterContainer container) container.SetAlarmsEnabled(false);
                    return component;
                })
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
            _pendingAtlasRewards.Clear();
            _ownedSchematics.Clear();
            Quests.Clear();

            foreach (var savedNode in data.TechNodes)
            {
                var node = TechTree.GetNode(savedNode.Id);
                if (node is null) continue;
                var availableByDefault = node.IsUnlocked;
                node.IsUnlocked = savedNode.IsUnlocked || availableByDefault;
                node.IsPurchased = savedNode.IsPurchased;
                node.CurrentLevel = savedNode.CurrentLevel;
            }

            TechTree.RefreshUnlockedNodes();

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

            _pendingAtlasRewards.AddRange(pendingRewards);
            _ownedSchematics.AddRange(ownedSchematics);

            // Reconcile container capacities and timed-component levels with the tech tree.
            ApplyPurchasedTechEffects();

            PendingPowerUpActivation = null;
            PowerUps.Restore(data.PowerUps, IsValidPowerUpTarget);
            Codex.Restore(data.Codex);
            Achievements.Restore(data.Achievements);
            Quests.Restore(data.Quests);
            ResetAchievementBaselinesLocked();
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}

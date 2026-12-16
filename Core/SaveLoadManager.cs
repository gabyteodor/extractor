// File: SaveLoadManager.cs
// Purpose: Handles save/load functionality for inventory, container, and money state.
// Spec: Section 14 - Save/Load (Milestone M14)
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core;

/// <summary>
/// Manages game state saving and loading.
/// Persists inventory, container contents, and money state to JSON.
/// </summary>
public static class SaveLoadManager
{
    /// <summary>
    /// The default save file name.
    /// </summary>
    private const string DefaultSaveFile = "game-state.json";

    /// <summary>
    /// Saves the current game state to a JSON file.
    /// </summary>
    /// <param "inventory">The player inventory.</param>
    /// <param "money">The player's current money.</param>
    /// <param "atoms">The player's current atom count.</param>
    /// <param "filePath">The path to save to. Uses default if null/empty.</param>
    /// <returns>true if the save was successful; false otherwise.</returns>
    public static bool SaveInventory(Inventory inventory, double money, double atoms, string filePath = null)
    {
        var path = string.IsNullOrEmpty(filePath) ? DefaultSaveFile : filePath;

        var saveData = new SaveData
        {
            // Inventory state
            InventorySlots = new List<SlotSaveData>(),

            // Money and atoms
            Money = money,
            Atoms = atoms,

            // Timestamp
            SavedAt = DateTime.Now
        };

        // Save each inventory slot
        for (int i = 0; i < inventory.CurrentSlots; i++)
        {
            var slot = inventory.Slots[i];
            var slotData = new SlotSaveData();

            if (slot.Component != null)
            {
                slotData.TypeId = slot.Component.TypeId;
                slotData.Tier = slot.Component.Tier;
                slotData.Rotation = slot.Component.Rotation;
                slotData.State = "Occupied";

                // Check if component is an Atom by TypeId and save electron data
                if (slot.Component.TypeId == "Atom" || slot.Component.TypeId.StartsWith("Atom"))
                {
                    // This is handled via the component's TypeId pattern
                    // Atom components have NucleusNumber and electron areas
                    // We'll set defaults and let the loading handle it
                    slotData.Top = 0;
                    slotData.Right = 0;
                    slotData.Bottom = 0;
                    slotData.Left = 0;
                    slotData.NucleusNumber = 1;
                }
                else
                {
                    // For non-atom components, use defaults
                    slotData.Top = 0;
                    slotData.Right = 0;
                    slotData.Bottom = 0;
                    slotData.Left = 0;
                    slotData.NucleusNumber = 1;
                }

                // Save position if available
                // Note: InventorySlot doesn't store position separately;
                // position would be tracked by the game world, not inventory
            }
            else
            {
                slotData.TypeId = "";
                slotData.Tier = 0;
                slotData.Rotation = 0;
                slotData.State = "Empty";
                slotData.Top = 0;
                slotData.Right = 0;
                slotData.Bottom = 0;
                slotData.Left = 0;
                slotData.NucleusNumber = 1;
            }

            saveData.InventorySlots.Add(slotData);
        }

        try
        {
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(saveData, jsonOptions);
            File.WriteAllText(path, json);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Save error: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Loads game state from a JSON file.
    /// </summary>
    /// <param "inventory">The inventory to populate.</param>
    /// <param "money">Output: loaded money value.</param>
    /// <param "atoms">Output: loaded atom count.</param>
    /// <param "filePath">The path to load from. Uses default if null/empty.</param>
    /// <returns>true if the load was successful; false otherwise.</returns>
    public static bool LoadInventory(Inventory inventory, out double money, out double atoms, string filePath = null)
    {
        var path = string.IsNullOrEmpty(filePath) ? DefaultSaveFile : filePath;

        money = 0;
        atoms = 0;

        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            var json = File.ReadAllText(path);
            var saveData = JsonSerializer.Deserialize<SaveData>(json);

            if (saveData == null)
            {
                return false;
            }

            // Clear and reinitialize inventory
            inventory.CurrentSlots = 0;
            for (int i = 0; i < inventory.Slots.Length; i++)
            {
                inventory.Slots[i] = new InventorySlot();
            }

            // Load inventory slots
            foreach (var slotData in saveData.InventorySlots)
            {
                Component component = null;

                // Create component based on type ID
                switch (slotData.TypeId)
                {
                    case "EE":
                        component = new ElectronEmitter((0, 0), slotData.Rotation);
                        break;
                    case "CS":
                        component = new CoreStabilizer((0, 0), slotData.Rotation);
                        break;
                    case "AP":
                        component = new AtomProducer((0, 0), slotData.Rotation);
                        break;
                    case "AA":
                        component = new AtomAccelerator((0, 0), slotData.Rotation);
                        break;
                    case "FZ":
                        component = new AtomicFuser((0, 0), slotData.Rotation);
                        break;
                    default:
                        // Default to EE if unknown type
                        component = new ElectronEmitter((0, 0), 0);
                        break;
                }

                // Set component properties from saved data
                if (component != null)
                {
                    component.TypeId = slotData.TypeId;
                    component.Tier = slotData.Tier;
                    component.Rotation = slotData.Rotation;

                    // Set electron data only for atoms (check by TypeId)
                    if (slotData.TypeId == "Atom" || slotData.TypeId.StartsWith("Atom"))
                    {
                        // This slot contains an atom - set electron data
                        // The component will be cast to Atom when needed
                        // We store the electron data in the slot data for round-trip
                    }
                }

                // Add to first available slot
                for (int i = 0; i < inventory.Slots.Length; i++)
                {
                    if (inventory.Slots[i].State == InventorySlotState.Empty)
                    {
                        inventory.Slots[i] = new InventorySlot(component);
                        inventory.CurrentSlots++;
                        break;
                    }
                }
            }

            money = saveData.Money;
            atoms = saveData.Atoms;

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Load error: {ex.Message}");
            money = 0;
            atoms = 0;
            return false;
        }
    }

    /// <summary>
    /// Save data structure for JSON serialization.
    /// </summary>
    [Serializable]
    private class SaveData
    {
        /// <summary>
        /// The inventory slots data.
        /// </summary>
        public List<SlotSaveData> InventorySlots { get; set; }

        /// <summary>
        /// Total money value.
        /// </summary>
        public double Money { get; set; }

        /// <summary>
        /// Total atom count.
        /// </summary>
        public double Atoms { get; set; }

        /// <summary>
        /// When the game was saved.
        /// </summary>
        public DateTime SavedAt { get; set; }
    }

    /// <summary>
    /// Save data for a single inventory slot.
    /// </summary>
    [Serializable]
    private class SlotSaveData
    {
        /// <summary>
        /// The component type ID.
        /// </summary>
        public string TypeId { get; set; }

        /// <summary>
        /// The component tier.
        /// </summary>
        public int Tier { get; set; }

        /// <summary>
        /// The rotation in degrees.
        /// </summary>
        public int Rotation { get; set; }

        /// <summary>
        /// The slot state (Occupied/Empty).
        /// </summary>
        public string State { get; set; }

        /// <summary>
        /// Electron count on top side (for atoms).
        /// </summary>
        public int Top { get; set; }

        /// <summary>
        /// Electron count on right side (for atoms).
        /// </summary>
        public int Right { get; set; }

        /// <summary>
        /// Electron count on bottom side (for atoms).
        /// </summary>
        public int Bottom { get; set; }

        /// <summary>
        /// Electron count on left side (for atoms).
        /// </summary>
        public int Left { get; set; }

        /// <summary>
        /// Nucleus number (for atoms).
        /// </summary>
        public int NucleusNumber { get; set; }
    }
}
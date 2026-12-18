// File: Inventory.cs
// Purpose: Player inventory system with 10 slots and capacity upgrades.
// Spec: Section 8.2 - Inventory System
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents an inventory slot that can hold a component or be empty.
/// </summary>
public enum InventorySlotState
{
    /// <summary>
    /// Slot is empty.
    /// </summary>
    Empty,

    /// <summary>
    /// Slot contains a component.
    /// </summary>
    Occupied
}

/// <summary>
/// Represents an inventory slot.
/// </summary>
public class InventorySlot
{
    /// <summary>
    /// The component stored in this slot, or null if empty.
    /// </summary>
    public Component? Component { get; set; }

    /// <summary>
    /// The state of this slot.
    /// </summary>
    public InventorySlotState State { get; set; }

    /// <summary>
    /// Creates a new empty inventory slot.
    /// </summary>
    public InventorySlot()
    {
        Component = null;
        State = InventorySlotState.Empty;
    }

    /// <summary>
    /// Creates a new inventory slot with a component.
    /// </summary>
    /// <param "component">The component to store.</param>
    public InventorySlot(Component component)
    {
        Component = component;
        State = InventorySlotState.Occupied;
    }
}

/// <summary>
/// Player inventory with 10 slots and capacity upgrade support.
/// </summary>
public class Inventory
{
    /// <summary>
    /// Maximum number of slots (base 10, upgradable).
    /// </summary>
    public int _maxSlots;

    /// <summary>
    /// Current number of slots.
    /// </summary>
    public int CurrentSlots { get; set; }

    /// <summary>
    /// The slots in the inventory.
    /// </summary>
    public InventorySlot[] Slots { get; private set; }

    /// <summary>
    /// Whether the inventory is full.
    /// </summary>
    public bool IsFull => CurrentSlots >= _maxSlots;

    /// <summary>
    /// Creates a new Inventory with the default 10 slots.
    /// </summary>
    public Inventory()
    {
        _maxSlots = 10;
        CurrentSlots = 0;
        Slots = new InventorySlot[_maxSlots];

        // Initialize all slots as empty
        for (int i = 0; i < _maxSlots; i++)
        {
            Slots[i] = new InventorySlot();
        }
    }

    /// <summary>
    /// Creates an Inventory with a custom number of slots.
    /// </summary>
    /// <param "maxSlots">The maximum number of slots.</param>
    public Inventory(int maxSlots)
    {
        _maxSlots = maxSlots;
        CurrentSlots = 0;
        Slots = new InventorySlot[_maxSlots];

        // Initialize all slots as empty
        for (int i = 0; i < _maxSlots; i++)
        {
            Slots[i] = new InventorySlot();
        }
    }

    /// <summary>
    /// Adds a component to the first empty inventory slot.
    /// </summary>
    /// <param name="component">The component to add.</param>
    /// <returns>true if the component was added successfully; false if inventory is full.</returns>
    public bool AddComponent(Component component) => AddComponent(component, out _);

    /// <summary>
    /// Adds a component to the first empty inventory slot and returns its index.
    /// </summary>
    /// <param name="component">The component to add.</param>
    /// <param name="slotIndex">The occupied slot index, or -1 when inventory is full.</param>
    /// <returns>true if the component was added successfully; false if inventory is full.</returns>
    public bool AddComponent(Component component, out int slotIndex)
    {
        ArgumentNullException.ThrowIfNull(component);
        slotIndex = -1;

        for (int i = 0; i < Slots.Length; i++)
        {
            if (Slots[i].State == InventorySlotState.Empty)
            {
                Slots[i] = new InventorySlot(component);
                CurrentSlots++;
                slotIndex = i;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Removes a component from the inventory.
    /// </summary>
    /// <param "componentTypeId">The type ID of the component to remove.</param>
    /// <returns>true if the component was removed successfully; false if not found.</returns>
    public bool RemoveComponent(string componentTypeId)
    {
        for (int i = 0; i < Slots.Length; i++)
        {
            if (Slots[i].State == InventorySlotState.Occupied && Slots[i].Component?.TypeId == componentTypeId)
            {
                return TryRemoveAt(i, out _);
            }
        }

        return false;
    }

    /// <summary>
    /// Removes and returns the component at a specific inventory slot.
    /// </summary>
    /// <param name="slotIndex">The slot index (0-based).</param>
    /// <param name="component">The removed component, or null when the slot is empty or invalid.</param>
    /// <returns>true when an occupied slot was emptied.</returns>
    public bool TryRemoveAt(int slotIndex, out Component? component)
    {
        component = null;
        if (slotIndex < 0 || slotIndex >= Slots.Length ||
            Slots[slotIndex].State != InventorySlotState.Occupied ||
            Slots[slotIndex].Component is null)
        {
            return false;
        }

        component = Slots[slotIndex].Component;
        Slots[slotIndex] = new InventorySlot();
        CurrentSlots--;
        return true;
    }

    /// <summary>
    /// Gets a component from the inventory by slot index.
    /// </summary>
    /// <param "slotIndex">The index of the slot (0-based).</param>
    /// <returns>The component if found, null otherwise.</returns>
    public Component? GetComponent(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < _maxSlots)
        {
            return Slots[slotIndex].Component;
        }

        return null;
    }

    /// <summary>
    /// Upgrades the inventory to add more slots.
    /// </summary>
    /// <param "upgradeSlots">The number of additional slots to add.</param>
    /// <returns>true if the upgrade was successful; false if at maximum.</returns>
    public bool UpgradeSlots(int upgradeSlots)
    {
        // Base max is 10, can upgrade up to 20 slots total
        int maxAllowed = 20;

        if (_maxSlots + upgradeSlots > maxAllowed)
        {
            return false; // Cannot exceed maximum
        }

        // Add new slots
        _maxSlots += upgradeSlots;

        // Resize the slots array
        var newSlots = new InventorySlot[_maxSlots];

        // Copy every existing slot so occupied slots after an empty one are preserved.
        Array.Copy(Slots, newSlots, Slots.Length);

        // Initialize only the newly added slots.
        for (int i = Slots.Length; i < _maxSlots; i++)
        {
            newSlots[i] = new InventorySlot();
        }

        Slots = newSlots;
        return true;
    }

    /// <summary>
    /// Gets the total number of slots that can be purchased/upgraded.
    /// </summary>
    /// <param "upgradeCost">Output: the cost of the upgrade.</param>
    /// <returns>true if upgrade is available.</returns>
    public bool CanUpgradeSlots(out int upgradeCost)
    {
        if (_maxSlots >= 20)
        {
            upgradeCost = 0;
            return false; // Already at maximum
        }

        // Cost increases with each upgrade
        // Base upgrade from 10 to 11 costs 100, each subsequent upgrade costs 50 more
        int nextSlot = _maxSlots + 1;
        upgradeCost = 100 + (nextSlot - 11) * 50;

        return _maxSlots < 20;
    }

    /// <summary>
    /// Gets the current slot count and maximum capacity.
    /// </summary>
    /// <returns>A string describing the inventory state.</returns>
    public override string ToString()
    {
        int occupied = Slots.Count(s => s.State == InventorySlotState.Occupied);
        return $"Inventory: {occupied}/{_maxSlots} slots occupied";
    }
}
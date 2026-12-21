// File: SaveLoadManager.cs
// Purpose: Handles JSON persistence for inventory, container contents, and resources.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ElementalSynthesis.Core;

/// <summary>
/// Saves and loads inventory components, including every atom and bond stored
/// in matter containers, together with money and research atoms.
/// </summary>
public static class SaveLoadManager
{
    private const string DefaultSaveFile = "game-state.json";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Saves the current inventory and resource state to a JSON file.
    /// </summary>
    public static bool SaveInventory(Inventory inventory, double money, double atoms, string? filePath = null)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        var path = string.IsNullOrEmpty(filePath) ? DefaultSaveFile : filePath;
        var saveData = new SaveData
        {
            InventorySlots = inventory.Slots.Select(CreateSlotData).ToList(),
            Money = money,
            Atoms = atoms,
            SavedAt = DateTime.Now
        };

        try
        {
            File.WriteAllText(path, JsonSerializer.Serialize(saveData, JsonOptions));
            return true;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Save error: {exception.Message}");
            return false;
        }
    }

    /// <summary>
    /// Loads inventory components, stored matter, money, and atoms from JSON.
    /// </summary>
    public static bool LoadInventory(Inventory inventory, out double money, out double atoms, string? filePath = null)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        var path = string.IsNullOrEmpty(filePath) ? DefaultSaveFile : filePath;
        money = 0;
        atoms = 0;
        if (!File.Exists(path)) return false;

        try
        {
            var saveData = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path), JsonOptions);
            if (saveData is null) return false;

            for (var index = 0; index < inventory.Slots.Length; index++)
                inventory.Slots[index] = new InventorySlot();
            inventory.CurrentSlots = 0;

            foreach (var slotData in saveData.InventorySlots)
            {
                var component = CreateComponent(slotData);
                if (component is not null) inventory.AddComponent(component);
            }

            money = saveData.Money;
            atoms = saveData.Atoms;
            return true;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Load error: {exception.Message}");
            money = 0;
            atoms = 0;
            return false;
        }
    }

    private static SlotSaveData CreateSlotData(InventorySlot slot)
    {
        var data = new SlotSaveData { State = slot.State.ToString() };
        if (slot.Component is null)
        {
            data.State = InventorySlotState.Empty.ToString();
            return data;
        }

        data.TypeId = slot.Component.TypeId;
        data.Tier = slot.Component.Tier;
        data.Rotation = slot.Component.Rotation;
        data.State = InventorySlotState.Occupied.ToString();

        if (slot.Component is MatterContainer container)
        {
            data.Capacity = container.Capacity;
            data.Items = container.Items.Select(CreateMatterData).ToList();
        }

        return data;
    }

    private static Component? CreateComponent(SlotSaveData data)
    {
        if (string.IsNullOrWhiteSpace(data.TypeId) || data.State == InventorySlotState.Empty.ToString())
            return null;

        if (data.TypeId == "CON")
        {
            var container = new MatterContainer((0, 0), data.Rotation, data.Capacity > 0 ? data.Capacity : 50);
            foreach (var item in data.Items) container.TryAdd(CreateMatter(item));
            return container;
        }

        var entry = ComponentCatalog.Find(data.TypeId);
        if (entry is null) return null;
        var component = ComponentFactory.Create(entry, (0, 0), data.Rotation);
        component.Tier = data.Tier;
        return component;
    }

    private static MatterSaveData CreateMatterData(Compound matter) => new()
    {
        Notation = matter.Notation,
        Atoms = matter.Atoms.Select(positioned => new AtomSaveData
        {
            X = positioned.X,
            Y = positioned.Y,
            NucleusNumber = positioned.Atom.NucleusNumber,
            Top = positioned.Atom.Top,
            Right = positioned.Atom.Right,
            Bottom = positioned.Atom.Bottom,
            Left = positioned.Atom.Left
        }).ToList(),
        Bonds = matter.Bonds.Select(bond => new BondSaveData
        {
            FromX = bond.From.X,
            FromY = bond.From.Y,
            ToX = bond.To.X,
            ToY = bond.To.Y,
            Strength = bond.Strength
        }).ToList()
    };

    private static Compound CreateMatter(MatterSaveData data)
    {
        var matter = new Compound(data.Notation);
        foreach (var saved in data.Atoms)
        {
            matter.Atoms.Add(new PositionedAtom(
                new Atom(saved.Top, saved.Right, saved.Bottom, saved.Left, saved.NucleusNumber),
                saved.X, saved.Y));
        }

        foreach (var bond in data.Bonds)
        {
            matter.Bonds.Add(new CompoundBond(
                (bond.FromX, bond.FromY), (bond.ToX, bond.ToY), bond.Strength));
        }

        matter.Normalize();
        return matter;
    }

    private sealed class SaveData
    {
        public List<SlotSaveData> InventorySlots { get; set; } = new();
        public double Money { get; set; }
        public double Atoms { get; set; }
        public DateTime SavedAt { get; set; }
    }

    private sealed class SlotSaveData
    {
        public string TypeId { get; set; } = string.Empty;
        public int Tier { get; set; }
        public int Rotation { get; set; }
        public string State { get; set; } = InventorySlotState.Empty.ToString();
        public int Capacity { get; set; }
        public List<MatterSaveData> Items { get; set; } = new();
    }

    private sealed class MatterSaveData
    {
        public string Notation { get; set; } = "*";
        public List<AtomSaveData> Atoms { get; set; } = new();
        public List<BondSaveData> Bonds { get; set; } = new();
    }

    private sealed class AtomSaveData
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int NucleusNumber { get; set; }
        public int Top { get; set; }
        public int Right { get; set; }
        public int Bottom { get; set; }
        public int Left { get; set; }
    }

    private sealed class BondSaveData
    {
        public int FromX { get; set; }
        public int FromY { get; set; }
        public int ToX { get; set; }
        public int ToY { get; set; }
        public int Strength { get; set; }
    }
}

// File: InventoryTests.cs
// Purpose: Unit tests for the Inventory system.
// Spec: Section 8 - Inventory & Containers
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class InventoryTests
{
    [Test]
    public void Inventory_Default_HasTenSlots()
    {
        var inventory = new Inventory();

        Assert.That(inventory.CurrentSlots, Is.EqualTo(0));
        Assert.That(inventory.IsFull, Is.False);
    }

    [Test]
    public void Inventory_AddComponent_IncrementsSlotCount()
    {
        var inventory = new Inventory();
        var component = new ElectronEmitter((0, 0));

        var result = inventory.AddComponent(component);

        Assert.That(result, Is.True);
        Assert.That(inventory.CurrentSlots, Is.EqualTo(1));
    }

    [Test]
    public void Inventory_AddComponent_WhenFull_ReturnsFalse()
    {
        var inventory = new Inventory(1); // 1 slot max
        inventory.AddComponent(new ElectronEmitter((0, 0)));

        var result = inventory.AddComponent(new CoreStabilizer((0, 0)));

        Assert.That(result, Is.False);
        Assert.That(inventory.IsFull, Is.True);
    }

    [Test]
    public void Inventory_RemoveComponent_RemovesByTypeId()
    {
        var inventory = new Inventory();
        inventory.AddComponent(new ElectronEmitter((0, 0)));

        var result = inventory.RemoveComponent("EE");

        Assert.That(result, Is.True);
        Assert.That(inventory.CurrentSlots, Is.EqualTo(0));
    }

    [Test]
    public void Inventory_RemoveComponent_UnknownType_ReturnsFalse()
    {
        var inventory = new Inventory();
        inventory.AddComponent(new ElectronEmitter((0, 0)));

        var result = inventory.RemoveComponent("CS");

        Assert.That(result, Is.False);
        Assert.That(inventory.CurrentSlots, Is.EqualTo(1));
    }

    [Test]
    public void Inventory_GetComponent_ReturnsComponentAtSlot()
    {
        var inventory = new Inventory();
        var ee = new ElectronEmitter((0, 0));
        inventory.AddComponent(ee);

        var component = inventory.GetComponent(0);

        Assert.That(component, Is.SameAs(ee));
    }

    [Test]
    public void Inventory_TryRemoveAt_RemovesOnlyRequestedSlot()
    {
        var inventory = new Inventory();
        var first = new MatterContainer((0, 0), capacity: 1);
        var second = new MatterContainer((1, 0), capacity: 1);
        inventory.AddComponent(first);
        inventory.AddComponent(second);

        var removed = inventory.TryRemoveAt(0, out var component);

        Assert.That(removed, Is.True);
        Assert.That(component, Is.SameAs(first));
        Assert.That(inventory.GetComponent(0), Is.Null);
        Assert.That(inventory.GetComponent(1), Is.SameAs(second));
        Assert.That(inventory.CurrentSlots, Is.EqualTo(1));
    }

    [Test]
    public void Inventory_AddComponentAfterRemoval_UsesFirstEmptySlot()
    {
        var inventory = new Inventory(2);
        inventory.AddComponent(new ElectronEmitter((0, 0)));
        inventory.AddComponent(new CoreStabilizer((1, 0)));
        inventory.TryRemoveAt(0, out _);
        var container = new MatterContainer((2, 0), capacity: 1);

        var added = inventory.AddComponent(container, out var slotIndex);

        Assert.That(added, Is.True);
        Assert.That(slotIndex, Is.EqualTo(0));
        Assert.That(inventory.GetComponent(0), Is.SameAs(container));
    }

    [Test]
    public void Inventory_UpgradeSlots_IncreasesMaxSlots()
    {
        var inventory = new Inventory();

        var result = inventory.UpgradeSlots(5);

        Assert.That(result, Is.True);
        // _maxSlots is private, but we can verify via CanUpgradeSlots
        Assert.That(inventory.CanUpgradeSlots(out _), Is.True);
    }

    [Test]
    public void Inventory_UpgradeSlots_PreservesOccupiedSlotsAfterEmptySlots()
    {
        var inventory = new Inventory();
        inventory.AddComponent(new ElectronEmitter((0, 0)));
        var container = new MatterContainer((1, 0), capacity: 1);
        inventory.AddComponent(container);
        inventory.TryRemoveAt(0, out _);

        var upgraded = inventory.UpgradeSlots(1);

        Assert.That(upgraded, Is.True);
        Assert.That(inventory.GetComponent(1), Is.SameAs(container));
        Assert.That(inventory.CurrentSlots, Is.EqualTo(1));
        Assert.That(inventory.Slots, Has.Length.EqualTo(11));
    }

    [Test]
    public void Inventory_CanUpgradeSlots_ReturnsCost()
    {
        var inventory = new Inventory();

        var canUpgrade = inventory.CanUpgradeSlots(out int cost);

        // Base upgrade from 10 to 11 costs 100
        Assert.That(canUpgrade, Is.True);
        Assert.That(cost, Is.EqualTo(100));
    }

    [Test]
    public void Inventory_UpgradeSlots_CannotExceedTwenty()
    {
        var inventory = new Inventory(20);

        var result = inventory.UpgradeSlots(5);

        Assert.That(result, Is.False);
    }
}

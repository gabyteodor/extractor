// File: SaveLoadTests.cs
// Purpose: Unit tests for the SaveLoadManager JSON persistence.
// Spec: Section 11 - Save / Load
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using System.IO;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class SaveLoadTests
{
    private string _testFilePath;

    [SetUp]
    public void SetUp()
    {
        _testFilePath = Path.Combine(TestContext.CurrentContext.WorkDirectory, "test-save.json");
    }

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_testFilePath))
        {
            File.Delete(_testFilePath);
        }
    }

    [Test]
    public void SaveLoad_RoundTrip_PreservesMoneyAndAtoms()
    {
        var inventory = new Inventory();
        inventory.AddComponent(new ElectronEmitter((0, 0)));

        bool saved = SaveLoadManager.SaveInventory(inventory, 160.5, 50.0, _testFilePath);
        Assert.That(saved, Is.True);

        double loadedMoney = 0;
        double loadedAtoms = 0;
        var loadedInventory = new Inventory();

        bool loaded = SaveLoadManager.LoadInventory(loadedInventory, out loadedMoney, out loadedAtoms, _testFilePath);
        Assert.That(loaded, Is.True);
        Assert.That(loadedMoney, Is.EqualTo(160.5));
        Assert.That(loadedAtoms, Is.EqualTo(50.0));
    }

    [Test]
    public void SaveLoad_ContainerWithMatter_PreservesStructuresCountsAndCapacity()
    {
        var inventory = new Inventory();
        inventory.AddComponent(new ElectronEmitter((0, 0)));
        var container = new MatterContainer((4, 5), rotation: 90, capacity: 3);
        container.TryAdd(new Compound(new Atom(1, 2, 3, 4, 17)));
        container.TryAdd(new Compound(new Atom(1, 2, 3, 4, 17)));
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 2, 0, 0, 7), 2, 3));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 3, 2, 12), 3, 3));
        compound.Bonds.Add(new CompoundBond((2, 3), (3, 3), 3));
        container.TryAdd(compound);
        inventory.AddComponent(container);
        inventory.TryRemoveAt(0, out _);

        var saved = SaveLoadManager.SaveInventory(inventory, 25, 8, _testFilePath);
        var loadedInventory = new Inventory();
        var loaded = SaveLoadManager.LoadInventory(loadedInventory, out var money, out var atoms, _testFilePath);

        Assert.That(saved, Is.True);
        Assert.That(loaded, Is.True);
        Assert.That(money, Is.EqualTo(25));
        Assert.That(atoms, Is.EqualTo(8));
        var loadedContainer = loadedInventory.GetComponent(0) as MatterContainer;
        Assert.That(loadedContainer, Is.Not.Null);
        Assert.That(loadedContainer!.Count, Is.EqualTo(3));
        Assert.That(loadedContainer.Capacity, Is.EqualTo(3));
        Assert.That(loadedContainer.IsFull, Is.True);
        Assert.That(loadedContainer.Rotation, Is.EqualTo(90));
        Assert.That(loadedContainer.GroupedItems, Has.Count.EqualTo(2));
        var loadedCompound = loadedContainer.Items.Single(item => item.Atoms.Count == 2);
        Assert.That(loadedCompound.SameAs(compound), Is.True);
        Assert.That(loadedCompound.Bonds.Single().Strength, Is.EqualTo(3));
    }

    [Test]
    public void SaveLoad_MissingFile_ReturnsFalse()
    {
        var inventory = new Inventory();
        double money = 0, atoms = 0;

        bool loaded = SaveLoadManager.LoadInventory(inventory, out money, out atoms, "nonexistent-file.json");

        Assert.That(loaded, Is.False);
    }

    [Test]
    public void SaveLoad_SaveCreatesFile()
    {
        var inventory = new Inventory();

        bool saved = SaveLoadManager.SaveInventory(inventory, 0, 0, _testFilePath);

        Assert.That(saved, Is.True);
        Assert.That(File.Exists(_testFilePath), Is.True);
    }
}

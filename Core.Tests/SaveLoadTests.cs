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

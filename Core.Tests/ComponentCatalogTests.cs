// File: ComponentCatalogTests.cs
// Purpose: Unit tests for the component catalog and toolbox unlock rules.
// Spec: Section 4 - Factory Components
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ComponentCatalogTests
{
    [Test]
    public void Catalog_All_ContainsEverySpecComponent()
    {
        string[] expected =
        {
            "EE", "CS", "AP", "AA",
            "EF", "NF", "CNF", "CLF", "CCF", "CBF", "CSF",
            "EH",
            "FZ", "CF", "ROT", "MIR", "REV", "PM",
            "CON"
        };

        Assert.That(ComponentCatalog.All.Count, Is.EqualTo(expected.Length));
        foreach (var typeId in expected)
        {
            Assert.That(ComponentCatalog.Find(typeId), Is.Not.Null, typeId);
        }
    }

    [Test]
    public void Catalog_ByCategory_Production_ReturnsProductionComponents()
    {
        var production = ComponentCatalog.ByCategory(ComponentCategory.Production);

        Assert.That(production.Select(e => e.TypeId), Is.EqualTo(new[] { "EE", "CS", "AP", "AA", "CON" }));
    }

    [Test]
    public void Catalog_Find_UnknownTypeId_ReturnsNull()
    {
        Assert.That(ComponentCatalog.Find("nope"), Is.Null);
    }

    [Test]
    public void Catalog_UnimplementedEntries_AreLocked()
    {
        var tree = new TechTree();
        string[] pending = { "CNF", "CLF", "CCF", "CBF", "CSF", "PM" };

        foreach (var typeId in pending)
        {
            var entry = ComponentCatalog.Find(typeId);
            Assert.That(entry, Is.Not.Null, typeId);
            Assert.That(ComponentCatalog.IsUnlocked(entry!, tree), Is.False, typeId);
            Assert.That(ComponentCatalog.GetLockReason(entry!, tree), Is.EqualTo("Tech pending"), typeId);
        }
    }

    [Test]
    public void Catalog_ImplementedEntries_AreAvailableAtStart()
    {
        var tree = new TechTree();
        string[] pending = { "CNF", "CLF", "CCF", "CBF", "CSF", "PM" };

        foreach (var entry in ComponentCatalog.All)
        {
            if (pending.Contains(entry.TypeId)) continue;
            Assert.That(ComponentCatalog.IsUnlocked(entry, tree), Is.True, entry.TypeId);
            Assert.That(ComponentCatalog.GetLockReason(entry, tree), Is.Null, entry.TypeId);
        }
    }

    [Test]
    public void IsUnlocked_StarterEntry_TrueWithoutTech()
    {
        var tree = new TechTree();
        var entry = new ComponentCatalogEntry("XX", "Starter", ComponentCategory.Production, "?", null, availableAtStart: true);

        Assert.That(ComponentCatalog.IsUnlocked(entry, tree), Is.True);
        Assert.That(ComponentCatalog.GetLockReason(entry, tree), Is.Null);
    }

    [Test]
    public void IsUnlocked_TechGatedEntry_FalseUntilPurchased()
    {
        var tree = new TechTree();
        var entry = new ComponentCatalogEntry("XX", "Gated", ComponentCategory.Production, "?", "ee_unlock");

        Assert.That(ComponentCatalog.IsUnlocked(entry, tree), Is.False);
        Assert.That(ComponentCatalog.GetLockReason(entry, tree), Is.EqualTo("Electron Emitter Unlock"));
    }

    [Test]
    public void IsUnlocked_TechGatedEntry_TrueAfterPurchase()
    {
        var tree = new TechTree { Money = 1000 };
        tree.PurchaseNode("ee_unlock");
        var entry = new ComponentCatalogEntry("XX", "Gated", ComponentCategory.Production, "?", "ee_unlock");

        Assert.That(ComponentCatalog.IsUnlocked(entry, tree), Is.True);
        Assert.That(ComponentCatalog.GetLockReason(entry, tree), Is.Null);
    }

    [Test]
    public void IsUnlocked_NoTechNotStarter_False()
    {
        var tree = new TechTree { Money = 10000 };
        var entry = new ComponentCatalogEntry("XX", "Pending", ComponentCategory.Filters, "?");

        Assert.That(ComponentCatalog.IsUnlocked(entry, tree), Is.False);
        Assert.That(ComponentCatalog.GetLockReason(entry, tree), Is.EqualTo("Tech pending"));
    }
}

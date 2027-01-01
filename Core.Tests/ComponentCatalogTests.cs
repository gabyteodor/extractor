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
            "EE", "CS", "AP", "AA", "AC",
            "EF", "NF", "CNF", "CLF", "CCF", "CBF", "CSF", "IF",
            "EH", "LE", "CE", "CH",
            "FZ", "CF", "ROT", "MIR", "REV", "PM", "SPL", "CSP",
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

        Assert.That(production.Select(e => e.TypeId), Is.EqualTo(new[] { "EE", "CS", "AP", "AA", "AC", "CON" }));
    }

    [Test]
    public void Catalog_ByCategory_Enhancer_ReturnsEnhancerComponents()
    {
        var enhancers = ComponentCatalog.ByCategory(ComponentCategory.Enhancer);

        Assert.That(enhancers.Select(e => e.TypeId), Is.EqualTo(new[] { "EH", "LE", "CE", "CH" }));
    }

    [Test]
    public void Catalog_Find_UnknownTypeId_ReturnsNull()
    {
        Assert.That(ComponentCatalog.Find("nope"), Is.Null);
    }

    [TestCase("ROT")]
    [TestCase("MIR")]
    [TestCase("REV")]
    public void ComponentFactory_TransformationComponent_MatchesCatalogConnectorLimit(string typeId)
    {
        var entry = ComponentCatalog.Find(typeId)!;

        var component = ComponentFactory.Create(entry, (0, 0));

        Assert.That(entry.MaxConnectors, Is.EqualTo(2));
        Assert.That(component.MaxConnectors, Is.EqualTo(entry.MaxConnectors));
    }

    [Test]
    public void Catalog_EntriesWithExistingUnlockNodes_RequirePurchase()
    {
        string[] gatedTypes = { "EE", "CS", "AP", "AA", "EH", "FZ", "CF" };
        var tree = new TechTree();

        foreach (var typeId in gatedTypes)
        {
            var entry = ComponentCatalog.Find(typeId)!;
            Assert.That(entry.AvailableAtStart, Is.False, typeId);
            Assert.That(ComponentCatalog.IsUnlocked(entry, tree), Is.False, typeId);
            Assert.That(ComponentCatalog.GetLockReason(entry, tree), Is.Not.Null, typeId);
        }
    }

    [Test]
    public void Catalog_EntriesWithoutUnlockNodes_AreAvailableAtStart()
    {
        var tree = new TechTree();

        foreach (var entry in ComponentCatalog.All.Where(entry => entry.UnlockTechId is null))
        {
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

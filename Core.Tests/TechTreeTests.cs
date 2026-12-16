// File: TechTreeTests.cs
// Purpose: Unit tests for the TechTree DAG system.
// Spec: Section 6 - Tech Tree
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class TechTreeTests
{
    [Test]
    public void TechTree_Default_HasNodes()
    {
        var tree = new TechTree();

        var eeNode = tree.GetNode("ee_unlock");
        Assert.That(eeNode, Is.Not.Null);
        Assert.That(eeNode.Name, Is.EqualTo("Electron Emitter Unlock"));
    }

    [Test]
    public void TechTree_PurchaseNode_SufficientResources_Succeeds()
    {
        var tree = new TechTree
        {
            Atoms = 100,
            Money = 1000
        };

        var result = tree.PurchaseNode("ee_unlock");

        Assert.That(result, Is.True);
        var node = tree.GetNode("ee_unlock");
        Assert.That(node.IsPurchased, Is.True);
        Assert.That(node.IsUnlocked, Is.True);
    }

    [Test]
    public void TechTree_PurchaseNode_InsufficientMoney_Fails()
    {
        var tree = new TechTree
        {
            Atoms = 100,
            Money = 10 // ee_unlock costs 50 money
        };

        var result = tree.PurchaseNode("ee_unlock");

        Assert.That(result, Is.False);
        var node = tree.GetNode("ee_unlock");
        Assert.That(node.IsPurchased, Is.False);
    }

    [Test]
    public void TechTree_PurchaseNode_InsufficientAtoms_Fails()
    {
        var tree = new TechTree
        {
            Atoms = 0,
            Money = 1000
        };
        // inventory11 costs 5 atoms
        var result = tree.PurchaseNode("inventory11");

        Assert.That(result, Is.False);
    }

    [Test]
    public void TechTree_PurchaseNode_UnmetPrerequisite_Fails()
    {
        var tree = new TechTree
        {
            Atoms = 1000,
            Money = 1000
        };
        // ap_unlock requires ee_unlock and cs_unlock
        var result = tree.PurchaseNode("ap_unlock");

        Assert.That(result, Is.False);
    }

    [Test]
    public void TechTree_PurchaseNode_DeductsResources()
    {
        var tree = new TechTree
        {
            Atoms = 100,
            Money = 1000
        };

        tree.PurchaseNode("ee_unlock"); // costs 0 atoms, 50 money

        Assert.That(tree.Money, Is.EqualTo(950));
        Assert.That(tree.Atoms, Is.EqualTo(100));
    }

    [Test]
    public void TechTree_PurchaseNode_UnlocksDependents()
    {
        var tree = new TechTree
        {
            Atoms = 1000,
            Money = 1000
        };

        // Purchase ee_unlock first
        tree.PurchaseNode("ee_unlock");

        // ee_capacity should now be unlocked (prerequisite met)
        var eeCapacity = tree.GetNode("ee_capacity");
        Assert.That(eeCapacity.IsUnlocked, Is.True);
        Assert.That(eeCapacity.IsPurchased, Is.False); // Unlocked but not purchased
    }

    [Test]
    public void TechTree_GetUnlockedNodes_ReturnsUnlockedOnly()
    {
        var tree = new TechTree
        {
            Atoms = 1000,
            Money = 1000
        };

        tree.PurchaseNode("ee_unlock");

        var unlocked = tree.GetUnlockedNodes();
        Assert.That(unlocked.Count, Is.GreaterThanOrEqualTo(1));
        Assert.That(unlocked.Any(n => n.Id == "ee_unlock"), Is.True);
    }

    [Test]
    public void TechTree_GetNode_UnknownId_ReturnsNull()
    {
        var tree = new TechTree();
        var node = tree.GetNode("unknown_id");

        Assert.That(node, Is.Null);
    }
}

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
    public void TechTree_ComponentUnlockRoots_StartVisibleForPurchase()
    {
        var tree = new TechTree();

        Assert.That(tree.GetNode("ee_unlock")!.IsUnlocked, Is.True);
        Assert.That(tree.GetNode("cs_unlock")!.IsUnlocked, Is.True);
        Assert.That(tree.GetUnlockedNodes().Select(node => node.Id),
            Is.SupersetOf(new[] { "ee_unlock", "cs_unlock" }));
    }

    [Test]
    public void TryGrantFreeLevel_RepeatableNode_IncrementsWithoutCost()
    {
        var tree = new TechTree { Money = 0, Atoms = 0 };

        var granted = tree.TryGrantFreeLevel("ef_time_reduction", out var node);

        Assert.Multiple(() =>
        {
            Assert.That(granted, Is.True);
            Assert.That(node, Is.SameAs(tree.GetNode("ef_time_reduction")));
            Assert.That(node!.CurrentLevel, Is.EqualTo(1));
            Assert.That(node.IsPurchased, Is.True);
            Assert.That(node.IsUnlocked, Is.True);
            Assert.That(tree.Money, Is.Zero);
            Assert.That(tree.Atoms, Is.Zero);
        });
    }

    [Test]
    public void TryGrantFreeLevel_MaxedNode_ReturnsFalseAndStaysCapped()
    {
        var tree = new TechTree();
        var node = tree.GetNode("nucleus_enhancer")!;
        node.CurrentLevel = node.MaxLevel;

        var granted = tree.TryGrantFreeLevel("nucleus_enhancer", out var upgraded);

        Assert.That(granted, Is.False);
        Assert.That(upgraded, Is.Null);
        Assert.That(node.CurrentLevel, Is.EqualTo(node.MaxLevel));
    }

    [Test]
    public void TryGrantFreeLevel_NonRepeatableOrUnknown_ReturnsFalse()
    {
        var tree = new TechTree();

        Assert.That(tree.TryGrantFreeLevel("ee_unlock", out _), Is.False);
        Assert.That(tree.TryGrantFreeLevel("missing", out _), Is.False);
        Assert.That(tree.TryGrantFreeLevel("container_capacity", out var node), Is.True);
        Assert.That(node!.CurrentLevel, Is.EqualTo(1));
    }

    [Test]
    public void TechTree_RefreshUnlockedNodes_UnlocksSatisfiedDependencies()
    {
        var tree = new TechTree();
        var schematix = tree.GetNode(TechTree.SchematixId)!;
        tree.GetNode("ee_unlock")!.IsPurchased = true;
        tree.GetNode("cs_unlock")!.IsPurchased = true;

        Assert.That(schematix.IsUnlocked, Is.False);

        tree.RefreshUnlockedNodes();

        Assert.That(schematix.IsUnlocked, Is.True);
        Assert.That(tree.GetNode("ap_unlock")!.IsUnlocked, Is.True);
        Assert.That(tree.GetNode("aa_unlock")!.IsUnlocked, Is.False);
    }

    [Test]
    public void TechTree_EfficientHandling_IsVisibleFreeAndPurchasableWithoutResources()
    {
        var tree = new TechTree();
        var node = tree.GetNode(TechTree.EfficientHandlingId);

        Assert.That(node, Is.Not.Null);
        Assert.That(node!.Name, Is.EqualTo("Efficient Handling"));
        Assert.That(node.CostMoney, Is.EqualTo(0));
        Assert.That(node.CostAtoms, Is.EqualTo(0));
        Assert.That(node.Prerequisites, Is.Empty);
        Assert.That(node.IsUnlocked, Is.True);
        Assert.That(node.IsPurchased, Is.False);

        var purchased = tree.PurchaseNode(TechTree.EfficientHandlingId);

        Assert.That(purchased, Is.True);
        Assert.That(node.IsPurchased, Is.True);
        Assert.That(tree.Money, Is.EqualTo(0));
        Assert.That(tree.Atoms, Is.EqualTo(0));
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
    public void TechTree_NucleusEnhancer_IsRepeatableAndStartsUnlocked()
    {
        var tree = new TechTree();
        var node = tree.GetNode("nucleus_enhancer");

        Assert.That(node, Is.Not.Null);
        Assert.That(node!.IsRepeatable, Is.True);
        Assert.That(node.IsUnlocked, Is.True);
        Assert.That(node.IsPurchased, Is.False);
        Assert.That(node.CurrentLevel, Is.EqualTo(0));
        Assert.That(node.CostMoney, Is.EqualTo(50));
    }

    [Test]
    public void TechTree_NucleusEnhancer_FirstUpgrade_CostsOneHundred()
    {
        var tree = new TechTree { Money = 100 };

        var result = tree.PurchaseNode("nucleus_enhancer");

        Assert.That(result, Is.True);
        var node = tree.GetNode("nucleus_enhancer");
        Assert.That(node!.IsPurchased, Is.True);
        Assert.That(node.CurrentLevel, Is.EqualTo(1));
        Assert.That(tree.Money, Is.EqualTo(0));
    }

    [Test]
    public void TechTree_NucleusEnhancer_SecondUpgrade_CostsFourHundred()
    {
        var tree = new TechTree { Money = 500 };

        tree.PurchaseNode("nucleus_enhancer"); // level 1 → 2, cost 100
        var result = tree.PurchaseNode("nucleus_enhancer"); // level 2 → 3, cost 400

        Assert.That(result, Is.True);
        var node = tree.GetNode("nucleus_enhancer");
        Assert.That(node!.CurrentLevel, Is.EqualTo(2));
        Assert.That(tree.Money, Is.EqualTo(0)); // 500 - 100 - 400 = 0
    }

    [Test]
    public void TechTree_NucleusEnhancer_InsufficientMoney_Fails()
    {
        var tree = new TechTree { Money = 10 };

        var result = tree.PurchaseNode("nucleus_enhancer");

        Assert.That(result, Is.False);
        Assert.That(tree.GetNode("nucleus_enhancer")!.IsPurchased, Is.False);
    }

    [Test]
    public void TechTree_GetNextPurchaseCost_MatchesChargedCost()
    {
        var tree = new TechTree { Money = 1000 };
        var node = tree.GetNode("ef_time_reduction")!;

        Assert.That(TechTree.GetNextPurchaseCost(node), Is.EqualTo((0d, 50d)));

        tree.PurchaseNode(node.Id);
        Assert.That(TechTree.GetNextPurchaseCost(node), Is.EqualTo((0d, 100d)));

        tree.PurchaseNode(node.Id);
        Assert.That(TechTree.GetNextPurchaseCost(node), Is.EqualTo((0d, 150d)));
        Assert.That(tree.Money, Is.EqualTo(1000 - 50 - 100));
    }

    [Test]
    public void TechTree_RepeatableTimeReduction_StopsAtMaximumLevel()
    {
        var tree = new TechTree { Money = double.MaxValue };
        var node = tree.GetNode("ef_time_reduction")!;

        node.IsPurchased = true;
        node.CurrentLevel = node.MaxLevel;

        Assert.That(tree.PurchaseNode(node.Id), Is.False);
        Assert.That(node.CurrentLevel, Is.EqualTo(node.MaxLevel));
    }

    [Test]
    public void TechTree_FilterTimeReduction_MaxLevelIs300()
    {
        var tree = new TechTree();

        Assert.That(tree.GetNode("ef_time_reduction")!.MaxLevel, Is.EqualTo(300));
        Assert.That(tree.GetNode("nf_time_reduction")!.MaxLevel, Is.EqualTo(300));
        Assert.That(tree.GetNode("cf_time_reduction")!.MaxLevel, Is.EqualTo(300));
        // The Atom Accelerator has its own, unchanged reduction.
        Assert.That(tree.GetNode("aa_time_reduction")!.MaxLevel, Is.EqualTo(99));
    }

    [Test]
    public void TechTree_GetNode_UnknownId_ReturnsNull()
    {
        var tree = new TechTree();
        var node = tree.GetNode("unknown_id");

        Assert.That(node, Is.Null);
    }

    [Test]
    public void TechTree_MaxOutAllNodes_PurchasesAndMaxesEveryNode()
    {
        var tree = new TechTree();

        var changed = tree.MaxOutAllNodes();

        Assert.Multiple(() =>
        {
            Assert.That(changed, Is.GreaterThan(0));
            Assert.That(tree.GetAllNodes(), Is.All.Matches<TechNode>(node => node.IsPurchased && node.IsUnlocked));
            Assert.That(tree.GetNode("ef_time_reduction")!.CurrentLevel, Is.EqualTo(FilterTimeReduction.MaximumLevel));
            Assert.That(tree.GetNode("aa_time_reduction")!.CurrentLevel, Is.EqualTo(99));
            Assert.That(tree.GetNode("nucleus_enhancer")!.CurrentLevel, Is.EqualTo(98));
        });
    }

    [Test]
    public void TechTree_MaxOutAllNodes_SecondCall_ChangesNothing()
    {
        var tree = new TechTree();
        tree.MaxOutAllNodes();

        var changed = tree.MaxOutAllNodes();

        Assert.That(changed, Is.Zero);
    }
}

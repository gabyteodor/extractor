// File: AtlasTests.cs
// Purpose: Unit tests for the exploration atlas: reveal rules, rarity, costs, prizes and saving.
// Spec: Section 6.2 - Exploration
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class AtlasTests
{
    [Test]
    public void Atlas_Constructor_OriginIsExploredAndRevealed()
    {
        var atlas = new Atlas(seed: 1);

        Assert.That(atlas.IsExplored(0, 0), Is.True);
        Assert.That(atlas.IsRevealed(0, 0), Is.True);
        Assert.That(atlas.GetNode(0, 0)!.Prize, Is.Null);
    }

    [Test]
    public void Atlas_Constructor_RevealsManhattanDiamondOfRadiusFour()
    {
        var atlas = new Atlas(seed: 1);

        Assert.Multiple(() =>
        {
            Assert.That(atlas.IsRevealed(4, 0), Is.True);
            Assert.That(atlas.IsRevealed(-4, 0), Is.True);
            Assert.That(atlas.IsRevealed(0, 4), Is.True);
            Assert.That(atlas.IsRevealed(2, 2), Is.True);
            Assert.That(atlas.IsRevealed(3, -1), Is.True);

            Assert.That(atlas.IsRevealed(5, 0), Is.False);
            Assert.That(atlas.IsRevealed(0, 5), Is.False);
            Assert.That(atlas.IsRevealed(3, 2), Is.False);
            Assert.That(atlas.IsRevealed(-2, -3), Is.False);
        });
    }

    [Test]
    public void Atlas_Constructor_RevealsFortyOneNodes()
    {
        var atlas = new Atlas(seed: 1);

        // 1 + 2 * r * (r + 1) nodes in a Manhattan diamond of radius 4.
        Assert.That(atlas.RevealedCount, Is.EqualTo(41));
        Assert.That(atlas.Nodes, Has.Count.EqualTo(41));
        Assert.That(atlas.ExploredCount, Is.EqualTo(1));
    }

    [Test]
    public void Atlas_Constructor_RollsPrizesForRevealedNodes()
    {
        var atlas = new Atlas(seed: 1);

        Assert.That(atlas.GetNode(1, 0)!.Prize, Is.Not.Null);
        Assert.That(atlas.GetNode(-3, 1)!.Prize, Is.Not.Null);
    }

    [TestCase(100, 100, AtlasRarity.Mythic)]
    [TestCase(-100, 200, AtlasRarity.Mythic)]
    [TestCase(50, 50, AtlasRarity.Legendary)]
    [TestCase(-50, 100, AtlasRarity.Legendary)]
    [TestCase(10, 10, AtlasRarity.Epic)]
    [TestCase(10, -20, AtlasRarity.Epic)]
    [TestCase(5, 0, AtlasRarity.Rare)]
    [TestCase(-5, 15, AtlasRarity.Rare)]
    public void HasFixedRarity_DivisibleCoordinates_ReturnsExpectedRarity(
        int x, int y, AtlasRarity expected)
    {
        var hasFixed = Atlas.HasFixedRarity(x, y, out var rarity);

        Assert.That(hasFixed, Is.True);
        Assert.That(rarity, Is.EqualTo(expected));
    }

    [TestCase(1, 2)]
    [TestCase(4, 10)]
    [TestCase(5, 6)]
    [TestCase(-9, -9)]
    public void HasFixedRarity_OtherCoordinates_ReturnsFalse(int x, int y)
    {
        var hasFixed = Atlas.HasFixedRarity(x, y, out _);

        Assert.That(hasFixed, Is.False);
    }

    [TestCase(0, AtlasRarity.Mythic)]
    [TestCase(1, AtlasRarity.Legendary)]
    [TestCase(4, AtlasRarity.Legendary)]
    [TestCase(5, AtlasRarity.Epic)]
    [TestCase(19, AtlasRarity.Epic)]
    [TestCase(20, AtlasRarity.Rare)]
    [TestCase(49, AtlasRarity.Rare)]
    [TestCase(50, AtlasRarity.Normal)]
    [TestCase(99, AtlasRarity.Normal)]
    public void RollRarity_PerHundredChances_ReturnsExpectedRarity(int roll, AtlasRarity expected)
    {
        Assert.That(Atlas.RollRarity(roll), Is.EqualTo(expected));
    }

    [TestCase(-1)]
    [TestCase(100)]
    public void RollRarity_OutOfRange_Throws(int roll)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Atlas.RollRarity(roll));
    }

    [Test]
    public void GetExploreCost_ScalesWithManhattanDistance()
    {
        var atlas = new Atlas(seed: 1);

        Assert.Multiple(() =>
        {
            Assert.That(atlas.GetDistance(0, 0), Is.EqualTo(0));
            Assert.That(atlas.GetExploreCost(0, 0), Is.EqualTo(0));
            Assert.That(atlas.GetExploreCost(1, 0), Is.EqualTo(100));
            Assert.That(atlas.GetExploreCost(2, 2), Is.EqualTo(400));
            Assert.That(atlas.GetExploreCost(-3, 4), Is.EqualTo(700));
        });
    }

    [Test]
    public void GetMoneyRange_RarerNodesPayMore()
    {
        var rarities = Enum.GetValues<AtlasRarity>();

        for (var index = 1; index < rarities.Length; index++)
        {
            var previous = Atlas.GetMoneyRange(rarities[index - 1]);
            var current = Atlas.GetMoneyRange(rarities[index]);
            Assert.That(current.Min, Is.GreaterThan(previous.Max),
                $"{rarities[index]} should pay more than {rarities[index - 1]}");
        }
    }

    [Test]
    public void CanExplore_OrthogonalNeighborOfOrigin_ReturnsTrue()
    {
        var atlas = new Atlas(seed: 1);

        Assert.Multiple(() =>
        {
            Assert.That(atlas.CanExplore(1, 0, out _), Is.True);
            Assert.That(atlas.CanExplore(-1, 0, out _), Is.True);
            Assert.That(atlas.CanExplore(0, 1, out _), Is.True);
            Assert.That(atlas.CanExplore(0, -1, out _), Is.True);
        });
    }

    [Test]
    public void CanExplore_RevealedButNotAdjacent_ReturnsFalse()
    {
        var atlas = new Atlas(seed: 1);

        var canExplore = atlas.CanExplore(2, 0, out var error);

        Assert.That(canExplore, Is.False);
        Assert.That(error, Does.Contain("adjacent"));
    }

    [Test]
    public void CanExplore_DiagonalNeighbor_ReturnsFalse()
    {
        var atlas = new Atlas(seed: 1);

        Assert.That(atlas.CanExplore(1, 1, out _), Is.False);
    }

    [Test]
    public void CanExplore_UnrevealedNode_ReturnsFalse()
    {
        var atlas = new Atlas(seed: 1);

        var canExplore = atlas.CanExplore(20, 0, out var error);

        Assert.That(canExplore, Is.False);
        Assert.That(error, Does.Contain("not been revealed"));
    }

    [Test]
    public void CanExplore_ExploredNode_ReturnsFalse()
    {
        var atlas = new Atlas(seed: 1);

        var canExplore = atlas.CanExplore(0, 0, out var error);

        Assert.That(canExplore, Is.False);
        Assert.That(error, Does.Contain("already been explored"));
    }

    [Test]
    public void Explore_MarksNodeExploredAndRevealsItsRadius()
    {
        var atlas = new Atlas(seed: 1);

        atlas.Explore(1, 0);

        Assert.Multiple(() =>
        {
            Assert.That(atlas.IsExplored(1, 0), Is.True);
            // Manhattan distance 4 from (1, 0).
            Assert.That(atlas.IsRevealed(5, 0), Is.True);
            Assert.That(atlas.IsRevealed(1, 4), Is.True);
            Assert.That(atlas.IsRevealed(-2, 1), Is.True);
            // Manhattan distance 5 from (1, 0) and 6 from the origin.
            Assert.That(atlas.IsRevealed(6, 0), Is.False);
        });
    }

    [Test]
    public void Explore_ReturnsTheNodesPrize()
    {
        var atlas = new Atlas(seed: 1);

        var node = atlas.Explore(1, 0);

        Assert.That(node.Prize, Is.Not.Null);
        Assert.That(node.IsExplored, Is.True);
    }

    [Test]
    public void Explore_UnrevealedNode_Throws()
    {
        var atlas = new Atlas(seed: 1);

        Assert.Throws<InvalidOperationException>(() => atlas.Explore(20, 0));
    }

    [Test]
    public void Atlas_SameSeed_GeneratesSameRaritiesAndPrizes()
    {
        var first = new Atlas(seed: 123);
        var second = new Atlas(seed: 123);

        foreach (var node in first.Nodes)
        {
            var other = second.GetNode(node.X, node.Y)!;
            Assert.That(other.Rarity, Is.EqualTo(node.Rarity), $"rarity at ({node.X}, {node.Y})");
            if (node.Prize is null)
            {
                Assert.That(other.Prize, Is.Null);
                continue;
            }

            Assert.That(other.Prize!.Type, Is.EqualTo(node.Prize.Type), $"prize type at ({node.X}, {node.Y})");
            Assert.That(other.Prize.Money, Is.EqualTo(node.Prize.Money), $"prize money at ({node.X}, {node.Y})");
        }
    }

    [Test]
    public void Atlas_DifferentSeeds_GenerateDifferentPrizes()
    {
        var first = new Atlas(seed: 1);
        var second = new Atlas(seed: 2);

        var differences = first.Nodes.Count(node =>
        {
            var other = second.GetNode(node.X, node.Y)!;
            return node.Rarity != other.Rarity || node.Prize?.Money != other.Prize?.Money;
        });

        Assert.That(differences, Is.GreaterThan(0));
    }

    [Test]
    public void CaptureData_Restore_RoundTripsExploredAndRevealedNodes()
    {
        var atlas = new Atlas(seed: 7);
        atlas.Explore(1, 0);
        atlas.Explore(1, 1);

        var restored = new Atlas(seed: 999);
        restored.Restore(atlas.CaptureData());

        Assert.Multiple(() =>
        {
            Assert.That(restored.IsExplored(1, 0), Is.True);
            Assert.That(restored.IsExplored(1, 1), Is.True);
            Assert.That(restored.ExploredCount, Is.EqualTo(atlas.ExploredCount));
            Assert.That(restored.RevealedCount, Is.EqualTo(atlas.RevealedCount));
        });

        var original = atlas.GetNode(1, 0)!;
        var copy = restored.GetNode(1, 0)!;
        Assert.That(copy.Rarity, Is.EqualTo(original.Rarity));
        Assert.That(copy.Prize!.Type, Is.EqualTo(original.Prize!.Type));
        Assert.That(copy.Prize.Money, Is.EqualTo(original.Prize.Money));
    }

    [Test]
    public void Restore_NullData_StartsFreshAtlas()
    {
        var atlas = new Atlas(seed: 1);
        atlas.Explore(1, 0);

        atlas.Restore(null);

        Assert.Multiple(() =>
        {
            Assert.That(atlas.IsExplored(0, 0), Is.True);
            Assert.That(atlas.IsExplored(1, 0), Is.False);
            Assert.That(atlas.RevealedCount, Is.EqualTo(41));
        });
    }

    [Test]
    public void Restore_EmptyData_StartsFreshAtlas()
    {
        var atlas = new Atlas(seed: 1);

        atlas.Restore(new GameSaveData.AtlasData());

        Assert.That(atlas.RevealedCount, Is.EqualTo(41));
    }

    [Test]
    public void Restore_ExploredNodeWithoutReveals_RepairsItsRadius()
    {
        var data = new GameSaveData.AtlasData
        {
            Nodes =
            {
                new GameSaveData.AtlasNodeData { X = 0, Y = 0, IsRevealed = true, IsExplored = true },
                new GameSaveData.AtlasNodeData
                {
                    X = 10, Y = 0, Rarity = (int)AtlasRarity.Epic, IsRevealed = true, IsExplored = true
                }
            }
        };

        var atlas = new Atlas(seed: 1);
        atlas.Restore(data);

        Assert.Multiple(() =>
        {
            Assert.That(atlas.IsExplored(10, 0), Is.True);
            Assert.That(atlas.IsRevealed(14, 0), Is.True);
            Assert.That(atlas.IsRevealed(10, 4), Is.True);
            Assert.That(atlas.IsRevealed(15, 0), Is.False);
        });
    }

    [Test]
    public void Restore_InvalidEntries_AreSkippedAndOriginIsForcedExplored()
    {
        var data = new GameSaveData.AtlasData
        {
            Nodes =
            {
                new GameSaveData.AtlasNodeData { X = 30, Y = 30, Rarity = 999 },
                new GameSaveData.AtlasNodeData { X = 0, Y = 0, Rarity = (int)AtlasRarity.Mythic, PrizeType = (int)AtlasPrizeType.Money, PrizeMoney = 5000 },
                new GameSaveData.AtlasNodeData { X = 0, Y = 0, Rarity = (int)AtlasRarity.Normal, IsExplored = true, IsRevealed = true }
            }
        };

        var atlas = new Atlas(seed: 1);
        atlas.Restore(data);

        Assert.Multiple(() =>
        {
            Assert.That(atlas.GetNode(30, 30), Is.Null);
            Assert.That(atlas.IsExplored(0, 0), Is.True);
            Assert.That(atlas.GetNode(0, 0)!.Prize, Is.Null);
        });
    }
}

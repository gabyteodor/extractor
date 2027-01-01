// File: QuestTests.cs
// Purpose: Unit tests for quest generation, matching, rewards, inventory and persistence.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class QuestTests
{
    [Test]
    public void QuestFactory_AtomQuest_NumberInRangeAndMatchesExactNucleus()
    {
        for (var seed = 0; seed < 25; seed++)
        {
            var quest = QuestFactory.CreateForRarity(AtlasRarity.Rare, new Random(seed));

            Assert.That(quest.Type, Is.EqualTo(QuestType.AtomExactNucleus));
            Assert.That(quest.Number, Is.InRange(5, 95));
            Assert.That(quest.IsEpic, Is.False);
            Assert.That(quest.MatchesAtom(new Atom(0, 0, 0, 0, quest.Number)), Is.True);
            Assert.That(quest.MatchesAtom(new Atom(4, 4, 4, 4, quest.Number == 95 ? 94 : quest.Number + 1)), Is.False);
        }
    }

    [Test]
    public void Quest_AtomQuestReward_UsesProducedAtomValue()
    {
        var quest = new Quest(Guid.NewGuid(), QuestType.AtomExactNucleus, 37, null, Quest.RewardBaseMoney);
        var atom = new Atom(1, 2, 3, 4, 37);

        Assert.That(quest.CalculateReward(atom),
            Is.EqualTo(Quest.RewardBaseMoney + 10 * AtomMoneyCalculator.CalculateMoney(atom)));
    }

    [Test]
    public void QuestFactory_CompoundQuests_CoverAllTypesAndRanges()
    {
        var seen = new HashSet<QuestType>();
        for (var seed = 0; seed < 100; seed++)
        {
            var quest = QuestFactory.CreateForRarity(AtlasRarity.Epic, new Random(seed));
            seen.Add(quest.Type);
            Assert.That(quest.IsEpic, Is.True);

            switch (quest.Type)
            {
                case QuestType.CompoundExact:
                    Assert.That(quest.Number, Is.InRange(3, 32));
                    Assert.That(quest.TargetCompound, Is.Not.Null);
                    Assert.That(quest.TargetCompound!.Atoms.Count, Is.EqualTo(quest.Number));
                    Assert.That(CompoundFormalNotation.TryParse(quest.TargetNotation).Success, Is.True);
                    break;
                case QuestType.CompoundAtomCountAtLeast:
                    Assert.That(quest.Number, Is.InRange(3, 32));
                    Assert.That(quest.TargetCompound, Is.Not.Null);
                    Assert.That(quest.TargetCompound!.Atoms.Count, Is.EqualTo(quest.Number));
                    break;
                case QuestType.CompoundAllAtomsNucleusAbove:
                    Assert.That(quest.Number, Is.InRange(5, 95));
                    Assert.That(quest.TargetCompound, Is.Not.Null);
                    Assert.That(quest.TargetCompound!.Atoms, Has.Count.EqualTo(1));
                    Assert.That(quest.TargetCompound.Atoms[0].Atom.NucleusNumber, Is.GreaterThan(quest.Number));
                    break;
                default:
                    Assert.Fail($"Unexpected quest type {quest.Type}");
                    break;
            }
        }

        Assert.That(seen, Is.EquivalentTo(new[]
        {
            QuestType.CompoundExact,
            QuestType.CompoundAtomCountAtLeast,
            QuestType.CompoundAllAtomsNucleusAbove
        }));
    }

    [Test]
    public void Quest_ExactCompound_MatchesSameStructureOnly()
    {
        var target = RandomCompoundFactory.Create(5, new Random(7));
        var quest = new Quest(
            Guid.NewGuid(),
            QuestType.CompoundExact,
            5,
            QuestFactory.EncodeTarget(target),
            10_000 + 10 * AtomMoneyCalculator.CalculateMoney(target));
        var copy = RandomCompoundFactory.Create(5, new Random(7));
        var different = RandomCompoundFactory.Create(5, new Random(8));

        Assert.Multiple(() =>
        {
            Assert.That(quest.MatchesCompound(copy), Is.True);
            Assert.That(quest.MatchesCompound(different), Is.False);
            Assert.That(quest.RewardMoney,
                Is.EqualTo(10_000 + 10 * AtomMoneyCalculator.CalculateMoney(target)));
        });
    }

    [Test]
    public void Quest_CountAtLeastCompound_MatchesCountAndRewardsGeneratedTarget()
    {
        var target = RandomCompoundFactory.Create(4, new Random(11));
        var reward = 10_000 + 10 * AtomMoneyCalculator.CalculateMoney(target);
        var quest = new Quest(
            Guid.NewGuid(),
            QuestType.CompoundAtomCountAtLeast,
            4,
            QuestFactory.EncodeTarget(target),
            reward);

        Assert.Multiple(() =>
        {
            Assert.That(quest.MatchesCompound(RandomCompoundFactory.Create(3, new Random(1))), Is.False);
            Assert.That(quest.MatchesCompound(RandomCompoundFactory.Create(4, new Random(2))), Is.True);
            Assert.That(quest.MatchesCompound(RandomCompoundFactory.Create(6, new Random(3))), Is.True);
            Assert.That(quest.RewardMoney, Is.EqualTo(reward));
        });
    }

    [Test]
    public void Quest_AllAtomsAboveThreshold_RequiresCompoundWithAllNucleiAbove()
    {
        var targetAtom = new Atom(1, 0, 0, 0, 72);
        var reward = 10_000 + 10 * AtomMoneyCalculator.CalculateMoney(targetAtom);
        var quest = new Quest(
            Guid.NewGuid(),
            QuestType.CompoundAllAtomsNucleusAbove,
            50,
            QuestFactory.EncodeTarget(new Compound(targetAtom)),
            reward);
        var qualifies = TwoAtomCompound(60, 99);
        var oneLow = TwoAtomCompound(50, 70);
        var singleAtom = new Compound(new Atom(1, 0, 0, 0, 80));

        Assert.Multiple(() =>
        {
            Assert.That(quest.MatchesCompound(qualifies), Is.True);
            Assert.That(quest.MatchesCompound(oneLow), Is.False);
            Assert.That(quest.MatchesCompound(singleAtom), Is.False);
            Assert.That(quest.RewardMoney, Is.EqualTo(reward));
        });
    }

    [Test]
    public void QuestFactory_EncodeDecodeDetail_RoundTripsAllQuestTypes()
    {
        var quests = new List<Quest>
        {
            QuestFactory.CreateAtomQuest(new Random(1)),
            QuestFactory.CreateCompoundQuest(new Random(2)),
            QuestFactory.CreateCompoundQuest(new Random(3)),
            QuestFactory.CreateCompoundQuest(new Random(4))
        };

        foreach (var quest in quests)
        {
            var detail = QuestFactory.EncodeDetail(quest);
            var decoded = QuestFactory.TryDecodeDetail(detail, out var restored);

            Assert.That(decoded, Is.True, detail);
            Assert.That(restored, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(restored!.Type, Is.EqualTo(quest.Type));
                Assert.That(restored.Number, Is.EqualTo(quest.Number));
                Assert.That(restored.TargetNotation, Is.EqualTo(quest.TargetNotation));
                Assert.That(restored.RewardMoney, Is.EqualTo(quest.RewardMoney));
            });
        }
    }

    [Test]
    public void QuestInventory_Activate_AllowsOnlyThreeActiveQuests()
    {
        var inventory = new QuestInventory();
        var quests = Enumerable.Range(0, 4)
            .Select(index => new Quest(
                Guid.NewGuid(),
                QuestType.AtomExactNucleus,
                10 + index,
                null,
                Quest.RewardBaseMoney))
            .ToList();
        foreach (var quest in quests) Assert.That(inventory.Add(quest), Is.True);

        for (var index = 0; index < 3; index++)
            Assert.That(inventory.TryActivate(quests[index].Id, out var error), Is.True, error);

        Assert.That(inventory.TryActivate(quests[3].Id, out var limitError), Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(limitError, Does.Contain("3"));
            Assert.That(inventory.ActiveCount, Is.EqualTo(3));
            Assert.That(inventory.StoredCount, Is.EqualTo(1));
        });

        Assert.That(inventory.TryAbandon(quests[0].Id, out var abandonError), Is.True, abandonError);
        Assert.Multiple(() =>
        {
            Assert.That(inventory.Find(quests[0].Id), Is.Null);
            Assert.That(inventory.ActiveCount, Is.EqualTo(2));
        });
        Assert.That(inventory.TryActivate(quests[3].Id, out var activateError), Is.True, activateError);
        Assert.That(inventory.ActiveCount, Is.EqualTo(3));
    }

    [Test]
    public void QuestInventory_Abandon_RemovesStoredQuestWithoutReward()
    {
        var inventory = new QuestInventory();
        var quest = QuestFactory.CreateAtomQuest(new Random(5));
        inventory.Add(quest);

        Assert.That(inventory.TryAbandon(quest.Id, out var error), Is.True, error);
        Assert.Multiple(() =>
        {
            Assert.That(inventory.Quests, Is.Empty);
            Assert.That(inventory.StoredCount, Is.Zero);
            Assert.That(inventory.TryAbandon(quest.Id, out var missingError), Is.False);
            Assert.That(missingError, Does.Contain("not found"));
        });
    }

    [Test]
    public void QuestInventory_CaptureRestore_PreservesStoredAndActiveQuests()
    {
        var inventory = new QuestInventory();
        var stored = QuestFactory.CreateAtomQuest(new Random(10));
        var active = QuestFactory.CreateCompoundQuest(new Random(11));
        inventory.Add(stored);
        inventory.Add(active);
        Assert.That(inventory.TryActivate(active.Id, out _), Is.True);

        var restored = new QuestInventory();
        restored.Restore(inventory.CaptureData());

        Assert.Multiple(() =>
        {
            Assert.That(restored.Quests, Has.Count.EqualTo(2));
            Assert.That(restored.StoredCount, Is.EqualTo(1));
            Assert.That(restored.ActiveCount, Is.EqualTo(1));
            Assert.That(restored.Find(stored.Id)!.IsActive, Is.False);
            Assert.That(restored.Find(active.Id)!.IsActive, Is.True);
            Assert.That(restored.Find(active.Id)!.Type, Is.EqualTo(active.Type));
            Assert.That(restored.Find(active.Id)!.RewardMoney, Is.EqualTo(active.RewardMoney));
        });
    }

    [Test]
    public void QuestInventory_Restore_OldOrMalformedDataStartsEmptyOrSkipsInvalid()
    {
        var inventory = new QuestInventory();
        inventory.Restore(null);
        Assert.That(inventory.Quests, Is.Empty);

        var data = new GameSaveData.QuestData
        {
            Quests =
            {
                new GameSaveData.SavedQuestData { Id = Guid.NewGuid(), Type = 999, Number = 10 },
                new GameSaveData.SavedQuestData
                {
                    Id = Guid.NewGuid(),
                    Type = (int)QuestType.CompoundExact,
                    Number = 5,
                    TargetNotation = "not a compound",
                    RewardMoney = 50_000
                },
                new GameSaveData.SavedQuestData
                {
                    Id = Guid.NewGuid(),
                    Type = (int)QuestType.AtomExactNucleus,
                    Number = 109,
                    RewardMoney = 10_000
                }
            }
        };
        inventory.Restore(data);
        Assert.That(inventory.Quests, Is.Empty);
    }

    [Test]
    public void QuestInventory_Restore_ExcessActiveQuestsAreDemotedToStored()
    {
        var data = new GameSaveData.QuestData();
        for (var index = 0; index < 4; index++)
        {
            data.Quests.Add(new GameSaveData.SavedQuestData
            {
                Id = Guid.NewGuid(),
                Type = (int)QuestType.AtomExactNucleus,
                Number = 20 + index,
                RewardMoney = Quest.RewardBaseMoney,
                IsActive = true
            });
        }

        var inventory = new QuestInventory();
        inventory.Restore(data);

        Assert.Multiple(() =>
        {
            Assert.That(inventory.ActiveCount, Is.EqualTo(3));
            Assert.That(inventory.StoredCount, Is.EqualTo(1));
        });
    }

    [Test]
    public void Atlas_Explore_RareAndEpicNodesCanYieldDecodableQuests()
    {
        var seenQuestTypes = new HashSet<QuestType>();
        var seenRarities = new HashSet<AtlasRarity>();
        for (var seed = 0; seed < 80; seed++)
        {
            var atlas = new Atlas(seed);
            Assert.That(atlas.Nodes.All(node => node.Prize?.Type != AtlasPrizeType.Quest), Is.True,
                "Quests must not be rolled before exploration.");

            for (var x = 1; x <= 10; x++)
            {
                var node = atlas.Explore(x, 0);
                if (node.Rarity is not (AtlasRarity.Rare or AtlasRarity.Epic)) continue;
                if (node.Prize?.Type != AtlasPrizeType.Quest) continue;

                seenRarities.Add(node.Rarity);
                var decoded = node.Prize.TryDecodeQuest(out var quest);
                Assert.Multiple(() =>
                {
                    Assert.That(decoded, Is.True);
                    Assert.That(quest, Is.Not.Null);
                    Assert.That(node.Prize.Describe(), Does.StartWith("Quest:"));
                });
                seenQuestTypes.Add(quest!.Type);
                if (node.Rarity == AtlasRarity.Rare)
                    Assert.That(quest.Type, Is.EqualTo(QuestType.AtomExactNucleus));
                else
                    Assert.That(quest.Type, Is.Not.EqualTo(QuestType.AtomExactNucleus));
            }
        }

        Assert.That(seenRarities, Is.SupersetOf(new[] { AtlasRarity.Rare, AtlasRarity.Epic }));
        Assert.That(seenQuestTypes, Does.Contain(QuestType.AtomExactNucleus));
        Assert.That(seenQuestTypes.Any(type => type != QuestType.AtomExactNucleus), Is.True);
    }

    [Test]
    public void Atlas_Restore_RevealedOldPrize_CanBecomeQuestOnExplore()
    {
        var foundQuest = false;
        for (var seed = 0; seed < 40 && !foundQuest; seed++)
        {
            var atlas = new Atlas(seed);
            var data = atlas.CaptureData();
            var restored = new Atlas(101 + seed);
            restored.Restore(data);

            for (var x = 1; x <= 10; x++)
            {
                var node = restored.Explore(x, 0);
                if (node.Rarity is AtlasRarity.Rare or AtlasRarity.Epic
                    && node.Prize?.Type == AtlasPrizeType.Quest)
                {
                    foundQuest = true;
                }
            }
        }

        Assert.That(foundQuest, Is.True);
    }

    [Test]
    public void RandomCompoundFactory_ProducesValidCompoundsUpToThirtyTwoAtoms()
    {
        for (var seed = 0; seed < 10; seed++)
        {
            var compound = RandomCompoundFactory.Create(32, new Random(seed));
            var parsed = CompoundFormalNotation.TryParse(CompoundFormalNotation.ToNotation(compound));

            Assert.Multiple(() =>
            {
                Assert.That(compound.Atoms.Count, Is.EqualTo(32));
                Assert.That(compound.Bonds.Count, Is.EqualTo(31));
                Assert.That(parsed.Success, Is.True);
            });
        }
    }

    private static Compound TwoAtomCompound(int firstNucleus, int secondNucleus)
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, firstNucleus), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, secondNucleus), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        return compound;
    }
}

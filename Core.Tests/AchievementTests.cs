// File: AchievementTests.cs
// Purpose: Unit tests for achievement definitions, rewards and durable state.
// Spec: Section 27 - Achievements
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Generic;
using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class AchievementTests
{
    [Test]
    public void AchievementCatalog_InitialAchievements_HaveSpecifiedRewards()
    {
        var fill = AchievementCatalog.Find(AchievementIds.FillContainer)!;
        var compound = AchievementCatalog.Find(AchievementIds.CreateCompound)!;
        var cycle = AchievementCatalog.Find(AchievementIds.CreateCycle)!;

        Assert.Multiple(() =>
        {
            Assert.That(fill.Reward.Money, Is.EqualTo(10_000));
            Assert.That(fill.Reward.ComponentTypeIds, Is.EqualTo(new[] { "EE", "CS" }));
            Assert.That(compound.Reward.Money, Is.EqualTo(10_000));
            Assert.That(compound.Reward.ComponentTypeIds, Is.EqualTo(new[] { "CF" }));
            Assert.That(cycle.Reward.Money, Is.EqualTo(25_000));
            Assert.That(cycle.Reward.ComponentTypeIds, Is.EqualTo(new[] { "CCF" }));
        });
    }

    [Test]
    public void AchievementCatalog_ContainsAllSuggestedAchievements()
    {
        var ids = new[]
        {
            AchievementIds.CreateCycle, AchievementIds.SquareCompound, AchievementIds.LargeCompound,
            AchievementIds.InertCompound, AchievementIds.FirstCodex, AchievementIds.FirstSchematic,
            AchievementIds.FirstMarketSale, AchievementIds.FirstPowerUp, AchievementIds.AtlasExplorer,
            AchievementIds.MythicExplorer, AchievementIds.Wealthy, AchievementIds.Stockpile
        };

        Assert.Multiple(() =>
        {
            foreach (var id in ids)
                Assert.That(AchievementCatalog.Find(id), Is.Not.Null, id);
            Assert.That(AchievementCatalog.All.Count, Is.EqualTo(14));
        });
    }

    [Test]
    public void AchievementReward_Describe_FormatsMoneyAndComponents()
    {
        var reward = new AchievementReward(10_000, "EE", "CS");

        Assert.That(reward.Describe(), Is.EqualTo("10,000 money + 1x EE + 1x CS"));
    }

    [Test]
    public void AchievementState_RecordProgress_UnlocksAtTarget()
    {
        var state = new AchievementState();

        for (var index = 0; index < 9; index++)
            Assert.That(state.RecordProgress(AchievementIds.AtlasExplorer), Is.False);

        Assert.Multiple(() =>
        {
            Assert.That(state.IsUnlocked(AchievementIds.AtlasExplorer), Is.False);
            Assert.That(state.GetProgress(AchievementIds.AtlasExplorer), Is.EqualTo(9));
        });

        Assert.That(state.RecordProgress(AchievementIds.AtlasExplorer), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(state.IsUnlocked(AchievementIds.AtlasExplorer), Is.True);
            Assert.That(state.GetProgress(AchievementIds.AtlasExplorer), Is.EqualTo(10));
            Assert.That(state.RecordProgress(AchievementIds.AtlasExplorer), Is.False);
        });
    }

    [Test]
    public void AchievementState_MarkClaimed_RequiresUnlockAndIsOneTime()
    {
        var state = new AchievementState();

        Assert.That(state.MarkClaimed(AchievementIds.FillContainer), Is.False);
        Assert.That(state.Unlock(AchievementIds.FillContainer), Is.True);
        Assert.That(state.Unlock(AchievementIds.FillContainer), Is.False);
        Assert.That(state.MarkClaimed(AchievementIds.FillContainer), Is.True);
        Assert.That(state.MarkClaimed(AchievementIds.FillContainer), Is.False);
        Assert.That(state.IsClaimed(AchievementIds.FillContainer), Is.True);
    }

    [Test]
    public void AchievementState_CaptureRestore_RoundTripsClaimedProgressAndSkipsUnknown()
    {
        var state = new AchievementState();
        state.Unlock(AchievementIds.CreateCycle);
        state.MarkClaimed(AchievementIds.CreateCycle);
        state.RecordProgress(AchievementIds.AtlasExplorer, 4);

        var save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(new GameSaveData
        {
            Achievements = state.CaptureData()
        }))!;
        save.Achievements.Unlocked.Add("not_an_achievement");
        save.Achievements.Claimed.Add("not_an_achievement");
        save.Achievements.Progress["not_an_achievement"] = 7;
        save.Achievements.Progress[AchievementIds.AtlasExplorer] = 99;

        var restored = new AchievementState();
        restored.Restore(save.Achievements);

        Assert.Multiple(() =>
        {
            Assert.That(restored.IsUnlocked(AchievementIds.CreateCycle), Is.True);
            Assert.That(restored.IsClaimed(AchievementIds.CreateCycle), Is.True);
            Assert.That(restored.IsUnlocked(AchievementIds.AtlasExplorer), Is.False);
            Assert.That(restored.GetProgress(AchievementIds.AtlasExplorer), Is.EqualTo(9));
            Assert.That(restored.IsUnlocked("not_an_achievement"), Is.False);
        });
    }

    [Test]
    public void AchievementState_RestoreNull_StartsEmpty()
    {
        var state = new AchievementState();
        state.Unlock(AchievementIds.FillContainer);

        state.Restore(null);

        Assert.That(state.UnlockedIds, Is.Empty);
        Assert.That(state.ClaimedIds, Is.Empty);
    }

    [Test]
    public void CompoundCyclicFilter_HasCycle_DetectsCycleOnly()
    {
        var chain = new Compound("*-*");
        chain.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 1), 0, 0));
        chain.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 1), 1, 0));
        chain.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));

        var square = new Compound("*-*");
        square.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 1), 0, 0));
        square.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 1, 1), 1, 0));
        square.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 1, 1), 1, 1));
        square.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 1, 1), 0, 1));
        square.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        square.Bonds.Add(new CompoundBond((1, 0), (1, 1), 1));
        square.Bonds.Add(new CompoundBond((1, 1), (0, 1), 1));

        Assert.Multiple(() =>
        {
            Assert.That(CompoundCyclicFilter.HasCycle(chain), Is.False);
            Assert.That(CompoundCyclicFilter.HasCycle(square), Is.False);
        });

        square.Bonds.Add(new CompoundBond((0, 1), (0, 0), 1));
        Assert.That(CompoundCyclicFilter.HasCycle(square), Is.True);
    }
}

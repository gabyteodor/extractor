// File: CompoundSplitterIntegrationTests.cs
// Purpose: Integration tests for Compound Splitter outputs with quests and achievements.
// Spec: Sections 3.5.1, 4.12, 27 and 28
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class CompoundSplitterIntegrationTests
{
    [Test]
    public void Advance_CompoundSplitterProducesCompound_UnlocksCreateCompound()
    {
        var state = new GameStateService();
        AddSplitterNetwork(state, BuildChain(3));

        state.Advance(0.1);

        Assert.That(state.IsAchievementUnlocked(AchievementIds.CreateCompound), Is.True);
    }

    [Test]
    public void Advance_CompoundSplitterProducesMatchingAtom_CompletesActiveQuest()
    {
        var state = new GameStateService { Money = 0 };
        var quest = new Quest(
            Guid.NewGuid(), QuestType.AtomExactNucleus, 6, null, Quest.RewardBaseMoney);
        state.Quests.Add(quest);
        Assert.That(state.TryActivateQuest(quest.Id, out var error), Is.True, error);
        AddSplitterNetwork(state, BuildChain(2, 5));

        state.Advance(0.1);

        var expectedReward = Quest.RewardBaseMoney
            + 10 * AtomMoneyCalculator.CalculateMoney(new Atom(0, 0, 0, 1, 6));
        Assert.Multiple(() =>
        {
            Assert.That(state.Quests.Quests, Is.Empty);
            Assert.That(state.Money, Is.EqualTo(expectedReward));
        });
    }

    private static void AddSplitterNetwork(GameStateService state, Compound input)
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(input);
        var splitter = new CompoundSplitter((1, 0));
        var first = new MatterContainer((2, 0));
        var second = new MatterContainer((1, 1));
        state.Grid.TryPlace(source);
        state.Grid.TryPlace(splitter);
        state.Grid.TryPlace(first);
        state.Grid.TryPlace(second);
        state.AddConnector(new Connector(
            (0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()));
        state.AddConnector(new Connector(
            (1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0));
        state.AddConnector(new Connector(
            (1, 0), PortSide.Bottom, (1, 1), PortSide.Top, Array.Empty<(int X, int Y)>(), 1));
    }

    private static Compound BuildChain(int length, int startNucleus = 1)
    {
        var compound = new Compound("*-*");
        for (var index = 0; index < length; index++)
        {
            var atom = new Atom(0, index < length - 1 ? 1 : 0, 0, index > 0 ? 1 : 0, startNucleus + index);
            compound.Atoms.Add(new PositionedAtom(atom, index, 0));
        }
        for (var index = 0; index < length - 1; index++)
            compound.Bonds.Add(new CompoundBond((index, 0), (index + 1, 0), 1));
        return compound;
    }
}
